namespace TaskManagementAPI.Models.DTOs;

public class CreateTaskRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string? AssignedTo { get; set; }
    public List<string> Tags { get; set; } = new();
    public DateTime? DueDate { get; set; }
}