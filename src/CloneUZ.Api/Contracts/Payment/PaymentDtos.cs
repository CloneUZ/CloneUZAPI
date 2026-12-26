namespace CloneUZ.Api.Contracts.Payment;

public sealed record ProcessPaymentRequest(
    Guid TripId,
    int WagonNumber,
    IReadOnlyList<int> Seats,
    decimal Amount,
    string CardNumber,
    string PaymentMethod = "Card");

public sealed record RefundPaymentRequest(
    string TransactionId,
    string? Reason = null);

public sealed record PaymentResponseDto(
    string Status,
    string? TransactionId,
    string? RefundTransactionId,
    Guid TripId,
    int WagonNumber,
    IReadOnlyList<int> Seats,
    decimal Amount,
    string Currency,
    string MaskedCardNumber,
    DateTime Timestamp,
    string Message);