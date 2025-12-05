using TaskManagementAPI.Models;
using TaskManagementAPI.Models.DTOs;

namespace TaskManagementAPI.Services;

public interface ITaskService
{
    Task<TaskItem?> GetTaskByIdAsync(string id, string category);
    Task<PagedResponse<TaskItem>> GetTasksAsync(TaskQueryParameters parameters);
    Task<TaskItem> CreateTaskAsync(CreateTaskRequest request);
    Task<TaskItem> UpdateTaskAsync(string id, string category, UpdateTaskRequest request);
    Task DeleteTaskAsync(string id, string category);
    Task<IEnumerable<TaskItem>> GetTasksByAssigneeAsync(string assignee);
}