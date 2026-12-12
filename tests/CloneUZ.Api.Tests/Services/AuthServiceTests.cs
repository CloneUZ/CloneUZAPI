using CloneUZ.Api.Contracts.Auth;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace CloneUZ.Api.Tests.Services;

public sealed class AuthServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 18, 0, 0, TimeSpan.Zero);

    private readonly AppDbContext _db;
    private readonly FakeTimeProvider _timeProvider;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _timeProvider = new FakeTimeProvider(Now);

        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "CloneUZ.Test",
            Audience = "CloneUZ.TestClient",
            SecretKey = "super_secret_test_key_at_least_32_chars_long!",
            ExpiresMinutes = 60
        });

        _sut = new AuthService(_db, jwtOptions, _timeProvider);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserWithHashedPasswordAndReturnsToken()
    {
        var request = new RegisterRequest(
            FirstName: "  Дмитро ",
            LastName: " Кучинський ",
            Email: " Dima.Test@Example.COM ",
            Password: "Password123!");

        var (response, errors, statusCode) = await _sut.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Equal("dima.test@example.com", response.Email);
        Assert.Equal("Дмитро", response.FirstName);
        Assert.Equal(UserRole.User, response.Role);
        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));

        var savedUser = await _db.Users.SingleAsync();
        Assert.NotEqual("Password123!", savedUser.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", savedUser.PasswordHash));
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_Returns409Conflict()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Іван",
            LastName = "Петренко",
            Email = "ivan@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Secret123"),
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var request = new RegisterRequest("Іван", "Інший", "  IVAN@example.com ", "NewPass123");

        var (response, errors, statusCode) = await _sut.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Null(response);
        Assert.Single(errors);
    }

    [Fact]
    public async Task RegisterAsync_InvalidData_Returns400BadRequest()
    {
        var request = new RegisterRequest(
            FirstName: " ",
            LastName: "А",
            Email: "not-an-email",
            Password: "123",
            BirthDate: DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)));

        var (response, errors, statusCode) = await _sut.RegisterAsync(request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Null(response);
        Assert.True(errors.Count >= 4);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_Returns200AndToken()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Олена",
            LastName = "Коваль",
            Email = "olena@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass1"),
            Role = UserRole.User,
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, errors, statusCode) = await _sut.LoginAsync(
            new LoginRequest(" OLENA@example.com ", "StrongPass1"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Equal("olena@example.com", response.Email);
        Assert.Equal(Now.UtcDateTime.AddMinutes(60), response.ExpiresAtUtc);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_Returns401Unauthorized()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Олена",
            LastName = "Коваль",
            Email = "olena@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass1"),
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, errors, statusCode) = await _sut.LoginAsync(
            new LoginRequest("olena@example.com", "WrongPassword"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Null(response);
        Assert.Single(errors);
    }

    [Fact]
    public async Task LoginAsync_BannedUser_Returns403Forbidden()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Порушник",
            LastName = "Тестовий",
            Email = "banned@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass1"),
            IsBanned = true,
            BanReason = "Спам бронюваннями",
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, errors, statusCode) = await _sut.LoginAsync(
            new LoginRequest("banned@example.com", "StrongPass1"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, statusCode);
        Assert.Null(response);
        Assert.Contains("Спам бронюваннями", errors[0]);
    }
}