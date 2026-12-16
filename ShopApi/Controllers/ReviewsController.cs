using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewsController : ControllerBase
{
    private readonly ShopDbContext _db;
    public ReviewsController(ShopDbContext db) => _db = db;

    [HttpGet("{clothingId}")]
    public async Task<IActionResult> GetForClothing(int clothingId)
    {
        var reviews = await _db.Reviews
            .Where(r => r.ClothingId == clothingId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new { r.Id, r.Rating, r.Text, r.CreatedAt, UserName = r.User.Login })
            .ToListAsync();

        var average = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0;
        return Ok(new { AverageRating = average, Reviews = reviews });
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create(CreateReviewRequest request)
    {
        if (request.Rating is < 1 or > 5) return BadRequest("Оценка должна быть от 1 до 5");
        if (request.Text?.Length > 2000) return BadRequest("Отзыв не длиннее 2000 символов");
        if (!await _db.Clothings.AnyAsync(c => c.Id == request.ClothingId)) return NotFound();

        var userId = User.GetUserId();
        if (await _db.Reviews.AnyAsync(r => r.UserId == userId && r.ClothingId == request.ClothingId))
            return BadRequest("Вы уже оставили отзыв на этот товар");

        _db.Reviews.Add(new Review
        {
            UserId = userId,
            ClothingId = request.ClothingId,
            Rating = request.Rating,
            Text = request.Text ?? ""
        });
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _db.Reviews.FindAsync(id);
        if (review == null) return NotFound();

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
