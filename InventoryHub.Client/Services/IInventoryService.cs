using InventoryHub.Shared.Models;

namespace InventoryHub.Client.Services;

public interface IInventoryService
{
    Task<ApiResponse<List<Product>>> GetProductsAsync();
    Task<ApiResponse<Product>> GetProductAsync(Guid id);
    Task<ApiResponse<List<Product>>> SearchProductsAsync(string query);
    Task<ApiResponse<Product>> CreateProductAsync(ProductRequest request);
    Task<ApiResponse<Product>> UpdateProductAsync(Guid id, ProductRequest request);
    Task<ApiResponse<bool>> DeleteProductAsync(Guid id);
    Task<ApiResponse<InventoryMetrics>> GetMetricsAsync();
    Task<ApiResponse<object>> CheckHealthAsync();
}