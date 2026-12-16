using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShopApi.Controllers;
using ShopApi.DTO;

namespace ShopApi.Tests;

public class AuthAndReviewsTests
{
    private static AuthController Auth(ShopApi.Data.ShopDbContext db) => new(db, new SymmetricSecurityKey(new byte[32]));

    [Fact]
    public async Task Register_PasswordsDoNotMatch_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var result = await Auth(db).Register(new RegisterRequest("new", "123", "321"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Register_StoresHashInsteadOfPassword_AndAllowsLogin()
    {
        using var db = TestData.CreateDb();
        var auth = Auth(db);

        await auth.Register(new RegisterRequest("new", "secret", "secret"));
        var user = await db.Users.SingleAsync(u => u.Login == "new");

        Assert.NotEqual("secret", user.PasswordHash);
        Assert.IsType<OkObjectResult>(await auth.Login(new LoginRequest("new", "secret")));
        Assert.IsType<UnauthorizedObjectResult>(await auth.Login(new LoginRequest("new", "wrong")));
    }

    [Fact]
    public async Task Register_DuplicateLogin_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var result = await Auth(db).Register(new RegisterRequest("user", "1", "1"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Review_RatingOutOfRange_ReturnsBadRequest(int rating)
    {
        using var db = TestData.CreateDb();
        var result = await new ReviewsController(db).As(1).Create(new CreateReviewRequest(1, rating, "текст"));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Review_SecondReviewOnSameProduct_ReturnsBadRequest()
    {
        using var db = TestData.CreateDb();
        var controller = new ReviewsController(db).As(1);

        Assert.IsType<OkResult>(await controller.Create(new CreateReviewRequest(1, 5, "Отлично")));
        Assert.IsType<BadRequestObjectResult>(await controller.Create(new CreateReviewRequest(1, 1, "Плохо")));
    }
}
