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
    private readonly FakeGoogleTokenValidator _googleValidator;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new AppDbContext(options);
        _timeProvider = new FakeTimeProvider(Now);
        _googleValidator = new FakeGoogleTokenValidator();

        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "CloneUZ.Test",
            Audience = "CloneUZ.TestClient",
            SecretKey = "super_secret_test_key_at_least_32_chars_long!",
            ExpiresMinutes = 60
        });

        _sut = new AuthService(_db, jwtOptions, _timeProvider, _googleValidator);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserWithHashedPasswordAndReturnsTokens()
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
        Assert.False(string.IsNullOrWhiteSpace(response.RefreshToken));
        Assert.Equal(Now.UtcDateTime.AddDays(7), response.RefreshTokenExpiresAtUtc);

        var savedUser = await _db.Users.SingleAsync();
        Assert.NotNull(savedUser.PasswordHash);
        Assert.NotEqual("Password123!", savedUser.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", savedUser.PasswordHash));

        var savedRefresh = await _db.RefreshTokens.SingleAsync();
        Assert.NotEqual(response.RefreshToken, savedRefresh.TokenHash);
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
    public async Task LoginAsync_ValidCredentials_Returns200AndTokens()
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
            new LoginRequest(" OLENA@example.com ", "StrongPass1", RememberMe: true),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Equal("olena@example.com", response.Email);
        Assert.Equal(Now.UtcDateTime.AddMinutes(60), response.ExpiresAtUtc);
        Assert.Equal(Now.UtcDateTime.AddDays(30), response.RefreshTokenExpiresAtUtc);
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

    [Fact]
    public async Task RefreshAsync_ValidToken_RotatesTokenAndReturnsNewPair()
    {
        var (loginResponse, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Тарас", "Шевченко", "taras@example.com", "Password123"),
            CancellationToken.None);

        _timeProvider.Advance(TimeSpan.FromHours(2));

        var (refreshResponse, errors, statusCode) = await _sut.RefreshAsync(
            loginResponse!.RefreshToken,
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(refreshResponse);
        Assert.NotEqual(loginResponse.RefreshToken, refreshResponse.RefreshToken);

        var tokens = await _db.RefreshTokens.OrderBy(t => t.CreatedAtUtc).ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.NotNull(tokens[0].RevokedAtUtc);
        Assert.Equal("Rotated", tokens[0].RevokedReason);
        Assert.Null(tokens[1].RevokedAtUtc);
    }

    [Fact]
    public async Task RefreshAsync_ReusedRevokedToken_RevokesAllUserSessionsAndReturns401()
    {
        var (registerResponse, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Леся", "Українка", "lesya@example.com", "Password123"),
            CancellationToken.None);

        var stolenOldToken = registerResponse!.RefreshToken;

        var (rotatedResponse, _, _) = await _sut.RefreshAsync(stolenOldToken, CancellationToken.None);
        Assert.NotNull(rotatedResponse);

        var (reuseResponse, errors, statusCode) = await _sut.RefreshAsync(stolenOldToken, CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Null(reuseResponse);
        Assert.Single(errors);
        Assert.All(await _db.RefreshTokens.ToListAsync(), t => Assert.NotNull(t.RevokedAtUtc));
    }

    [Fact]
    public async Task RefreshAsync_ExpiredToken_Returns401Unauthorized()
    {
        var (registerResponse, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Іван", "Франко", "franko@example.com", "Password123"),
            CancellationToken.None);

        _timeProvider.Advance(TimeSpan.FromDays(8));

        var (refreshResponse, errors, statusCode) = await _sut.RefreshAsync(
            registerResponse!.RefreshToken,
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Null(refreshResponse);
        Assert.Single(errors);
    }

    [Fact]
    public async Task LogoutAsync_RevokesTokenInDatabase()
    {
        var (registerResponse, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Григорій", "Сковорода", "skovoroda@example.com", "Password123"),
            CancellationToken.None);

        await _sut.LogoutAsync(registerResponse!.RefreshToken, registerResponse.UserId, false, CancellationToken.None);

        var storedToken = await _db.RefreshTokens.SingleAsync();
        Assert.NotNull(storedToken.RevokedAtUtc);
        Assert.Equal("User logout", storedToken.RevokedReason);
    }

    [Fact]
    public async Task GoogleLoginAsync_NewUser_CreatesAccountWithoutPasswordAndReturnsTokens()
    {
        _googleValidator.NextResult = (
            new GoogleUserInfo("google-sub-123", "Olena.Google@Example.COM", "Олена", "Савченко", true),
            null,
            StatusCodes.Status200OK);

        var (response, errors, statusCode) = await _sut.GoogleLoginAsync(
            new GoogleLoginRequest("valid-google-id-token", RememberMe: true),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Equal("olena.google@example.com", response.Email);
        Assert.Equal(Now.UtcDateTime.AddDays(30), response.RefreshTokenExpiresAtUtc);

        var saved = await _db.Users.SingleAsync();
        Assert.Equal("google-sub-123", saved.GoogleId);
        Assert.Null(saved.PasswordHash);
    }

    [Fact]
    public async Task GoogleLoginAsync_ExistingEmailUser_LinksGoogleIdWithoutDuplicate()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Максим",
            LastName = "Бондар",
            Email = "max@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass1"),
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        _googleValidator.NextResult = (
            new GoogleUserInfo("google-sub-999", "max@example.com", "Максим", "Бондар", true),
            null,
            StatusCodes.Status200OK);

        var (response, errors, statusCode) = await _sut.GoogleLoginAsync(
            new GoogleLoginRequest("valid-token"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);

        var saved = await _db.Users.SingleAsync();
        Assert.Equal("google-sub-999", saved.GoogleId);
    }

    [Fact]
    public async Task GoogleLoginAsync_InvalidToken_Returns401Unauthorized()
    {
        _googleValidator.NextResult = (null, "Недійсний або прострочений Google-токен.", StatusCodes.Status401Unauthorized);

        var (response, errors, statusCode) = await _sut.GoogleLoginAsync(
            new GoogleLoginRequest("bad-token"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Null(response);
        Assert.Single(errors);
    }

    [Fact]
    public async Task LoginAsync_GoogleOnlyUserWithoutPassword_Returns401Unauthorized()
    {
        _db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Google",
            LastName = "User",
            Email = "onlygoogle@example.com",
            PasswordHash = null,
            GoogleId = "sub-only-google",
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, errors, statusCode) = await _sut.LoginAsync(
            new LoginRequest("onlygoogle@example.com", "SomePassword123"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Null(response);
        Assert.Single(errors);
    }
    
        [Fact]
    public async Task UpdateProfileAsync_ValidRequest_UpdatesFieldsAndNormalizesWhitespace()
    {
        var (registered, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Ім'я", "Прізвище", "profile@example.com", "Password123!"),
            CancellationToken.None);

        var (response, errors, statusCode) = await _sut.UpdateProfileAsync(
            registered!.UserId,
            new UpdateProfileRequest(
                FirstName: "  Олександр ",
                LastName: " Мельник ",
                PhoneNumber: " +380501234567 ",
                BirthDate: new DateOnly(2000, 5, 10),
                Citizenship: " Україна ",
                DocumentNumber: "   "),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Equal("Олександр", response.FirstName);
        Assert.Equal("Мельник", response.LastName);
        Assert.Equal("+380501234567", response.PhoneNumber);
        Assert.Equal(new DateOnly(2000, 5, 10), response.BirthDate);
        Assert.Equal("Україна", response.Citizenship);
        Assert.Null(response.DocumentNumber);
        Assert.True(response.HasPassword);
        Assert.False(response.IsGoogleLinked);

        var saved = await _db.Users.FindAsync(registered.UserId);
        Assert.Equal("Олександр", saved!.FirstName);
        Assert.Null(saved.DocumentNumber);
    }

    [Fact]
    public async Task UpdateProfileAsync_InvalidData_Returns400BadRequest()
    {
        var (registered, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Іван", "Коваленко", "invalid-prof@example.com", "Password123!"),
            CancellationToken.None);

        var futureDate = DateOnly.FromDateTime(Now.UtcDateTime).AddDays(1);
        var (response, errors, statusCode) = await _sut.UpdateProfileAsync(
            registered!.UserId,
            new UpdateProfileRequest(" ", "А", "abc", futureDate),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Null(response);
        Assert.True(errors.Count >= 4);
    }

    [Fact]
    public async Task ChangePasswordAsync_ValidCurrentPassword_UpdatesHashRevokesOldTokensAndReturnsNewPair()
    {
        var (registered, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Марія", "Литвин", "changepw@example.com", "OldPass123!"),
            CancellationToken.None);

        var (response, errors, statusCode) = await _sut.ChangePasswordAsync(
            registered!.UserId,
            new ChangePasswordRequest("OldPass123!", "NewPass456!"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.NotEqual(registered.RefreshToken, response.RefreshToken);

        var saved = await _db.Users.FindAsync(registered.UserId);
        Assert.True(BCrypt.Net.BCrypt.Verify("NewPass456!", saved!.PasswordHash));
        Assert.False(BCrypt.Net.BCrypt.Verify("OldPass123!", saved.PasswordHash));

        var tokens = await _db.RefreshTokens.ToListAsync();
        Assert.Equal(2, tokens.Count);
        var revoked = Assert.Single(tokens, t => t.RevokedAtUtc != null);
        Assert.Equal("Password changed", revoked.RevokedReason);
        Assert.Single(tokens, t => t.RevokedAtUtc == null);
    }

    [Fact]
    public async Task ChangePasswordAsync_WrongCurrentPassword_Returns400WithoutChangingHash()
    {
        var (registered, _, _) = await _sut.RegisterAsync(
            new RegisterRequest("Петро", "Гриценко", "wrongpw@example.com", "OldPass123!"),
            CancellationToken.None);

        var (response, errors, statusCode) = await _sut.ChangePasswordAsync(
            registered!.UserId,
            new ChangePasswordRequest("WrongPass!", "NewPass456!"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Null(response);
        Assert.Single(errors);

        var saved = await _db.Users.FindAsync(registered.UserId);
        Assert.True(BCrypt.Net.BCrypt.Verify("OldPass123!", saved!.PasswordHash));
    }

    [Fact]
    public async Task ChangePasswordAsync_GoogleOnlyUser_SetsInitialPasswordWithoutCurrentPassword()
    {
        var userId = Guid.NewGuid();
        _db.Users.Add(new User
        {
            Id = userId,
            FirstName = "Google",
            LastName = "User",
            Email = "setpw@example.com",
            PasswordHash = null,
            GoogleId = "sub-google-setpw",
            CreatedAtUtc = Now.UtcDateTime
        });
        await _db.SaveChangesAsync();

        var (response, errors, statusCode) = await _sut.ChangePasswordAsync(
            userId,
            new ChangePasswordRequest(null, "MyNewPass1!"),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);

        var saved = await _db.Users.FindAsync(userId);
        Assert.NotNull(saved!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("MyNewPass1!", saved.PasswordHash));
        Assert.Equal("sub-google-setpw", saved.GoogleId);
    }
    
        [Fact]
    public async Task ForgotPasswordAsync_ExistingUser_StoresHashedCodeAndHidesCodeOutsideDev()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Ірина",
            LastName = "Коваль",
            Email = "iryna@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123"),
            CreatedAtUtc = Now.UtcDateTime
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var (devResp, devErrors, devStatus) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("Iryna@Example.com"), includeDevCode: true, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, devStatus);
        Assert.Empty(devErrors);
        Assert.NotNull(devResp?.DevResetCode);
        Assert.Equal(6, devResp.DevResetCode!.Length);
        Assert.Equal(Now.UtcDateTime.AddMinutes(15), devResp.ExpiresAtUtc);

        var stored = await _db.PasswordResetTokens.SingleAsync();
        Assert.NotEqual(devResp.DevResetCode, stored.CodeHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(devResp.DevResetCode, stored.CodeHash));

        var (prodResp, prodErrors, prodStatus) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("iryna@example.com"), includeDevCode: false, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, prodStatus);
        Assert.Empty(prodErrors);
        Assert.Null(prodResp?.DevResetCode);
        Assert.Null(prodResp?.ExpiresAtUtc);

        var tokens = await _db.PasswordResetTokens.OrderBy(t => t.CreatedAtUtc).ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.NotNull(tokens[0].RevokedAtUtc);
        Assert.Null(tokens[1].RevokedAtUtc);
    }

    [Fact]
    public async Task ForgotPasswordAsync_UnknownEmail_ReturnsGeneric200WithoutToken()
    {
        var (response, errors, statusCode) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("missing@example.com"), includeDevCode: true, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, statusCode);
        Assert.Empty(errors);
        Assert.NotNull(response);
        Assert.Null(response.DevResetCode);
        Assert.Empty(await _db.PasswordResetTokens.ToListAsync());
    }

    [Fact]
    public async Task ResetPasswordAsync_ValidCode_UpdatesPasswordMarksUsedAndRevokesRefreshTokens()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Тарас",
            LastName = "Мельник",
            Email = "taras@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123"),
            CreatedAtUtc = Now.UtcDateTime
        };
        _db.Users.Add(user);
        _db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = "active-refresh-hash",
            CreatedAtUtc = Now.UtcDateTime,
            ExpiresAtUtc = Now.UtcDateTime.AddDays(7)
        });
        await _db.SaveChangesAsync();

        var (forgotResp, _, _) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("taras@example.com"), includeDevCode: true, CancellationToken.None);

        var (success, errors, statusCode) = await _sut.ResetPasswordAsync(
            new ResetPasswordRequest("taras@example.com", forgotResp!.DevResetCode!, "NewStrongPass456"),
            CancellationToken.None);

        Assert.True(success);
        Assert.Empty(errors);
        Assert.Equal(StatusCodes.Status200OK, statusCode);

        var updatedUser = await _db.Users.SingleAsync();
        Assert.True(BCrypt.Net.BCrypt.Verify("NewStrongPass456", updatedUser.PasswordHash));

        var usedToken = await _db.PasswordResetTokens.SingleAsync();
        Assert.NotNull(usedToken.UsedAtUtc);

        var refresh = await _db.RefreshTokens.SingleAsync();
        Assert.NotNull(refresh.RevokedAtUtc);
        Assert.Equal("Password reset", refresh.RevokedReason);
    }

    [Fact]
    public async Task ResetPasswordAsync_WrongCodeFiveTimes_RevokesToken()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Олег",
            LastName = "Савчук",
            Email = "oleh@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123"),
            CreatedAtUtc = Now.UtcDateTime
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var (forgotResp, _, _) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("oleh@example.com"), includeDevCode: true, CancellationToken.None);
        var correctCode = forgotResp!.DevResetCode!;
        var wrongCode = correctCode == "000000" ? "111111" : "000000";

        for (var i = 0; i < 5; i++)
        {
            var (ok, _, code) = await _sut.ResetPasswordAsync(
                new ResetPasswordRequest("oleh@example.com", wrongCode, "NewPass123"),
                CancellationToken.None);
            Assert.False(ok);
            Assert.Equal(StatusCodes.Status400BadRequest, code);
        }

        var token = await _db.PasswordResetTokens.SingleAsync();
        Assert.Equal(5, token.FailedAttempts);
        Assert.NotNull(token.RevokedAtUtc);

        var (afterLockout, _, lockoutStatus) = await _sut.ResetPasswordAsync(
            new ResetPasswordRequest("oleh@example.com", correctCode, "NewPass123"),
            CancellationToken.None);
        Assert.False(afterLockout);
        Assert.Equal(StatusCodes.Status400BadRequest, lockoutStatus);
    }

    [Fact]
    public async Task ResetPasswordAsync_ExpiredCode_Returns400AndKeepsOldPassword()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Анна",
            LastName = "Бондар",
            Email = "anna@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("OldPass123"),
            CreatedAtUtc = Now.UtcDateTime
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var (forgotResp, _, _) = await _sut.ForgotPasswordAsync(
            new ForgotPasswordRequest("anna@example.com"), includeDevCode: true, CancellationToken.None);

        _timeProvider.Advance(TimeSpan.FromMinutes(16));

        var (success, errors, statusCode) = await _sut.ResetPasswordAsync(
            new ResetPasswordRequest("anna@example.com", forgotResp!.DevResetCode!, "NewPass123"),
            CancellationToken.None);

        Assert.False(success);
        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Single(errors);

        var savedUser = await _db.Users.SingleAsync();
        Assert.True(BCrypt.Net.BCrypt.Verify("OldPass123", savedUser.PasswordHash));
    }



    private sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
    {
        public (GoogleUserInfo? User, string? Error, int StatusCode) NextResult { get; set; } =
            (null, "Недійсний токен.", StatusCodes.Status401Unauthorized);

        public Task<(GoogleUserInfo? User, string? Error, int StatusCode)> ValidateAsync(string idToken) =>
            Task.FromResult(NextResult);
    }
}
