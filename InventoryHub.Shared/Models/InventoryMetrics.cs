
public class InventoryMetrics
{
    public int TotalProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int OutOfStockProducts { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public Dictionary<string, int> ProductsByCategory { get; set; } = new();
    public List<Product> RecentlyAdded { get; set; } = new();
    public List<Product> LowStockItems { get; set; } = new();
}

public class PaginatedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}