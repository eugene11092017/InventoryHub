
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using InventoryHub.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure JSON serialization
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorClient",
        policy =>
        {
            policy.WithOrigins("https://localhost:5000", "http://localhost:5000")
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        });
});

// Add services
builder.Services.AddSingleton<List<Product>>(provider =>
{
    // Initialize with sample data
    return GenerateSampleProducts();
});

var app = builder.Build();

// Configure middleware
app.UseCors("AllowBlazorClient");
app.UseHttpsRedirection();

// Global exception handling
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new ApiResponse<object>
        {
            Success = false,
            Message = $"Internal server error: {ex.Message}",
            Data = null
        });
    }
});

// API Routes
var api = app.MapGroup("/api");

// Products endpoints
api.MapGet("/products", async ([FromServices] List<Product> products) =>
{
    return Results.Ok(new ApiResponse<List<Product>>
    {
        Success = true,
        Message = "Products retrieved successfully",
        Data = products.Where(p => p.IsActive).ToList()
    });
});

api.MapGet("/products/{id}", async (Guid id, [FromServices] List<Product> products) =>
{
    var product = products.FirstOrDefault(p => p.Id == id && p.IsActive);
    if (product == null)
    {
        return Results.NotFound(new ApiResponse<Product>
        {
            Success = false,
            Message = $"Product with ID {id} not found"
        });
    }

    return Results.Ok(new ApiResponse<Product>
    {
        Success = true,
        Message = "Product retrieved successfully",
        Data = product
    });
});

api.MapGet("/products/search/{query}", async (string query, [FromServices] List<Product> products) =>
{
    var filteredProducts = products.Where(p => p.IsActive && (
        p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        p.Description.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        p.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        p.Sku.Contains(query, StringComparison.OrdinalIgnoreCase)
    )).ToList();

    return Results.Ok(new ApiResponse<List<Product>>
    {
        Success = true,
        Message = $"Found {filteredProducts.Count} products matching '{query}'",
        Data = filteredProducts
    });
});

api.MapPost("/products", async ([FromBody] ProductRequest request, [FromServices] List<Product> products) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
    {
        return Results.BadRequest(new ApiResponse<object>
        {
            Success = false,
            Message = "Product name is required"
        });
    }

    if (request.Price <= 0)
    {
        return Results.BadRequest(new ApiResponse<object>
        {
            Success = false,
            Message = "Product price must be greater than 0"
        });
    }

    var product = new Product
    {
        Id = Guid.NewGuid(),
        Name = request.Name,
        Description = request.Description,
        Category = request.Category,
        Price = request.Price,
        Quantity = request.Quantity,
        Sku = string.IsNullOrWhiteSpace(request.Sku) ? GenerateSku() : request.Sku,
        Supplier = request.Supplier,
        DiscountPrice = request.DiscountPrice,
        ImageUrl = request.ImageUrl,
        CreatedDate = DateTime.UtcNow,
        LastUpdated = DateTime.UtcNow
    };

    products.Add(product);

    return Results.Created($"/api/products/{product.Id}", new ApiResponse<Product>
    {
        Success = true,
        Message = "Product created successfully",
        Data = product
    });
});

api.MapPut("/products/{id}", async (Guid id, [FromBody] ProductRequest request, [FromServices] List<Product> products) =>
{
    var existingProduct = products.FirstOrDefault(p => p.Id == id && p.IsActive);
    if (existingProduct == null)
    {
        return Results.NotFound(new ApiResponse<object>
        {
            Success = false,
            Message = $"Product with ID {id} not found"
        });
    }

    existingProduct.Name = request.Name;
    existingProduct.Description = request.Description;
    existingProduct.Category = request.Category;
    existingProduct.Price = request.Price;
    existingProduct.Quantity = request.Quantity;
    existingProduct.Supplier = request.Supplier;
    existingProduct.DiscountPrice = request.DiscountPrice;
    existingProduct.ImageUrl = request.ImageUrl;
    existingProduct.LastUpdated = DateTime.UtcNow;

    return Results.Ok(new ApiResponse<Product>
    {
        Success = true,
        Message = "Product updated successfully",
        Data = existingProduct
    });
});

