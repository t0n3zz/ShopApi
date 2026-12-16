using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Controllers;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Tests;

public class OrdersTests
{
    private static CreateOrderRequest Pickup(params OrderItemRequest[] items) =>
        new(items.ToList(), DeliveryTypes.Pickup, null, 1, false);

    private static CreateOrderRequest Delivery(params OrderItemRequest[] items) =>
        new(items.ToList(), DeliveryTypes.Delivery, "Москва, ул. Тверская, 1", null, false);

    [Fact]
    public async Task Create_ValidOrder_DecreasesStockAndSavesPrice()
    {
        using var db = TestData.CreateDb();
        var controller = new OrdersController(db).As(1);

        var result = await controller.Create(Pickup(new OrderItemRequest(1, 2)));

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(3, (await db.Clothings.FindAsync(1))!.StockQuantity);
        var order = await db.Orders.Include(o => o.Items).SingleAsync();
        Assert.Equal(1580, order.TotalPrice);
        Assert.Equal(790, order.Items.Single().PriceAtPurchase);
        Assert.Equal(OrderStatuses.Created, order.Status);
    }

    [Fact]
    public async Task Create_PriceChangedLater_OrderKeepsOldPrice()
    {
        using var db = TestData.CreateDb();
        await new OrdersController(db).As(1).Create(Pickup(new OrderItemRequest(1, 1)));

        (await db.Clothings.FindAsync(1))!.Price = 999;
        await db.SaveChangesAsync();

        var item = await db.OrderItems.SingleAsync();
        Assert.Equal(790, item.PriceAtPurchase);
    }

    [Fact]
    public async Task Create_NotEnoughStock_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var result = await new OrdersController(db).As(1).Create(Pickup(new OrderItemRequest(1, 6)));

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal(5, (await db.Clothings.FindAsync(1))!.StockQuantity);
        Assert.Empty(db.Orders);
    }

    [Fact]
    public async Task Create_UnavailableProduct_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var result = await new OrdersController(db).As(1).Create(Pickup(new OrderItemRequest(3, 1)));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Create_DeliveryUnder600_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var result = await new OrdersController(db).As(1).Create(Delivery(new OrderItemRequest(2, 2)));

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(db.Orders);
    }

    [Fact]
    public async Task Create_DeliveryFrom600_CreatesOrder()
    {
        using var db = TestData.CreateDb();
        var result = await new OrdersController(db).As(1).Create(Delivery(new OrderItemRequest(1, 1)));

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal("Москва, ул. Тверская, 1", (await db.Orders.SingleAsync()).DeliveryAddress);
    }

    [Fact]
    public async Task Create_FromCart_RemovesOnlyPurchasedItems()
    {
        using var db = TestData.CreateDb();
        db.CartItems.AddRange(
            new CartItem { UserId = 1, ClothingId = 1, Quantity = 1 },
            new CartItem { UserId = 1, ClothingId = 2, Quantity = 1 });
        await db.SaveChangesAsync();

        var request = new CreateOrderRequest(new() { new(1, 1) }, DeliveryTypes.Pickup, null, 1, true);
        await new OrdersController(db).As(1).Create(request);

        Assert.Equal(2, (await db.CartItems.SingleAsync()).ClothingId);
    }

    [Fact]
    public async Task UpdateStatus_UnknownStatus_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var controller = new OrdersController(db).As(1, Roles.Admin);
        await controller.Create(Pickup(new OrderItemRequest(1, 1)));
        var orderId = (await db.Orders.SingleAsync()).Id;

        Assert.IsType<BadRequestObjectResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest("Потерян")));
        Assert.IsType<OkResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest("Получен")));
    }

    [Fact]
    public async Task UpdateStatus_Cancel_ReturnsStockAndLocksOrder()
    {
        using var db = TestData.CreateDb();
        var controller = new OrdersController(db).As(1, Roles.Admin);
        await controller.Create(Pickup(new OrderItemRequest(1, 2)));
        var orderId = (await db.Orders.SingleAsync()).Id;

        Assert.IsType<OkResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest(OrderStatuses.Cancelled)));
        Assert.Equal(5, (await db.Clothings.FindAsync(1))!.StockQuantity);
        Assert.IsType<BadRequestObjectResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest("В обработке")));
    }

    [Fact]
    public async Task UpdateStatus_WrongStatusForDeliveryType_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var controller = new OrdersController(db).As(1, Roles.Admin);
        await controller.Create(Pickup(new OrderItemRequest(1, 1)));
        var orderId = (await db.Orders.SingleAsync()).Id;

        Assert.IsType<BadRequestObjectResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest(OrderStatuses.InDelivery)));
        Assert.IsType<OkResult>(await controller.UpdateStatus(orderId, new UpdateStatusRequest(OrderStatuses.ReadyForPickup)));
    }
}
