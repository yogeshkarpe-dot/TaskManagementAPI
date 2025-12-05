namespace TaskManagementAPI.Configuration;

public class CosmosDbSettings
{
    public const string SectionName = "CosmosDb";
    
    public string Account { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
    public string PartitionKeyPath { get; set; } = string.Empty;
}