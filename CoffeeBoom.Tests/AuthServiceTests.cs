using IdentityService.Application;
using IdentityService.Domain;
using IdentityService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBoom.Tests;

public class AuthServiceTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task Register_HashesPasswordAndReturnsPublicUserData()
    {
        var context = CreateDbContext();
        var service = new AuthService(
            context,
            new Pbkdf2PasswordHasher(),
            new FakeJwtTokenGenerator());

        var result = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Mukha Admin",
            Email = "admin@coffeeboom.kz",
            Password = "12345",
            Role = "Admin"
        });

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("admin@coffeeboom.kz", result.Value.Email);
        Assert.Equal("Admin", result.Value.Role);

        var storedUser = await context.Users.SingleAsync();
        Assert.NotEqual("12345", storedUser.PasswordHash);
        Assert.StartsWith("PBKDF2$", storedUser.PasswordHash);
    }

    [Fact]
    public async Task Login_WithValidPassword_ReturnsJwtAndRole()
    {
        var context = CreateDbContext();
        var service = new AuthService(
            context,
            new Pbkdf2PasswordHasher(),
            new FakeJwtTokenGenerator());

        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Mukha User",
            Email = "user@coffeeboom.kz",
            Password = "12345",
            Role = "User"
        });

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "user@coffeeboom.kz",
            Password = "12345"
        });

        Assert.NotNull(response);
        Assert.Equal("test-token", response.Token);
        Assert.Equal("user@coffeeboom.kz", response.Email);
        Assert.Equal("User", response.Role);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsNull()
    {
        var context = CreateDbContext();
        var service = new AuthService(
            context,
            new Pbkdf2PasswordHasher(),
            new FakeJwtTokenGenerator());

        await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Mukha User",
            Email = "user@coffeeboom.kz",
            Password = "12345",
            Role = "User"
        });

        var response = await service.LoginAsync(new LoginRequest
        {
            Email = "user@coffeeboom.kz",
            Password = "bad-password"
        });

        Assert.Null(response);
    }

    [Fact]
    public async Task Register_InvalidRole_ReturnsFailure()
    {
        var context = CreateDbContext();
        var service = new AuthService(
            context,
            new Pbkdf2PasswordHasher(),
            new FakeJwtTokenGenerator());

        var result = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "Mukha Manager",
            Email = "manager@coffeeboom.kz",
            Password = "12345",
            Role = "Manager"
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("Role must be Admin or User.", result.ErrorMessage);
        Assert.Empty(context.Users);
    }

    private sealed class FakeJwtTokenGenerator : IJwtTokenGenerator
    {
        public string GenerateToken(AppUser user)
        {
            return "test-token";
        }
    }
}
