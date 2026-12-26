namespace CloneUZ.Api.Domain;

public class Trip
{
    public Guid Id { get; set; }
    public Guid TrainId { get; set; }
    public Guid FromId { get; set; }
    public Guid ToId { get; set; }
    public List<TripWagon> Wagons { get; set; } = [];
    
    public Train Train { get; set; } = null!;
    public RouteStation From { get; set; } = null!;
    public RouteStation To { get; set; } = null!;
}