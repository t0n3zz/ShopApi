using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/pickup-points")]
public class PickupPointsController : ControllerBase
{
    private readonly ShopDbContext _db;
    public PickupPointsController(ShopDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _db.PickupPoints.OrderBy(p => p.Name).ToListAsync());

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create(PickupPointRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Address))
            return BadRequest("Укажите название и адрес");

        var point = new PickupPoint { Name = request.Name.Trim(), Address = request.Address.Trim() };
        _db.PickupPoints.Add(point);
        await _db.SaveChangesAsync();
        return Ok(point);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Update(int id, PickupPointRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Address))
            return BadRequest("Укажите название и адрес");
        var point = await _db.PickupPoints.FindAsync(id);
        if (point == null) return NotFound();

        point.Name = request.Name.Trim();
        point.Address = request.Address.Trim();
        await _db.SaveChangesAsync();
        return Ok(point);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var point = await _db.PickupPoints.FindAsync(id);
        if (point == null) return NotFound();
        if (await _db.Orders.AnyAsync(o => o.PickupPointId == id))
            return BadRequest("ПВЗ используется в заказах, удалить нельзя");

        _db.PickupPoints.Remove(point);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
