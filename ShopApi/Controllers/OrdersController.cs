using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly ShopDbContext _db;
    public OrdersController(ShopDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (request.Items == null || request.Items.Count == 0) return BadRequest("Заказ пуст");
        if (request.Items.Any(i => i.Quantity <= 0)) return BadRequest("Количество должно быть больше нуля");

        var userId = User.GetUserId();
        var ids = request.Items.Select(i => i.ClothingId).Distinct().ToList();
        var products = await _db.Clothings.Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);

        var order = new Order { UserId = userId, Status = OrderStatuses.Created, CreatedAt = DateTime.UtcNow };

        foreach (var item in request.Items.GroupBy(i => i.ClothingId))
        {
            var quantity = item.Sum(i => i.Quantity);
            if (!products.TryGetValue(item.Key, out var product) || !product.IsAvailable)
                return BadRequest("Товар недоступен для покупки");
            if (product.StockQuantity < quantity)
                return BadRequest($"Недостаточно товара «{product.Name}» на складе (осталось {product.StockQuantity})");

            order.Items.Add(new OrderItem { ClothingId = product.Id, Quantity = quantity, PriceAtPurchase = product.Price });
        }

        order.TotalPrice = order.Items.Sum(i => i.PriceAtPurchase * i.Quantity);

        if (request.DeliveryType == DeliveryTypes.Delivery)
        {
            if (order.TotalPrice < DeliveryTypes.MinDeliverySum)
                return BadRequest($"Доставка доступна для заказов от {DeliveryTypes.MinDeliverySum} ₽, выберите ПВЗ");
            if (string.IsNullOrWhiteSpace(request.DeliveryAddress))
                return BadRequest("Укажите адрес доставки");
            order.DeliveryType = DeliveryTypes.Delivery;
            order.DeliveryAddress = request.DeliveryAddress.Trim();
        }
        else if (request.DeliveryType == DeliveryTypes.Pickup)
        {
            if (request.PickupPointId == null || !await _db.PickupPoints.AnyAsync(p => p.Id == request.PickupPointId))
                return BadRequest("Выберите ПВЗ");
            order.DeliveryType = DeliveryTypes.Pickup;
            order.PickupPointId = request.PickupPointId;
        }
        else return BadRequest("Неизвестный способ получения");

        foreach (var item in order.Items)
            products[item.ClothingId].StockQuantity -= item.Quantity;

        if (request.FromCart)
            _db.CartItems.RemoveRange(_db.CartItems.Where(c => c.UserId == userId && ids.Contains(c.ClothingId)));

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        return Ok(new { order.Id, order.TotalPrice, order.Status });
    }

    [HttpGet]
    public async Task<IActionResult> GetHistory(string sort = "desc")
    {
        var userId = User.GetUserId();
        return Ok(await Project(Sort(_db.Orders.Where(o => o.UserId == userId), sort)).ToListAsync());
    }

    [HttpGet("all")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> GetAll(string sort = "desc") =>
        Ok(await Project(Sort(_db.Orders, sort)).ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var query = _db.Orders.Where(o => o.Id == id);
        if (!User.IsInRole(Roles.Admin))
        {
            var userId = User.GetUserId();
            query = query.Where(o => o.UserId == userId);
        }

        var order = await Project(query).FirstOrDefaultAsync();
        return order == null ? NotFound() : Ok(order);
    }

    [HttpGet("statuses")]
    public IActionResult GetStatuses() => Ok(OrderStatuses.All);

    [HttpPatch("{id}/status")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> UpdateStatus(int id, UpdateStatusRequest request)
    {
        if (!OrderStatuses.All.Contains(request.Status)) return BadRequest("Неизвестный статус");
        var order = await _db.Orders.FindAsync(id);
        if (order == null) return NotFound();

        order.Status = request.Status;
        await _db.SaveChangesAsync();
        return Ok();
    }

    private static IQueryable<Order> Sort(IQueryable<Order> query, string sort) =>
        sort == "asc" ? query.OrderBy(o => o.CreatedAt) : query.OrderByDescending(o => o.CreatedAt);

    private static IQueryable<object> Project(IQueryable<Order> query) => query.Select(o => new
    {
        o.Id,
        o.CreatedAt,
        o.Status,
        o.TotalPrice,
        o.DeliveryType,
        o.DeliveryAddress,
        PickupPoint = o.PickupPoint == null ? null : o.PickupPoint.Name + ", " + o.PickupPoint.Address,
        UserLogin = o.User.Login,
        Items = o.Items.Select(i => new
        {
            i.ClothingId,
            i.Clothing.Name,
            i.Quantity,
            i.PriceAtPurchase,
            Total = i.PriceAtPurchase * i.Quantity
        })
    });
}