api.MapDelete("/products/{id}", async (Guid id, [FromServices] List<Product> products) =>
{
    var product = products.FirstOrDefault(p => p.Id == id && p.IsActive);
    if (product == null)
    {
        return Results.NotFound(new ApiResponse<object>
        {
            Success = false,
            Message = $"Product with ID {id} not found"
        });
    }

    product.IsActive = false;
    product.LastUpdated = DateTime.UtcNow;

    return Results.Ok(new ApiResponse<object>
    {
        Success = true,
        Message = "Product deleted successfully"
    });
});

// Metrics endpoint
api.MapGet("/metrics", ([FromServices] List<Product> products) =>
{
    var activeProducts = products.Where(p => p.IsActive).ToList();
    
    var metrics = new InventoryMetrics
    {
        TotalProducts = activeProducts.Count,
        LowStockProducts = activeProducts.Count(p => p.Quantity > 0 && p.Quantity <= 10),
        OutOfStockProducts = activeProducts.Count(p => p.Quantity == 0),
        TotalInventoryValue = activeProducts.Sum(p => p.Price * p.Quantity),
        RecentlyAdded = activeProducts.OrderByDescending(p => p.CreatedDate).Take(5).ToList(),
        LowStockItems = activeProducts.Where(p => p.Quantity > 0 && p.Quantity <= 10)
                                     .OrderBy(p => p.Quantity)
                                     .Take(10)
                                     .ToList()
    };

    // Group by category
    metrics.ProductsByCategory = activeProducts
        .GroupBy(p => p.Category)
        .ToDictionary(g => g.Key, g => g.Count());

    return Results.Ok(new ApiResponse<InventoryMetrics>
    {
        Success = true,
        Message = "Inventory metrics retrieved successfully",
        Data = metrics
    });
});

// Health check endpoint
api.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        Status = "Healthy",
        Timestamp = DateTime.UtcNow,
        Service = "InventoryHub API",
        Version = "1.0.0"
    });
});

app.Run();

// Helper methods
static List<Product> GenerateSampleProducts()
{
    var categories = new[] { "Electronics", "Clothing", "Books", "Home & Garden", "Sports", "Toys" };
    var suppliers = new[] { "TechCorp", "FashionInc", "BookWorld", "HomeSupplies", "SportGear", "ToyFactory" };

    var products = new List<Product>();
    var random = new Random();

    for (int i = 1; i <= 50; i++)
    {
        var category = categories[random.Next(categories.Length)];
        var supplier = suppliers[random.Next(suppliers.Length)];
        
        products.Add(new Product
        {
            Id = Guid.NewGuid(),
            Name = $"{category} Product {i}",
            Description = $"High-quality {category.ToLower()} product for everyday use.",
            Category = category,
            Price = Math.Round(random.Next(10, 1000) + random.NextDouble(), 2),
            Quantity = random.Next(0, 100),
            Sku = $"SKU-{category.Substring(0, 3).ToUpper()}-{i:D5}",
            Supplier = supplier,
            DiscountPrice = random.Next(0, 10) > 7 ? Math.Round(random.Next(5, 50) + random.NextDouble(), 2) : null,
            ImageUrl = $"https://picsum.photos/300/200?random={i}",
            CreatedDate = DateTime.UtcNow.AddDays(-random.Next(0, 30)),
            LastUpdated = DateTime.UtcNow.AddDays(-random.Next(0, 7)),
            IsActive = true
        });
    }

    return products;
}

static string GenerateSku()
{
    var random = new Random();
    var prefix = "SKU";
    var timestamp = DateTime.Now.ToString("yyMMdd");
    var randomNum = random.Next(1000, 9999);
    return $"{prefix}-{timestamp}-{randomNum}";
}