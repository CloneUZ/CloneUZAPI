using System.Net.Mail;
using System.Text.RegularExpressions;
using CloneUZ.Api.Contracts.Auth;

namespace CloneUZ.Api.Services;

public static partial class AuthValidator
{
    public static List<string> ValidateRegister(RegisterRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Trim().Length < 2)
            errors.Add("Ім'я має містити щонайменше 2 символи.");

        if (string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Trim().Length < 2)
            errors.Add("Прізвище має містити щонайменше 2 символи.");

        if (!IsValidEmail(request.Email))
            errors.Add("Некоректний формат електронної пошти.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            errors.Add("Пароль має містити щонайменше 6 символів.");

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && !PhoneRegex().IsMatch(request.PhoneNumber.Trim()))
            errors.Add("Некоректний формат номера телефону.");

        if (request.BirthDate.HasValue && request.BirthDate.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            errors.Add("Дата народження не може бути в майбутньому.");

        return errors;
    }

    public static List<string> ValidateLogin(LoginRequest request)
    {
        var errors = new List<string>();

        if (!IsValidEmail(request.Email))
            errors.Add("Вкажіть коректний email.");

        if (string.IsNullOrWhiteSpace(request.Password))
            errors.Add("Введіть пароль.");

        return errors;
    }
    public static List<string> ValidateForgotPassword(ForgotPasswordRequest request)
    {
        var errors = new List<string>();

        if (!IsValidEmail(request.Email))
            errors.Add("Вкажіть коректний email.");

        return errors;
    }

    public static List<string> ValidateResetPassword(ResetPasswordRequest request)
    {
        var errors = new List<string>();

        if (!IsValidEmail(request.Email))
            errors.Add("Вкажіть коректний email.");

        var code = request.Code?.Trim() ?? string.Empty;
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            errors.Add("Код відновлення має складатися з 6 цифр.");

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            errors.Add("Новий пароль має містити щонайменше 6 символів.");
        else if (request.NewPassword.Length > 128)
            errors.Add("Новий пароль не може перевищувати 128 символів.");

        return errors;
    }

    
        public static List<string> ValidateUpdateProfile(UpdateProfileRequest request, DateOnly todayUtc)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Trim().Length < 2)
            errors.Add("Ім'я має містити щонайменше 2 символи.");
        else if (request.FirstName.Trim().Length > 100)
            errors.Add("Ім'я не може перевищувати 100 символів.");

        if (string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Trim().Length < 2)
            errors.Add("Прізвище має містити щонайменше 2 символи.");
        else if (request.LastName.Trim().Length > 100)
            errors.Add("Прізвище не може перевищувати 100 символів.");

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber) && !PhoneRegex().IsMatch(request.PhoneNumber.Trim()))
            errors.Add("Некоректний формат номера телефону.");

        if (request.BirthDate.HasValue && request.BirthDate.Value > todayUtc)
            errors.Add("Дата народження не може бути в майбутньому.");

        if (request.Citizenship is not null && request.Citizenship.Trim().Length > 100)
            errors.Add("Поле громадянства не може перевищувати 100 символів.");

        if (request.DocumentNumber is not null && request.DocumentNumber.Trim().Length > 64)
            errors.Add("Номер документа не може перевищувати 64 символи.");

        return errors;
    }

    public static List<string> ValidateChangePassword(ChangePasswordRequest request, bool hasExistingPassword)
    {
        var errors = new List<string>();

        if (hasExistingPassword && string.IsNullOrWhiteSpace(request.CurrentPassword))
            errors.Add("Введіть поточний пароль.");

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            errors.Add("Новий пароль має містити щонайменше 6 символів.");
        else if (request.NewPassword.Length > 128)
            errors.Add("Новий пароль не може перевищувати 128 символів.");

        if (hasExistingPassword &&
            !string.IsNullOrEmpty(request.CurrentPassword) &&
            request.CurrentPassword == request.NewPassword)
        {
            errors.Add("Новий пароль має відрізнятися від поточного.");
        }

        return errors;
    }


    private static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            var addr = new MailAddress(email.Trim());
            return addr.Address == email.Trim();
        }
        catch
        {
            return false;
        }
    }

    [GeneratedRegex(@"^\+?[0-9\s\-()]{10,20}$")]
    private static partial Regex PhoneRegex();
}