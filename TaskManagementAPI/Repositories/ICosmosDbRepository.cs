namespace TaskManagementAPI.Repositories;

public interface ICosmosDbRepository<T> where T : class
{
    Task<T?> GetByIdAsync(string id, string partitionKey);
    Task<IEnumerable<T>> GetAllAsync(string partitionKey);
    Task<IEnumerable<T>> QueryAsync(string query, Dictionary<string, object>? parameters = null);
    Task<T> CreateAsync(T item, string partitionKey);
    Task<T> UpdateAsync(string id, T item, string partitionKey);
    Task DeleteAsync(string id, string partitionKey);
    Task<bool> ExistsAsync(string id, string partitionKey);
}