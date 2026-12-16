using Marketplace.App.Services;

namespace Marketplace.App.Models;

public class ProductModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string Description { get; set; } = "";
    public string? ImagePath { get; set; }
    public int? PackQuantity { get; set; }
    public int StockQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public double AverageRating { get; set; }

    public const string NoPhotoUrl = ApiService.BaseUrl + "/images/no-photo.png";

    public string ImageUrl => ImagePath?.StartsWith('/') == true ? ApiService.BaseUrl + ImagePath : NoPhotoUrl;
    public bool CanBuy => IsAvailable && StockQuantity > 0;
    public string StockText => !IsAvailable ? "Недоступен" : StockQuantity > 0 ? $"В наличии: {StockQuantity} шт." : "Нет в наличии";
    public string PackText => PackQuantity.HasValue ? $"В упаковке: {PackQuantity} шт." : "";
}

public class CategoryModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class PickupPointModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Display => $"{Name} ({Address})";
}

public class CartItemModel
{
    public int Id { get; set; }
    public int ClothingId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public decimal Total { get; set; }
}

public class CartResponse
{
    public List<CartItemModel> Items { get; set; } = new();
    public decimal TotalSum { get; set; }
}

public class FavoriteModel
{
    public int ClothingId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
}

public class ReviewModel
{
    public int Id { get; set; }
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string UserName { get; set; } = "";
}

public class ReviewsResponse
{
    public double AverageRating { get; set; }
    public List<ReviewModel> Reviews { get; set; } = new();
}

public class OrderItemModel
{
    public int ClothingId { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal PriceAtPurchase { get; set; }
    public decimal Total { get; set; }
}

public class OrderModel
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "";
    public decimal TotalPrice { get; set; }
    public string DeliveryType { get; set; } = "";
    public string? DeliveryAddress { get; set; }
    public string? PickupPoint { get; set; }
    public string UserLogin { get; set; } = "";
    public List<OrderItemModel> Items { get; set; } = new();

    public DateTime LocalDate => DateTime.SpecifyKind(CreatedAt, DateTimeKind.Utc).ToLocalTime();
    public string Destination => DeliveryType == "Delivery" ? $"Доставка: {DeliveryAddress}" : $"ПВЗ: {PickupPoint}";
}

public record OrderLine(int ClothingId, int Quantity);
