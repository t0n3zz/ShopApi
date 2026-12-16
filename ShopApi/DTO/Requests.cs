namespace ShopApi.DTO;

public record LoginRequest(string Login, string Password);
public record RegisterRequest(string Login, string Password, string ConfirmPassword);

public record ProductRequest(string Name, decimal Price, string Description, int CategoryId,
    string? ImagePath, int? PackQuantity, int StockQuantity, bool IsAvailable);
public record CategoryRequest(string Name);
public record PickupPointRequest(string Name, string Address);

public record AddToCartRequest(int ClothingId, int Quantity);
public record UpdateCartRequest(int Quantity);

public record OrderItemRequest(int ClothingId, int Quantity);
public record CreateOrderRequest(List<OrderItemRequest> Items, string DeliveryType,
    string? DeliveryAddress, int? PickupPointId, bool FromCart);
public record UpdateStatusRequest(string Status);

public record CreateReviewRequest(int ClothingId, int Rating, string Text);
