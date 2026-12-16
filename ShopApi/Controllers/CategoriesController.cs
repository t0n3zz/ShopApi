using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly ShopDbContext _db;
    public CategoriesController(ShopDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _db.Categories.OrderBy(c => c.Name).ToListAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(CategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Укажите название");

        var category = new Category { Name = request.Name.Trim() };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return Ok(category);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, CategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest("Укажите название");
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        category.Name = request.Name.Trim();
        await _db.SaveChangesAsync();
        return Ok(category);
    }
}
