using CloneUZ.Api.Contracts.Admin;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Tests.Services;

public sealed class AdminServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly AdminService _sut;

    public AdminServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _sut = new AdminService(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task GetAllUsersAsync_ReturnsUsersOrderedByNewestFirst()
    {
        _db.Users.AddRange(
            new User
            {
                Id = Guid.NewGuid(),
                FirstName = "Старий",
                LastName = "Юзер",
                Email = "old@example.com",
                PasswordHash = "hash",
                CreatedAtUtc = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            new User
            {
                Id = Guid.NewGuid(),
                FirstName = "Новий",
                LastName = "Юзер",
                Email = "new@example.com",
                PasswordHash = "hash",
                CreatedAtUtc = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc)
            });
        await _db.SaveChangesAsync();

        var users = await _sut.GetAllUsersAsync(CancellationToken.None);

        Assert.Equal(2, users.Count);
        Assert.Equal("new@example.com", users[0].Email);
        Assert.Equal("old@example.com", users[1].Email);
    }

    [Fact]
    public async Task UpdateBanStatusAsync_BanAndUnbanUser_UpdatesStatusAndClearsReason()
    {
        var userId = Guid.NewGuid();
        _db.Users.Add(new User
        {
            Id = userId,
            FirstName = "Тарас",
            LastName = "Шевченко",
            Email = "taras@example.com",
            PasswordHash = "hash",
            Role = UserRole.User,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var banResult = await _sut.UpdateBanStatusAsync(
            userId,
            new BanUserRequestDto(true, "  Порушення правил  "),
            CancellationToken.None);

        Assert.True(banResult.Success);
        Assert.Equal(StatusCodes.Status200OK, banResult.StatusCode);

        var bannedUser = await _db.Users.SingleAsync(u => u.Id == userId);
        Assert.True(bannedUser.IsBanned);
        Assert.Equal("Порушення правил", bannedUser.BanReason);

        var unbanResult = await _sut.UpdateBanStatusAsync(
            userId,
            new BanUserRequestDto(false, null),
            CancellationToken.None);

        Assert.True(unbanResult.Success);
        var unbannedUser = await _db.Users.SingleAsync(u => u.Id == userId);
        Assert.False(unbannedUser.IsBanned);
        Assert.Null(unbannedUser.BanReason);
    }

    [Fact]
    public async Task UpdateBanStatusAsync_AdminUser_Returns403Forbidden()
    {
        var adminId = Guid.NewGuid();
        _db.Users.Add(new User
        {
            Id = adminId,
            FirstName = "Головний",
            LastName = "Адмін",
            Email = "admin@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var (success, error, statusCode) = await _sut.UpdateBanStatusAsync(
            adminId,
            new BanUserRequestDto(true, "Спроба бану"),
            CancellationToken.None);

        Assert.False(success);
        Assert.Equal(StatusCodes.Status403Forbidden, statusCode);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task DeleteUserAsync_AdminUser_Returns403Forbidden()
    {
        var adminId = Guid.NewGuid();
        _db.Users.Add(new User
        {
            Id = adminId,
            FirstName = "Головний",
            LastName = "Адмін",
            Email = "admin@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var (success, error, statusCode) = await _sut.DeleteUserAsync(adminId, CancellationToken.None);

        Assert.False(success);
        Assert.Equal(StatusCodes.Status403Forbidden, statusCode);
        Assert.NotNull(error);
        Assert.Equal(1, await _db.Users.CountAsync());
    }

    [Fact]
    public async Task DeleteUserAsync_NonExistentUser_Returns404NotFound()
    {
        var (success, error, statusCode) = await _sut.DeleteUserAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(success);
        Assert.Equal(StatusCodes.Status404NotFound, statusCode);
        Assert.NotNull(error);
    }
}