namespace ShopApi.Models;

public class Clothing
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public int? PackQuantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; } = true;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public List<Review> Reviews { get; set; } = new();
}
