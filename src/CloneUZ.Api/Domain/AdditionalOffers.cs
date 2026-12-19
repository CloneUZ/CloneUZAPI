namespace CloneUZ.Api.Domain;

public class AdditionalOffers
{
    public Guid Id { get; set; }
    public Guid? OriginOfferId { get; set; }
    public string Type { get; set; } = string.Empty;
    public  decimal Price { get; set; }
    public Guid? ChoosedBy { get; set; }
    public List<Guid> TripIds { get; set; } = new List<Guid>();
}