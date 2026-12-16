using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShopApi.Data;
using ShopApi.DTO;
using ShopApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ShopApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ShopDbContext _db;
    private readonly SymmetricSecurityKey _key;
    private readonly PasswordHasher<User> _hasher = new();

    public AuthController(ShopDbContext db, SymmetricSecurityKey key)
    {
        _db = db;
        _key = key;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var login = request.Login?.Trim() ?? "";
        if (login.Length == 0 || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Заполните логин и пароль");
        if (login.Length > 50) return BadRequest("Логин не длиннее 50 символов");
        if (request.Password.Length < 4) return BadRequest("Пароль должен быть не короче 4 символов");
        if (request.Password != request.ConfirmPassword)
            return BadRequest("Пароли не совпадают");
        if (await _db.Users.AnyAsync(u => u.Login == login))
            return BadRequest("Логин уже занят");

        var user = new User { Login = login, Role = Roles.User };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrEmpty(request.Password))
            return BadRequest("Заполните логин и пароль");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Login == request.Login.Trim());
        if (user == null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized("Неверный логин или пароль");

        return Ok(new { access_token = CreateToken(user), login = user.Login, role = user.Role });
    }

    private string CreateToken(User user)
    {
        var claims = new[]
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("name", user.Login),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: "ShopApi",
            audience: "ShopApiClient",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
