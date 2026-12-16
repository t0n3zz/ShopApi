using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.Models;

namespace ShopApi.Tests;

public static class TestData
{
    public static ShopDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ShopDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ShopDbContext(options);

        db.Users.Add(new User { Id = 1, Login = "user", PasswordHash = "x" });
        db.Categories.Add(new Category { Id = 1, Name = "Одежда" });
        db.Clothings.AddRange(
            new Clothing { Id = 1, Name = "Футболка", Price = 790, StockQuantity = 5, CategoryId = 1 },
            new Clothing { Id = 2, Name = "Носки", Price = 100, StockQuantity = 10, PackQuantity = 3, CategoryId = 1 },
            new Clothing { Id = 3, Name = "Брелок", Price = 150, StockQuantity = 10, IsAvailable = false, CategoryId = 1 });
        db.PickupPoints.Add(new PickupPoint { Id = 1, Name = "ПВЗ", Address = "Москва" });
        db.SaveChanges();
        return db;
    }

    public static T As<T>(this T controller, int userId, string role = Roles.User) where T : ControllerBase
    {
        var identity = new ClaimsIdentity(new[] { new Claim("sub", userId.ToString()), new Claim("role", role) }, "test", "name", "role");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
        return controller;
    }
}
