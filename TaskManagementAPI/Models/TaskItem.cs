using System.Text.Json.Serialization;

namespace TaskManagementAPI.Models;

public class TaskItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;
    
    [JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty; // Partition Key
    
    [JsonPropertyName("priority")]
    public TaskPriority Priority { get; set; }
    
    [JsonPropertyName("status")]
    public TaskStatus Status { get; set; }
    
    [JsonPropertyName("assignedTo")]
    public string? AssignedTo { get; set; }
    
    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();
    
    [JsonPropertyName("dueDate")]
    public DateTime? DueDate { get; set; }
    
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [JsonPropertyName("updatedAt")]
    public DateTime? UpdatedAt { get; set; }
    
    [JsonPropertyName("_etag")]
    public string? ETag { get; set; }
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum TaskStatus
{
    Todo,
    InProgress,
    InReview,
    Done,
    Archived
}