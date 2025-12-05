using TaskManagementAPI.Models;
using TaskManagementAPI.Models.DTOs;
using TaskManagementAPI.Repositories;
using TaskStatus = TaskManagementAPI.Models.TaskStatus;

namespace TaskManagementAPI.Services;

public class TaskService : ITaskService
{
    private readonly ICosmosDbRepository<TaskItem> _repository;
    private readonly ILogger<TaskService> _logger;

    public TaskService(
        ICosmosDbRepository<TaskItem> repository,
        ILogger<TaskService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<TaskItem?> GetTaskByIdAsync(string id, string category)
    {
        return await _repository.GetByIdAsync(id, category);
    }

    public async Task<PagedResponse<TaskItem>> GetTasksAsync(TaskQueryParameters parameters)
    {
        var query = BuildQuery(parameters);
        var allTasks = await _repository.QueryAsync(query.QueryText, query.Parameters);

        var pagedTasks = allTasks
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToList();

        return new PagedResponse<TaskItem>
        {
            Items = pagedTasks,
            PageNumber = parameters.PageNumber,
            PageSize = parameters.PageSize,
            TotalCount = allTasks.Count()
        };
    }

    public async Task<TaskItem> CreateTaskAsync(CreateTaskRequest request)
    {
        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Priority = request.Priority,
            Status = TaskStatus.Todo,
            AssignedTo = request.AssignedTo,
            Tags = request.Tags,
            DueDate = request.DueDate,
            CreatedAt = DateTime.UtcNow
        };

        return await _repository.CreateAsync(task, task.Category);
    }

    public async Task<TaskItem> UpdateTaskAsync(
        string id,
        string category,
        UpdateTaskRequest request)
    {
        var existingTask = await _repository.GetByIdAsync(id, category);

        if (existingTask == null)
        {
            throw new KeyNotFoundException($"Task with ID {id} not found");
        }

        if (request.Title != null) existingTask.Title = request.Title;
        if (request.Description != null) existingTask.Description = request.Description;
        if (request.Priority.HasValue) existingTask.Priority = request.Priority.Value;
        if (request.Status.HasValue) existingTask.Status = request.Status.Value;
        if (request.AssignedTo != null) existingTask.AssignedTo = request.AssignedTo;
        if (request.Tags != null) existingTask.Tags = request.Tags;
        if (request.DueDate.HasValue) existingTask.DueDate = request.DueDate;

        existingTask.UpdatedAt = DateTime.UtcNow;

        return await _repository.UpdateAsync(id, existingTask, category);
    }

    public async Task DeleteTaskAsync(string id, string category)
    {
        await _repository.DeleteAsync(id, category);
    }

    public async Task<IEnumerable<TaskItem>> GetTasksByAssigneeAsync(string assignee)
    {
        var query = "SELECT * FROM c WHERE c.assignedTo = @assignee";
        var parameters = new Dictionary<string, object>
        {
            { "@assignee", assignee }
        };

        return await _repository.QueryAsync(query, parameters);
    }

    private (string QueryText, Dictionary<string, object> Parameters) BuildQuery(
        TaskQueryParameters parameters)
    {
        var conditions = new List<string> { "1=1" };
        var queryParams = new Dictionary<string, object>();

        if (!string.IsNullOrEmpty(parameters.Category))
        {
            conditions.Add("c.category = @category");
            queryParams["@category"] = parameters.Category;
        }

        if (parameters.Status.HasValue)
        {
            conditions.Add("c.status = @status");
            queryParams["@status"] = parameters.Status.Value.ToString();
        }

        if (parameters.Priority.HasValue)
        {
            conditions.Add("c.priority = @priority");
            queryParams["@priority"] = parameters.Priority.Value.ToString();
        }

        if (!string.IsNullOrEmpty(parameters.AssignedTo))
        {
            conditions.Add("c.assignedTo = @assignedTo");
            queryParams["@assignedTo"] = parameters.AssignedTo;
        }

        if (!string.IsNullOrEmpty(parameters.Tag))
        {
            conditions.Add("ARRAY_CONTAINS(c.tags, @tag)");
            queryParams["@tag"] = parameters.Tag;
        }

        var whereClause = string.Join(" AND ", conditions);
        var queryText = $"SELECT * FROM c WHERE {whereClause} ORDER BY c.createdAt DESC";

        return (queryText, queryParams);
    }
}