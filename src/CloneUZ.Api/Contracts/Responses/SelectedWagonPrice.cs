namespace CloneUZ.Api.Contracts.Responses;

public class SelectedWagonPrice
{
    public Guid DraftId { get; set; }
    public Guid TripId { get; set; }
    public int WagonNumber { get; set; }
}