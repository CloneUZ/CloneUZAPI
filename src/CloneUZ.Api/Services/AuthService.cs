using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CloneUZ.Api.Contracts.Auth;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CloneUZ.Api.Services;

public interface IAuthService
{
    Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct);
    Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> RefreshAsync(string? rawRefreshToken, CancellationToken ct);
    Task LogoutAsync(string? rawRefreshToken, Guid? userId, bool allDevices, CancellationToken ct);
    Task<(UserProfileResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> UpdateProfileAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken ct);
    Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, CancellationToken ct);
    Task<(ForgotPasswordResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> ForgotPasswordAsync(
        ForgotPasswordRequest request, bool includeDevCode, CancellationToken ct);
    Task<(bool Success, IReadOnlyList<string> Errors, int StatusCode)> ResetPasswordAsync(
        ResetPasswordRequest request, CancellationToken ct);


}

public sealed class AuthService(
    AppDbContext db,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    IGoogleTokenValidator googleTokenValidator) : IAuthService
{
    private const int DefaultRefreshDays = 7;
    private const int RememberMeRefreshDays = 30;
    private const int PasswordResetCodeMinutes = 15;
    private const int MaxPasswordResetAttempts = 5;

    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> RegisterAsync(
        RegisterRequest request, CancellationToken ct)
    {
        var validationErrors = AuthValidator.ValidateRegister(request);
        if (validationErrors.Count > 0)
            return (null, validationErrors, StatusCodes.Status400BadRequest);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var exists = await db.Users.AnyAsync(u => u.Email == normalizedEmail, ct);
        if (exists)
            return (null, ["Користувач із такою поштою вже зареєстрований."], StatusCodes.Status409Conflict);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = normalizedEmail,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = UserRole.User,
            PhoneNumber = request.PhoneNumber?.Trim(),
            BirthDate = request.BirthDate,
            Citizenship = request.Citizenship?.Trim(),
            DocumentNumber = request.DocumentNumber?.Trim(),
            CreatedAtUtc = now
        };

        db.Users.Add(user);

        var refreshLifetime = TimeSpan.FromDays(DefaultRefreshDays);

        
        
        var (rawRefreshToken, refreshEntity) = CreateRefreshTokenEntity(user.Id, now, refreshLifetime);
        db.RefreshTokens.Add(refreshEntity);

        await db.SaveChangesAsync(ct);

        return (GenerateTokenResponse(user, rawRefreshToken, refreshEntity.ExpiresAtUtc), [], StatusCodes.Status201Created);
    }

    public async Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> LoginAsync(
        LoginRequest request, CancellationToken ct)
    {
        var validationErrors = AuthValidator.ValidateLogin(request);
        if (validationErrors.Count > 0)
            return (null, validationErrors, StatusCodes.Status400BadRequest);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null)
            return (null, ["Невірний email або пароль."], StatusCodes.Status401Unauthorized);

        if (string.IsNullOrEmpty(user.PasswordHash))
            return (null, ["Цей акаунт створено через Google. Використайте вхід через Google."], StatusCodes.Status401Unauthorized);

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return (null, ["Невірний email або пароль."], StatusCodes.Status401Unauthorized);

        if (user.IsBanned)
            return (null, [$"Акаунт заблоковано. Причина: {user.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var refreshLifetime = TimeSpan.FromDays(request.RememberMe ? RememberMeRefreshDays : DefaultRefreshDays);
        var (rawRefreshToken, refreshEntity) = CreateRefreshTokenEntity(user.Id, now, refreshLifetime);
        db.RefreshTokens.Add(refreshEntity);

        await db.SaveChangesAsync(ct);

        return (GenerateTokenResponse(user, rawRefreshToken, refreshEntity.ExpiresAtUtc), [], StatusCodes.Status200OK);
    }

    public async Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> GoogleLoginAsync(
        GoogleLoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.IdToken))
            return (null, ["Google ID-токен відсутній."], StatusCodes.Status400BadRequest);

        var (googleUser, error, validationStatus) = await googleTokenValidator.ValidateAsync(request.IdToken.Trim());
        if (googleUser is null)
            return (null, [error ?? "Недійсний Google-токен."], validationStatus);

        if (!googleUser.EmailVerified)
            return (null, ["Email у Google-акаунті не підтверджено."], StatusCodes.Status401Unauthorized);

        var normalizedEmail = googleUser.Email.Trim().ToLowerInvariant();
        var now = timeProvider.GetUtcNow().UtcDateTime;

        var user = await db.Users.FirstOrDefaultAsync(
            u => u.GoogleId == googleUser.Subject || u.Email == normalizedEmail, ct);

        if (user is not null && user.IsBanned)
            return (null, [$"Акаунт заблоковано. Причина: {user.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                FirstName = googleUser.FirstName,
                LastName = googleUser.LastName,
                Email = normalizedEmail,
                PasswordHash = null,
                GoogleId = googleUser.Subject,
                Role = UserRole.User,
                CreatedAtUtc = now
            };

            db.Users.Add(user);
        }
        else if (user.GoogleId is null)
        {
            user.GoogleId = googleUser.Subject;
        }
        else if (user.GoogleId != googleUser.Subject)
        {
            return (null, ["Ця пошта вже прив'язана до іншого Google-акаунта."], StatusCodes.Status409Conflict);
        }

        var refreshLifetime = TimeSpan.FromDays(request.RememberMe ? RememberMeRefreshDays : DefaultRefreshDays);
        var (rawRefreshToken, refreshEntity) = CreateRefreshTokenEntity(user.Id, now, refreshLifetime);
        db.RefreshTokens.Add(refreshEntity);

        await db.SaveChangesAsync(ct);

        return (GenerateTokenResponse(user, rawRefreshToken, refreshEntity.ExpiresAtUtc), [], StatusCodes.Status200OK);
    }

    public async Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> RefreshAsync(
        string? rawRefreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
            return (null, ["Refresh-токен відсутній."], StatusCodes.Status401Unauthorized);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tokenHash = HashToken(rawRefreshToken.Trim());

        var storedToken = await db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

        if (storedToken is null)
            return (null, ["Недійсний refresh-токен."], StatusCodes.Status401Unauthorized);

        if (storedToken.RevokedAtUtc is not null)
        {
            var activeUserTokens = await db.RefreshTokens
                .Where(rt => rt.UserId == storedToken.UserId && rt.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var active in activeUserTokens)
            {
                active.RevokedAtUtc = now;
                active.RevokedReason = "Виявлено повторне використання відкликаного токена";
            }

            await db.SaveChangesAsync(ct);
            return (null, ["Refresh-токен уже був використаний або відкликаний. Усі сесії завершено."], StatusCodes.Status401Unauthorized);
        }

        if (storedToken.ExpiresAtUtc <= now)
            return (null, ["Термін дії refresh-токена вичерпано. Увійдіть повторно."], StatusCodes.Status401Unauthorized);

        var user = storedToken.User;
        if (user is null || user.IsBanned)
        {
            storedToken.RevokedAtUtc = now;
            storedToken.RevokedReason = "Акаунт заблоковано або видалено";
            await db.SaveChangesAsync(ct);
            return (null, [$"Акаунт заблоковано. Причина: {user?.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);
        }

        var lifetime = storedToken.ExpiresAtUtc - storedToken.CreatedAtUtc;
        if (lifetime <= TimeSpan.Zero)
            lifetime = TimeSpan.FromDays(DefaultRefreshDays);

        var (newRawToken, newTokenEntity) = CreateRefreshTokenEntity(user.Id, now, lifetime);

        storedToken.RevokedAtUtc = now;
        storedToken.RevokedReason = "Rotated";
        storedToken.ReplacedByTokenHash = newTokenEntity.TokenHash;

        db.RefreshTokens.Add(newTokenEntity);
        await db.SaveChangesAsync(ct);

        return (GenerateTokenResponse(user, newRawToken, newTokenEntity.ExpiresAtUtc), [], StatusCodes.Status200OK);
    }

    public async Task LogoutAsync(string? rawRefreshToken, Guid? userId, bool allDevices, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (allDevices && userId.HasValue)
        {
            var tokens = await db.RefreshTokens
                .Where(rt => rt.UserId == userId.Value && rt.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var token in tokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "Logout from all devices";
            }

            await db.SaveChangesAsync(ct);
            return;
        }

        if (!string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            var tokenHash = HashToken(rawRefreshToken.Trim());
            var token = await db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.RevokedAtUtc == null, ct);

            if (token is not null)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "User logout";
                await db.SaveChangesAsync(ct);
            }
            return;
        }

        if (userId.HasValue)
        {
            var tokens = await db.RefreshTokens
                .Where(rt => rt.UserId == userId.Value && rt.RevokedAtUtc == null)
                .ToListAsync(ct);

            foreach (var token in tokens)
            {
                token.RevokedAtUtc = now;
                token.RevokedReason = "User logout";
            }

            await db.SaveChangesAsync(ct);
        }
    }
        public async Task<(UserProfileResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> UpdateProfileAsync(
        Guid userId, UpdateProfileRequest request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return (null, ["Користувача не знайдено."], StatusCodes.Status404NotFound);

        if (user.IsBanned)
            return (null, [$"Акаунт заблоковано. Причина: {user.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);

        var todayUtc = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var validationErrors = AuthValidator.ValidateUpdateProfile(request, todayUtc);
        if (validationErrors.Count > 0)
            return (null, validationErrors, StatusCodes.Status400BadRequest);

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        user.BirthDate = request.BirthDate;
        user.Citizenship = NormalizeOptional(request.Citizenship);
        user.DocumentNumber = NormalizeOptional(request.DocumentNumber);

        await db.SaveChangesAsync(ct);

        return (new UserProfileResponse(
            Id: user.Id,
            FirstName: user.FirstName,
            LastName: user.LastName,
            Email: user.Email,
            Role: user.Role,
            IsBanned: user.IsBanned,
            PhoneNumber: user.PhoneNumber,
            BirthDate: user.BirthDate,
            Citizenship: user.Citizenship,
            DocumentNumber: user.DocumentNumber,
            CreatedAtUtc: user.CreatedAtUtc,
            HasPassword: !string.IsNullOrEmpty(user.PasswordHash),
            IsGoogleLinked: !string.IsNullOrEmpty(user.GoogleId)),
            [],
            StatusCodes.Status200OK);
    }

    public async Task<(AuthResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> ChangePasswordAsync(
        Guid userId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return (null, ["Користувача не знайдено."], StatusCodes.Status404NotFound);

        if (user.IsBanned)
            return (null, [$"Акаунт заблоковано. Причина: {user.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);

        var hasExistingPassword = !string.IsNullOrEmpty(user.PasswordHash);
        var validationErrors = AuthValidator.ValidateChangePassword(request, hasExistingPassword);
        if (validationErrors.Count > 0)
            return (null, validationErrors, StatusCodes.Status400BadRequest);

        if (hasExistingPassword && !BCrypt.Net.BCrypt.Verify(request.CurrentPassword!, user.PasswordHash))
            return (null, ["Поточний пароль вказано невірно."], StatusCodes.Status400BadRequest);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        var activeTokens = await db.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = "Password changed";
        }

        var (newRawRefreshToken, newRefreshEntity) = CreateRefreshTokenEntity(
            user.Id, now, TimeSpan.FromDays(DefaultRefreshDays));
        db.RefreshTokens.Add(newRefreshEntity);

        await db.SaveChangesAsync(ct);

        return (GenerateTokenResponse(user, newRawRefreshToken, newRefreshEntity.ExpiresAtUtc),
            [],
            StatusCodes.Status200OK);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
  public async Task<(ForgotPasswordResponse? Response, IReadOnlyList<string> Errors, int StatusCode)> ForgotPasswordAsync(
        ForgotPasswordRequest request, bool includeDevCode, CancellationToken ct)
    {
        var validationErrors = AuthValidator.ValidateForgotPassword(request);
        if (validationErrors.Count > 0)
            return (null, validationErrors, StatusCodes.Status400BadRequest);

        const string genericMessage = "Якщо акаунт із таким email існує, код для скидання пароля сформовано.";
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null || user.IsBanned)
            return (new ForgotPasswordResponse(genericMessage), [], StatusCodes.Status200OK);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var activeCodes = await db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAtUtc == null && t.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var existing in activeCodes)
        {
            existing.RevokedAtUtc = now;
            existing.RevokedReason = "Superseded by new request";
        }

        var rawCode = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var resetEntity = new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CodeHash = BCrypt.Net.BCrypt.HashPassword(rawCode),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(PasswordResetCodeMinutes)
        };

        db.PasswordResetTokens.Add(resetEntity);
        await db.SaveChangesAsync(ct);

        return (new ForgotPasswordResponse(
                Message: genericMessage,
                DevResetCode: includeDevCode ? rawCode : null,
                ExpiresAtUtc: includeDevCode ? resetEntity.ExpiresAtUtc : null),
            [],
            StatusCodes.Status200OK);
    }

    public async Task<(bool Success, IReadOnlyList<string> Errors, int StatusCode)> ResetPasswordAsync(
        ResetPasswordRequest request, CancellationToken ct)
    {
        var validationErrors = AuthValidator.ValidateResetPassword(request);
        if (validationErrors.Count > 0)
            return (false, validationErrors, StatusCodes.Status400BadRequest);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var code = request.Code.Trim();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, ct);

        if (user is null)
            return (false, ["Недійсний або прострочений код відновлення."], StatusCodes.Status400BadRequest);

        if (user.IsBanned)
            return (false, [$"Акаунт заблоковано. Причина: {user.BanReason ?? "не вказана"}"], StatusCodes.Status403Forbidden);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var activeToken = await db.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAtUtc == null && t.RevokedAtUtc == null)
            .OrderByDescending(t => t.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (activeToken is null || activeToken.ExpiresAtUtc <= now)
            return (false, ["Недійсний або прострочений код відновлення."], StatusCodes.Status400BadRequest);

        if (!BCrypt.Net.BCrypt.Verify(code, activeToken.CodeHash))
        {
            activeToken.FailedAttempts++;
            if (activeToken.FailedAttempts >= MaxPasswordResetAttempts)
            {
                activeToken.RevokedAtUtc = now;
                activeToken.RevokedReason = "Too many failed attempts";
            }

            await db.SaveChangesAsync(ct);
            return (false, ["Недійсний або прострочений код відновлення."], StatusCodes.Status400BadRequest);
        }

        activeToken.UsedAtUtc = now;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

        var activeRefreshTokens = await db.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var token in activeRefreshTokens)
        {
            token.RevokedAtUtc = now;
            token.RevokedReason = "Password reset";
        }

        await db.SaveChangesAsync(ct);
        return (true, [], StatusCodes.Status200OK);
    }

    private static (string RawToken, RefreshToken Entity) CreateRefreshTokenEntity(
        Guid userId, DateTime now, TimeSpan lifetime)
    {
        var rawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = HashToken(rawToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(lifetime)
        };

        return (rawToken, entity);
    }

    private static string HashToken(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(bytes);
    }

    private AuthResponse GenerateTokenResponse(User user, string rawRefreshToken, DateTime refreshExpiresAtUtc)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_jwt.ExpiresMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim()),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return new AuthResponse(
            AccessToken: tokenString,
            ExpiresAtUtc: expires,
            UserId: user.Id,
            Email: user.Email,
            FirstName: user.FirstName,
            LastName: user.LastName,
            Role: user.Role,
            RefreshToken: rawRefreshToken,
            RefreshTokenExpiresAtUtc: refreshExpiresAtUtc);
    }
}
