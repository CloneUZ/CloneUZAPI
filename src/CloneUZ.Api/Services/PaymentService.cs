using CloneUZ.Api.Contracts.Payment;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Realtime;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Services;

public interface IPaymentService
{
    Task<(PaymentResponseDto? Response, string? Error, int StatusCode)> ProcessPaymentAsync(
        Guid userId, ProcessPaymentRequest request, CancellationToken ct);

    Task<(PaymentResponseDto? Response, string? Error, int StatusCode)> RefundPaymentAsync(
        Guid userId, RefundPaymentRequest request, CancellationToken ct);

    Task<PaymentResponseDto?> GetTransactionStatusAsync(
        Guid userId, string transactionId, CancellationToken ct);

    Task<IReadOnlyList<PaymentResponseDto>> GetUserPaymentsAsync(
        Guid userId, CancellationToken ct);
}

public sealed class PaymentService(
    AppDbContext db,
    ISeatLockService locks,
    ISeatMapNotifier notifier,
    TimeProvider clock,
    ILogger<PaymentService> logger) : IPaymentService
{
    public async Task<(PaymentResponseDto? Response, string? Error, int StatusCode)> ProcessPaymentAsync(
        Guid userId, ProcessPaymentRequest request, CancellationToken ct)
    {
        var seatNumbers = request.Seats?.Distinct().Order().ToArray() ?? [];
        if (request.TripId == Guid.Empty || request.WagonNumber <= 0 || seatNumbers.Length == 0)
            return (null, "Вкажіть коректний рейс, вагон та хоча б одне місце.", StatusCodes.Status400BadRequest);

        if (request.Amount <= 0)
            return (null, "Сума оплати має бути більшою за нуль.", StatusCodes.Status400BadRequest);

        var digits = new string((request.CardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length is < 13 or > 19)
            return (null, "Некоректний номер платіжної картки.", StatusCodes.Status400BadRequest);

        var seats = await db.Seats
            .Where(s => s.TripId == request.TripId
                        && s.WagonNumber == request.WagonNumber
                        && seatNumbers.Contains(s.SeatNumber))
            .ToListAsync(ct);

        if (seats.Count != seatNumbers.Length)
            return (null, "Одне або декілька вказаних місць не знайдено.", StatusCodes.Status404NotFound);

        var now = clock.GetUtcNow();

        try
        {
            foreach (var seat in seats)
                seat.Sell(userId, now);
        }
        catch (InvalidOperationException ex)
        {
            return (null, ex.Message, StatusCodes.Status409Conflict);
        }

        var maskedCard = $"**** **** **** {digits[^4..]}";
        var transactionId = $"TXN-UZ-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            UserId = userId,
            TripId = request.TripId,
            WagonNumber = request.WagonNumber,
            SeatNumbers = seatNumbers,
            Amount = request.Amount,
            Currency = "UAH",
            PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Card" : request.PaymentMethod.Trim(),
            MaskedCardNumber = maskedCard,
            Status = PaymentStatus.Succeeded,
            CreatedAtUtc = now.UtcDateTime
        };

        db.Payments.Add(payment);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return (null, "Стан місць змінився під час оплати. Спробуйте ще раз.", StatusCodes.Status409Conflict);
        }

        try
        {
            await locks.ReleaseAsync(request.TripId, request.WagonNumber, seatNumbers, userId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to release Redis lock after payment {TransactionId}", transactionId);
        }

        await notifier.SeatsChangedAsync(request.TripId, request.WagonNumber, seatNumbers, SeatStatus.Sold);

        return (MapToDto(payment, "Оплата пройшла успішно. Квитки оформлено."), null, StatusCodes.Status200OK);
    }

    public async Task<(PaymentResponseDto? Response, string? Error, int StatusCode)> RefundPaymentAsync(
        Guid userId, RefundPaymentRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.TransactionId))
            return (null, "Вкажіть TransactionId.", StatusCodes.Status400BadRequest);

        var normalizedId = request.TransactionId.Trim().ToUpperInvariant();
        var payment = await db.Payments
            .SingleOrDefaultAsync(p => p.TransactionId == normalizedId && p.UserId == userId, ct);

        if (payment is null)
            return (null, "Транзакцію не знайдено.", StatusCodes.Status404NotFound);

        if (payment.Status == PaymentStatus.Refunded)
            return (null, "Кошти за цією транзакцією вже повернуто.", StatusCodes.Status409Conflict);

        if (payment.Status != PaymentStatus.Succeeded)
            return (null, "Повернення можливе лише для успішної оплати.", StatusCodes.Status400BadRequest);

        var seats = await db.Seats
            .Where(s => s.TripId == payment.TripId
                        && s.WagonNumber == payment.WagonNumber
                        && payment.SeatNumbers.Contains(s.SeatNumber))
            .ToListAsync(ct);

        try
        {
            foreach (var seat in seats)
                seat.Refund(userId);
        }
        catch (InvalidOperationException ex)
        {
            return (null, ex.Message, StatusCodes.Status409Conflict);
        }

        var now = clock.GetUtcNow();
        payment.Status = PaymentStatus.Refunded;
        payment.RefundTransactionId = $"REF-UZ-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        payment.RefundedAtUtc = now.UtcDateTime;

        await db.SaveChangesAsync(ct);
        await notifier.SeatsChangedAsync(payment.TripId, payment.WagonNumber, payment.SeatNumbers, SeatStatus.Available);

        return (MapToDto(payment, "Кошти успішно повернуто, місця знову доступні."), null, StatusCodes.Status200OK);
    }

    public async Task<PaymentResponseDto?> GetTransactionStatusAsync(
        Guid userId, string transactionId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(transactionId)) return null;

        var normalizedId = transactionId.Trim().ToUpperInvariant();
        var payment = await db.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.TransactionId == normalizedId && p.UserId == userId, ct);

        return payment is null ? null : MapToDto(payment, GetDefaultMessage(payment.Status));
    }

    public async Task<IReadOnlyList<PaymentResponseDto>> GetUserPaymentsAsync(Guid userId, CancellationToken ct)
    {
        var payments = await db.Payments
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(ct);

        return payments.Select(p => MapToDto(p, GetDefaultMessage(p.Status))).ToList();
    }

    private static PaymentResponseDto MapToDto(Payment payment, string message) =>
        new(
            Status: payment.Status.ToString(),
            TransactionId: payment.TransactionId,
            RefundTransactionId: payment.RefundTransactionId,
            TripId: payment.TripId,
            WagonNumber: payment.WagonNumber,
            Seats: payment.SeatNumbers,
            Amount: payment.Amount,
            Currency: payment.Currency,
            MaskedCardNumber: payment.MaskedCardNumber,
            Timestamp: payment.RefundedAtUtc ?? payment.CreatedAtUtc,
            Message: message);

    private static string GetDefaultMessage(PaymentStatus status) => status switch
    {
        PaymentStatus.Succeeded => "Оплата пройшла успішно.",
        PaymentStatus.Refunded => "Кошти за цією транзакцією повернуто.",
        PaymentStatus.Failed => "Оплата не пройшла.",
        _ => "Очікує підтвердження."
    };
}