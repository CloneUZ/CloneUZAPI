using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Contracts.Auth;

public sealed record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string? PhoneNumber = null,
    DateOnly? BirthDate = null,
    string? Citizenship = null,
    string? DocumentNumber = null);

public sealed record LoginRequest(
    string Email,
    string Password,
    bool RememberMe = false);

public sealed record GoogleLoginRequest(
    string IdToken,
    bool RememberMe = false);

public sealed record RefreshTokenRequest(
    string? RefreshToken = null);

public sealed record LogoutRequest(
    string? RefreshToken = null,
    bool AllDevices = false);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    UserRole Role,
    string RefreshToken = "",
    DateTime? RefreshTokenExpiresAtUtc = null);
    
public sealed record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber = null,
    DateOnly? BirthDate = null,
    string? Citizenship = null,
    string? DocumentNumber = null);

public sealed record ChangePasswordRequest(
    string? CurrentPassword,
    string NewPassword);

public sealed record UserProfileResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    UserRole Role,
    bool IsBanned,
    string? PhoneNumber,
    DateOnly? BirthDate,
    string? Citizenship,
    string? DocumentNumber,
    DateTime CreatedAtUtc,
    bool HasPassword,
    bool IsGoogleLinked);
    
public sealed record ForgotPasswordRequest(string Email);

public sealed record ForgotPasswordResponse(
    string Message,
    string? DevResetCode = null,
    DateTime? ExpiresAtUtc = null);

public sealed record ResetPasswordRequest(
    string Email,
    string Code,
    string NewPassword);
