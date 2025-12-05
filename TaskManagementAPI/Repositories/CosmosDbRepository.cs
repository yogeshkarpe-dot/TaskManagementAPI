using System.Net;
using Microsoft.Azure.Cosmos;

namespace TaskManagementAPI.Repositories;

public class CosmosDbRepository<T> : ICosmosDbRepository<T> where T : class
{
    private readonly Container _container;
    private readonly ILogger<CosmosDbRepository<T>> _logger;

    public CosmosDbRepository(
        CosmosClient cosmosClient,
        string databaseName,
        string containerName,
        ILogger<CosmosDbRepository<T>> logger)
    {
        _container = cosmosClient.GetContainer(databaseName, containerName);
        _logger = logger;
    }

    public async Task<T?> GetByIdAsync(string id, string partitionKey)
    {
        try
        {
            var response = await _container.ReadItemAsync<T>(
                id,
                new PartitionKey(partitionKey));

            _logger.LogInformation(
                "Retrieved item {Id}. RU Charge: {RUCharge}",
                id,
                response.RequestCharge);

            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Item {Id} not found in partition {PartitionKey}", id, partitionKey);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving item {Id}", id);
            throw;
        }
    }

    public async Task<IEnumerable<T>> GetAllAsync(string partitionKey)
    {
        try
        {
            var query = new QueryDefinition(
                "SELECT * FROM c WHERE c.category = @category")
                .WithParameter("@category", partitionKey);

            return await QueryAsync(query);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all items for partition {PartitionKey}", partitionKey);
            throw;
        }
    }

    public async Task<IEnumerable<T>> QueryAsync(
        string queryText,
        Dictionary<string, object>? parameters = null)
    {
        var queryDefinition = new QueryDefinition(queryText);

        if (parameters != null)
        {
            foreach (var param in parameters)
            {
                queryDefinition = queryDefinition.WithParameter(param.Key, param.Value);
            }
        }

        return await QueryAsync(queryDefinition);
    }

    private async Task<List<T>> QueryAsync(QueryDefinition queryDefinition)
    {
        var results = new List<T>();
        double totalRU = 0;

        using var iterator = _container.GetItemQueryIterator<T>(queryDefinition);

        while (iterator.HasMoreResults)
        {
            var response = await iterator.ReadNextAsync();
            results.AddRange(response);
            totalRU += response.RequestCharge;
        }

        _logger.LogInformation("Query executed. Total RU Charge: {RUCharge}", totalRU);
        return results;
    }

    public async Task<T> CreateAsync(T item, string partitionKey)
    {
        try
        {
            var response = await _container.CreateItemAsync(
                item,
                new PartitionKey(partitionKey));

            _logger.LogInformation(
                "Created item. RU Charge: {RUCharge}",
                response.RequestCharge);

            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            _logger.LogWarning("Item already exists in partition {PartitionKey}", partitionKey);
            throw new InvalidOperationException("Item already exists", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating item");
            throw;
        }
    }

    public async Task<T> UpdateAsync(string id, T item, string partitionKey)
    {
        try
        {
            var response = await _container.UpsertItemAsync(
                item,
                new PartitionKey(partitionKey));

            _logger.LogInformation(
                "Updated item {Id}. RU Charge: {RUCharge}",
                id,
                response.RequestCharge);

            return response.Resource;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating item {Id}", id);
            throw;
        }
    }

    public async Task DeleteAsync(string id, string partitionKey)
    {
        try
        {
            var response = await _container.DeleteItemAsync<T>(
                id,
                new PartitionKey(partitionKey));

            _logger.LogInformation(
                "Deleted item {Id}. RU Charge: {RUCharge}",
                id,
                response.RequestCharge);
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogWarning("Item {Id} not found for deletion", id);
            throw new KeyNotFoundException($"Item {id} not found");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting item {Id}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(string id, string partitionKey)
    {
        var item = await GetByIdAsync(id, partitionKey);
        return item != null;
    }
}