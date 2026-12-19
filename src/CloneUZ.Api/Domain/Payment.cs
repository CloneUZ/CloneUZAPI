namespace CloneUZ.Api.Domain;

public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
    Refunded = 3
}

public sealed class Payment
{
    public Guid Id { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string? RefundTransactionId { get; set; }

    public Guid UserId { get; set; }
    public Guid TripId { get; set; }
    public int WagonNumber { get; set; }
    public int[] SeatNumbers { get; set; } = [];

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "UAH";
    public string PaymentMethod { get; set; } = "Card";
    public string MaskedCardNumber { get; set; } = string.Empty;

    public PaymentStatus Status { get; set; } = PaymentStatus.Succeeded;
    public string? FailureReason { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }
}