namespace CloneUZ.Api.Domain;

public sealed class TrainRun
{
    public Guid Id { get; set; }
    public Guid TrainId { get; set; }
    public Guid RouteId { get; set; }
    public DateOnly Date { get; set; }
    public int DelayMinuts { get; set; }
    public string Status { get; set; } =  string.Empty;
    
    public Train Train { get; set; } = null!;
    public Route Route { get; set; } = null!;
    public List<Ticket> Tickets { get; set; } =[];
}