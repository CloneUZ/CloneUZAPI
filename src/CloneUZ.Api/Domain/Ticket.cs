namespace CloneUZ.Api.Domain;

public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TrainRunId { get; set; }
    public Guid UserId { get; set; }
    
    public List<int> WagonNumbers { get; set; } = [];
    public List<string> WagonsTypes { get; set; } = [];
    public List<int> SeatNumbers { get; set; } = [];
    
    public string From { get; set; } = string.Empty;
    public string To { get; set; } =  string.Empty;
    
    public TimeSpan FullDuration { get; set; }
    public DateOnly EndedDate { get; set; }
    
    public decimal Price { get; set; }

    public string Status { get; set; } = string.Empty;
    public string? QrToken { get; set; }

    public List<AdditionalOffers> AdditionalOffers { get; set; } = [];
    public TrainRun TrainRun { get; set; } =  null!;
    public User User { get; set; } =  null!;
}