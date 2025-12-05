using FluentValidation;
using Microsoft.Azure.Cosmos;
using Microsoft.OpenApi;
using Serilog;
using TaskManagementAPI.Configuration;
using TaskManagementAPI.Middleware;
using TaskManagementAPI.Models;
using TaskManagementAPI.Repositories;
using TaskManagementAPI.Services;
using TaskManagementAPI.Validators;
using FluentValidation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Task Management API",
        Version = "v1",
        Description = "A production-ready API using Azure Cosmos DB"
    });
});

// Bind Cosmos DB settings
var cosmosDbSettings = builder.Configuration
    .GetSection(CosmosDbSettings.SectionName)
    .Get<CosmosDbSettings>();

if (cosmosDbSettings == null)
{
    throw new InvalidOperationException("CosmosDb settings are not configured");
}

builder.Services.AddSingleton(cosmosDbSettings);

// Register Cosmos Client as Singleton
builder.Services.AddSingleton<CosmosClient>(sp =>
{
    var settings = sp.GetRequiredService<CosmosDbSettings>();
    
    return new CosmosClient(
        settings.Account,
        settings.Key,
        new CosmosClientOptions
        {
            ApplicationName = "TaskManagementAPI",
            ConnectionMode = ConnectionMode.Direct,
            MaxRetryAttemptsOnRateLimitedRequests = 3,
            MaxRetryWaitTimeOnRateLimitedRequests = TimeSpan.FromSeconds(30),
            SerializerOptions = new CosmosSerializationOptions
            {
                PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
            }
        });
});

// Register Repository
builder.Services.AddScoped<ICosmosDbRepository<TaskItem>>(sp =>
{
    var cosmosClient = sp.GetRequiredService<CosmosClient>();
    var settings = sp.GetRequiredService<CosmosDbSettings>();
    var logger = sp.GetRequiredService<ILogger<CosmosDbRepository<TaskItem>>>();
    
    return new CosmosDbRepository<TaskItem>(
        cosmosClient,
        settings.DatabaseName,
        settings.ContainerName,
        logger);
});

// Register Services
builder.Services.AddScoped<ITaskService, TaskService>();

// Add FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateTaskRequestValidator>();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("cosmosdb", () =>
    {
        try
        {
            var cosmosClient = builder.Services.BuildServiceProvider().GetRequiredService<CosmosClient>();
            cosmosClient.ReadAccountAsync().Wait();
            return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Cosmos DB is reachable");
        }
        catch (Exception ex)
        {
            return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("Cosmos DB is unreachable", ex);
        }
    });

var app = builder.Build();

// Initialize Cosmos DB
await InitializeCosmosDbAsync(app);

// Configure middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Task Management API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.UseCors("AllowAll");

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

// Initialize Database and Container
static async Task InitializeCosmosDbAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var cosmosClient = scope.ServiceProvider.GetRequiredService<CosmosClient>();
    var settings = scope.ServiceProvider.GetRequiredService<CosmosDbSettings>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var databaseResponse = await cosmosClient.CreateDatabaseIfNotExistsAsync(
            settings.DatabaseName,
            throughput: 400);

        logger.LogInformation("Database {DatabaseName} ready", settings.DatabaseName);

        var containerProperties = new ContainerProperties
        {
            Id = settings.ContainerName,
            PartitionKeyPath = settings.PartitionKeyPath
        };

        var containerResponse = await databaseResponse.Database
            .CreateContainerIfNotExistsAsync(containerProperties);

        logger.LogInformation("Container {ContainerName} ready", settings.ContainerName);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error initializing Cosmos DB");
        throw;
    }
}