using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace CloneUZ.Api.Services;

public sealed record GoogleUserInfo(
    string Subject,
    string Email,
    string FirstName,
    string LastName,
    bool EmailVerified);

public interface IGoogleTokenValidator
{
    Task<(GoogleUserInfo? User, string? Error, int StatusCode)> ValidateAsync(string idToken);
}

public sealed class GoogleTokenValidator(IOptions<GoogleAuthOptions> options) : IGoogleTokenValidator
{
    private readonly GoogleAuthOptions _options = options.Value;

    public async Task<(GoogleUserInfo? User, string? Error, int StatusCode)> ValidateAsync(string idToken)
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            return (null, "Google OAuth не налаштовано (відсутній Google:ClientId).", StatusCodes.Status503ServiceUnavailable);
        }

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [_options.ClientId.Trim()]
            };

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            if (string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email))
                return (null, "Google-токен не містить необхідних даних користувача.", StatusCodes.Status401Unauthorized);

            var firstName = !string.IsNullOrWhiteSpace(payload.GivenName)
                ? payload.GivenName.Trim()
                : (!string.IsNullOrWhiteSpace(payload.Name) ? payload.Name.Trim() : payload.Email.Split('@')[0]);

            var lastName = payload.FamilyName?.Trim() ?? string.Empty;

            return (
                new GoogleUserInfo(
                    Subject: payload.Subject,
                    Email: payload.Email,
                    FirstName: firstName,
                    LastName: lastName,
                    EmailVerified: payload.EmailVerified),
                null,
                StatusCodes.Status200OK);
        }
        catch (InvalidJwtException)
        {
            return (null, "Недійсний або прострочений Google-токен.", StatusCodes.Status401Unauthorized);
        }
    }
}
