using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/clothing")]
public class ProductsController : ControllerBase
{
    private const decimal MaxPrice = 1_000_000;

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };

    private readonly ShopDbContext _db;
    private readonly IWebHostEnvironment? _env;

    public ProductsController(ShopDbContext db, IWebHostEnvironment? env = null)
    {
        _db = db;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(string? search, int? categoryId, decimal? minPrice, decimal? maxPrice)
    {
        if (minPrice < 0 || maxPrice < 0) return BadRequest("Цена не может быть отрицательной");
        if (minPrice > MaxPrice || maxPrice > MaxPrice) return BadRequest($"Цена не может быть больше {MaxPrice:N0}");
        if (minPrice > maxPrice) return BadRequest("Минимальная цена больше максимальной");

        var query = _db.Clothings.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(c => c.CategoryId == categoryId);
        if (minPrice.HasValue)
            query = query.Where(c => c.Price >= minPrice);
        if (maxPrice.HasValue)
            query = query.Where(c => c.Price <= maxPrice);

        return Ok(await Project(query.OrderBy(c => c.Name)).ToListAsync());
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await Project(_db.Clothings.Where(c => c.Id == id)).FirstOrDefaultAsync();
        return product == null ? NotFound() : Ok(product);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(ProductRequest request)
    {
        var product = new Clothing();
        var error = await Apply(product, request);
        if (error != null) return BadRequest(error);

        _db.Clothings.Add(product);
        await _db.SaveChangesAsync();
        return Ok(new { product.Id });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, ProductRequest request)
    {
        var product = await _db.Clothings.FindAsync(id);
        if (product == null) return NotFound();

        var error = await Apply(product, request);
        if (error != null) return BadRequest(error);

        await _db.SaveChangesAsync();
        return Ok();
    }

    private async Task<string?> Apply(Clothing product, ProductRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return "Укажите название";
        if (r.Name.Trim().Length > 200) return "Название не длиннее 200 символов";
        if (r.Price <= 0 || r.Price > MaxPrice) return $"Цена должна быть больше нуля и не больше {MaxPrice:N0}";
        if (!string.IsNullOrWhiteSpace(r.ImagePath) && !ImageExists(r.ImagePath.Trim()))
            return "Изображение не найдено. Положите файл в папку wwwroot/images и укажите путь вида /images/hoodie.jpg";
        if (r.StockQuantity < 0) return "Остаток не может быть отрицательным";
        if (r.PackQuantity is <= 0) return "Количество в упаковке должно быть больше нуля";
        if (!await _db.Categories.AnyAsync(c => c.Id == r.CategoryId)) return "Категория не найдена";

        product.Name = r.Name.Trim();
        product.Price = r.Price;
        product.Description = r.Description ?? "";
        product.CategoryId = r.CategoryId;
        product.ImagePath = string.IsNullOrWhiteSpace(r.ImagePath) ? null : r.ImagePath.Trim();
        product.PackQuantity = r.PackQuantity;
        product.StockQuantity = r.StockQuantity;
        product.IsAvailable = r.IsAvailable;
        return null;
    }

    private bool ImageExists(string path)
    {
        if (!path.StartsWith('/') || path.Length > 260) return false;
        if (!ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant())) return false;
        if (_env == null) return true;

        var root = Path.GetFullPath(_env.WebRootPath);
        var file = Path.GetFullPath(Path.Combine(root, path.TrimStart('/')));
        return file.StartsWith(root + Path.DirectorySeparatorChar) && System.IO.File.Exists(file);
    }

    private static IQueryable<object> Project(IQueryable<Clothing> query) => query.Select(c => new
    {
        c.Id,
        c.Name,
        c.Price,
        c.Description,
        c.ImagePath,
        c.PackQuantity,
        c.StockQuantity,
        c.IsAvailable,
        c.CategoryId,
        CategoryName = c.Category.Name,
        AverageRating = c.Reviews.Average(r => (double?)r.Rating) ?? 0
    });
}
