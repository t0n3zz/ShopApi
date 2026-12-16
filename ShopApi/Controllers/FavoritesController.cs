using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/favorites")]
[Authorize]
public class FavoritesController : ControllerBase
{
    private readonly ShopDbContext _db;
    public FavoritesController(ShopDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var userId = User.GetUserId();
        var favorites = await _db.Favorites
            .Where(f => f.UserId == userId)
            .Select(f => new { f.Id, f.ClothingId, f.Clothing.Name, f.Clothing.Price, f.Clothing.IsAvailable })
            .ToListAsync();
        return Ok(favorites);
    }

    [HttpPost("{clothingId}")]
    public async Task<IActionResult> Add(int clothingId)
    {
        var userId = User.GetUserId();
        if (!await _db.Clothings.AnyAsync(c => c.Id == clothingId)) return NotFound();
        if (await _db.Favorites.AnyAsync(f => f.UserId == userId && f.ClothingId == clothingId))
            return BadRequest("Товар уже в избранном");

        _db.Favorites.Add(new Favorite { UserId = userId, ClothingId = clothingId });
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{clothingId}")]
    public async Task<IActionResult> Remove(int clothingId)
    {
        var userId = User.GetUserId();
        var favorite = await _db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ClothingId == clothingId);
        if (favorite == null) return NotFound();

        _db.Favorites.Remove(favorite);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
