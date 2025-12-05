namespace TaskManagementAPI.Models.DTOs;

public class UpdateTaskRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public TaskPriority? Priority { get; set; }
    public TaskStatus? Status { get; set; }
    public string? AssignedTo { get; set; }
    public List<string>? Tags { get; set; }
    public DateTime? DueDate { get; set; }
}