using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController : ControllerBase
{
    private readonly ShopDbContext _db;
    public CartController(ShopDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetCart()
    {
        var userId = User.GetUserId();
        var items = await _db.CartItems
            .Where(c => c.UserId == userId)
            .Select(c => new
            {
                c.Id,
                c.ClothingId,
                c.Clothing.Name,
                c.Clothing.Price,
                c.Quantity,
                Total = c.Clothing.Price * c.Quantity,
                c.Clothing.ImagePath
            })
            .ToListAsync();

        return Ok(new { Items = items, TotalSum = items.Sum(i => i.Total) });
    }

    [HttpPost]
    public async Task<IActionResult> Add(AddToCartRequest request)
    {
        if (request.Quantity is <= 0 or > 1000) return BadRequest("Количество должно быть от 1 до 1000");
        var userId = User.GetUserId();
        var product = await _db.Clothings.FindAsync(request.ClothingId);
        if (product == null || !product.IsAvailable) return BadRequest("Товар недоступен");

        var item = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ClothingId == request.ClothingId);
        var newQuantity = (item?.Quantity ?? 0) + request.Quantity;
        if (newQuantity > product.StockQuantity) return BadRequest($"На складе только {product.StockQuantity} шт.");

        if (item == null)
            _db.CartItems.Add(new CartItem { UserId = userId, ClothingId = request.ClothingId, Quantity = newQuantity });
        else
            item.Quantity = newQuantity;

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPatch("{cartItemId}")]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, UpdateCartRequest request)
    {
        var userId = User.GetUserId();
        var item = await _db.CartItems.Include(c => c.Clothing)
            .FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);
        if (item == null) return NotFound();

        if (request.Quantity <= 0)
            _db.CartItems.Remove(item);
        else if (request.Quantity > item.Clothing.StockQuantity)
            return BadRequest($"На складе только {item.Clothing.StockQuantity} шт.");
        else
            item.Quantity = request.Quantity;

        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{cartItemId}")]
    public async Task<IActionResult> Delete(int cartItemId)
    {
        var userId = User.GetUserId();
        var item = await _db.CartItems.FirstOrDefaultAsync(c => c.Id == cartItemId && c.UserId == userId);
        if (item == null) return NotFound();

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
