using System.Security.Claims;
using CloneUZ.Api.Contracts.Auth;
using CloneUZ.Api.Data;
using CloneUZ.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, AppDbContext db, IWebHostEnvironment env) : ControllerBase
{
    private const string RefreshCookieName = "refreshToken";

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var (response, errors, statusCode) = await authService.RegisterAsync(request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        if (response?.RefreshTokenExpiresAtUtc is { } expiresAt)
            SetRefreshTokenCookie(response.RefreshToken, expiresAt);

        return StatusCode(statusCode, response);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var (response, errors, statusCode) = await authService.LoginAsync(request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        if (response?.RefreshTokenExpiresAtUtc is { } expiresAt)
            SetRefreshTokenCookie(response.RefreshToken, expiresAt);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshTokenRequest? request,
        CancellationToken ct)
    {
        var rawToken = Request.Cookies[RefreshCookieName] ?? request?.RefreshToken;
        var (response, errors, statusCode) = await authService.RefreshAsync(rawToken, ct);
        if (errors.Count > 0)
        {
            ClearRefreshTokenCookie();
            return StatusCode(statusCode, new { errors });
        }

        if (response?.RefreshTokenExpiresAtUtc is { } expiresAt)
            SetRefreshTokenCookie(response.RefreshToken, expiresAt);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LogoutRequest? request,
        CancellationToken ct)
    {
        var rawToken = Request.Cookies[RefreshCookieName] ?? request?.RefreshToken;
        Guid? userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId)
            ? parsedId
            : null;

        await authService.LogoutAsync(rawToken, userId, request?.AllDevices ?? false, ct);
        ClearRefreshTokenCookie();

        return Ok(new { message = "Ви успішно вийшли з системи." });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            return Unauthorized();

        var user = await db.Users
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                u.Email,
                u.Role,
                u.IsBanned,
                u.PhoneNumber,
                u.BirthDate,
                u.Citizenship,
                u.DocumentNumber,
                u.CreatedAtUtc,
                HasPassword = u.PasswordHash != null,
                IsGoogleLinked = u.GoogleId != null

            })
            .FirstOrDefaultAsync(ct);

        return user is null ? NotFound() : Ok(user);
    }
    
    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request, CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            return Unauthorized();

        var (response, errors, statusCode) = await authService.UpdateProfileAsync(userId, request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        return Ok(response);
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(rawId, out var userId))
            return Unauthorized();

        var (response, errors, statusCode) = await authService.ChangePasswordAsync(userId, request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        if (response?.RefreshTokenExpiresAtUtc is { } expiresAt)
            SetRefreshTokenCookie(response.RefreshToken, expiresAt);

        return Ok(response);
    }
    
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var (response, errors, statusCode) = await authService.ForgotPasswordAsync(
            request, env.IsDevelopment(), ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        var (_, errors, statusCode) = await authService.ResetPasswordAsync(request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        ClearRefreshTokenCookie();
        return Ok(new { message = "Пароль успішно скинуто. Увійдіть із новим паролем." });
    }


    
    [AllowAnonymous]
    [HttpPost("google")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request, CancellationToken ct)
    {
        var (response, errors, statusCode) = await authService.GoogleLoginAsync(request, ct);
        if (errors.Count > 0)
            return StatusCode(statusCode, new { errors });

        if (response?.RefreshTokenExpiresAtUtc is { } expiresAt)
            SetRefreshTokenCookie(response.RefreshToken, expiresAt);

        return Ok(response);
    }


    private void SetRefreshTokenCookie(string refreshToken, DateTime expiresAtUtc)
    {
        Response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Expires = expiresAtUtc,
            Path = "/api/auth"
        });
    }

    private void ClearRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth"
        });
    }
}