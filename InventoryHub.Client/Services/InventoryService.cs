using System.Net.Http.Json;
using System.Text.Json;
using InventoryHub.Shared.Models;

namespace InventoryHub.Client.Services;

public class InventoryService : IInventoryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public InventoryService(HttpClient httpClient, ILogger<InventoryService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<ApiResponse<List<Product>>> GetProductsAsync()
    {
        try
        {
            _logger.LogInformation("Fetching all products");
            var response = await _httpClient.GetFromJsonAsync<ApiResponse<List<Product>>>("/api/products", _jsonOptions);
            return response ?? new ApiResponse<List<Product>> 
            { 
                Success = false, 
                Message = "No response from server" 
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error fetching products");
            return new ApiResponse<List<Product>> 
            { 
                Success = false, 
                Message = $"Network error: {ex.Message}" 
            };
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing response");
            return new ApiResponse<List<Product>> 
            { 
                Success = false, 
                Message = $"Data format error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<Product>> GetProductAsync(Guid id)
    {
        try
        {
            _logger.LogInformation($"Fetching product with ID: {id}");
            var response = await _httpClient.GetFromJsonAsync<ApiResponse<Product>>($"/api/products/{id}", _jsonOptions);
            return response ?? new ApiResponse<Product> 
            { 
                Success = false, 
                Message = "No response from server" 
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, $"Error fetching product {id}");
            return new ApiResponse<Product> 
            { 
                Success = false, 
                Message = $"Network error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<List<Product>>> SearchProductsAsync(string query)
    {
        try
        {
            _logger.LogInformation($"Searching products with query: {query}");
            var response = await _httpClient.GetFromJsonAsync<ApiResponse<List<Product>>>($"/api/products/search/{query}", _jsonOptions);
            return response ?? new ApiResponse<List<Product>> 
            { 
                Success = false, 
                Message = "No response from server" 
            };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, $"Error searching products with query: {query}");
            return new ApiResponse<List<Product>> 
            { 
                Success = false, 
                Message = $"Network error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<Product>> CreateProductAsync(ProductRequest request)
    {
        try
        {
            _logger.LogInformation($"Creating new product: {request.Name}");
            var response = await _httpClient.PostAsJsonAsync("/api/products", request, _jsonOptions);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<Product>>(_jsonOptions);
                return result ?? new ApiResponse<Product> 
                { 
                    Success = false, 
                    Message = "Failed to parse response" 
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"Failed to create product. Status: {response.StatusCode}, Response: {errorContent}");
                return new ApiResponse<Product> 
                { 
                    Success = false, 
                    Message = $"Failed to create product. Status: {response.StatusCode}" 
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return new ApiResponse<Product> 
            { 
                Success = false, 
                Message = $"Error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<Product>> UpdateProductAsync(Guid id, ProductRequest request)
    {
        try
        {
            _logger.LogInformation($"Updating product with ID: {id}");
            var response = await _httpClient.PutAsJsonAsync($"/api/products/{id}", request, _jsonOptions);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<Product>>(_jsonOptions);
                return result ?? new ApiResponse<Product> 
                { 
                    Success = false, 
                    Message = "Failed to parse response" 
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError($"Failed to update product. Status: {response.StatusCode}, Response: {errorContent}");
                return new ApiResponse<Product> 
                { 
                    Success = false, 
                    Message = $"Failed to update product. Status: {response.StatusCode}" 
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error updating product {id}");
            return new ApiResponse<Product> 
            { 
                Success = false, 
                Message = $"Error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<bool>> DeleteProductAsync(Guid id)
    {
        try
        {
            _logger.LogInformation($"Deleting product with ID: {id}");
            var response = await _httpClient.DeleteAsync($"/api/products/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(_jsonOptions);
                return new ApiResponse<bool> 
                { 
                    Success = result?.Success ?? false, 
                    Message = result?.Message ?? "Product deleted",
                    Data = result?.Success ?? false
                };
            }
            else
            {
                _logger.LogError($"Failed to delete product. Status: {response.StatusCode}");
                return new ApiResponse<bool> 
                { 
                    Success = false, 
                    Message = $"Failed to delete product. Status: {response.StatusCode}" 
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error deleting product {id}");
            return new ApiResponse<bool> 
            { 
                Success = false, 
                Message = $"Error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<InventoryMetrics>> GetMetricsAsync()
    {
        try
        {
            _logger.LogInformation("Fetching inventory metrics");
            var response = await _httpClient.GetFromJsonAsync<ApiResponse<InventoryMetrics>>("/api/metrics", _jsonOptions);
            return response ?? new ApiResponse<InventoryMetrics> 
            { 
                Success = false, 
                Message = "No response from server" 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching metrics");
            return new ApiResponse<InventoryMetrics> 
            { 
                Success = false, 
                Message = $"Error: {ex.Message}" 
            };
        }
    }

    public async Task<ApiResponse<object>> CheckHealthAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/health");
            if (response.IsSuccessStatusCode)
            {
                var healthData = await response.Content.ReadFromJsonAsync<object>(_jsonOptions);
                return new ApiResponse<object> 
                { 
                    Success = true, 
                    Message = "API is healthy",
                    Data = healthData
                };
            }
            return new ApiResponse<object> 
            { 
                Success = false, 
                Message = $"API health check failed: {response.StatusCode}" 
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed");
            return new ApiResponse<object> 
            { 
                Success = false, 
                Message = $"Health check error: {ex.Message}" 
            };
        }
    }
}