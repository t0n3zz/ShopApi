namespace ShopApi.Models;

public class Order
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = OrderStatuses.Created;
    public decimal TotalPrice { get; set; }
    public string DeliveryType { get; set; } = DeliveryTypes.Pickup;
    public string? DeliveryAddress { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int? PickupPointId { get; set; }
    public PickupPoint? PickupPoint { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}

public static class DeliveryTypes
{
    public const string Pickup = "Pickup";
    public const string Delivery = "Delivery";
    public const decimal MinDeliverySum = 600;
}

public static class OrderStatuses
{
    public const string Created = "Оформлен";

    public static readonly string[] All =
    {
        Created, "В обработке", "Передан в доставку", "Готов к выдаче", "Получен", "Отменён"
    };
}
