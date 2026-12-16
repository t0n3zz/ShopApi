namespace ShopApi.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public decimal PriceAtPurchase { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ClothingId { get; set; }
    public Clothing Clothing { get; set; } = null!;
}
