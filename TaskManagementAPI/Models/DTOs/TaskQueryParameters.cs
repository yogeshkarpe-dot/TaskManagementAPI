namespace TaskManagementAPI.Models.DTOs;

public class TaskQueryParameters
{
    public string? Category { get; set; }
    public TaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public string? AssignedTo { get; set; }
    public string? Tag { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}