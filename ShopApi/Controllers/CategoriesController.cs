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
        var error = await Validate(request, null);
        if (error != null) return BadRequest(error);

        var category = new Category { Name = request.Name.Trim() };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return Ok(category);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, CategoryRequest request)
    {
        var error = await Validate(request, id);
        if (error != null) return BadRequest(error);
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        category.Name = request.Name.Trim();
        await _db.SaveChangesAsync();
        return Ok(category);
    }

    private async Task<string?> Validate(CategoryRequest request, int? id)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) return "Укажите название";
        var name = request.Name.Trim();
        if (name.Length > 100) return "Название не длиннее 100 символов";
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != id)) return "Такая категория уже есть";
        return null;
    }
}
