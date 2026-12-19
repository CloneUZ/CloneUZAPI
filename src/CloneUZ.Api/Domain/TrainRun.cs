namespace CloneUZ.Api.Domain;

public sealed class TrainRun
{
    public Guid Id { get; set; }
    public Guid TrainId { get; set; }
    public Guid RouteId { get; set; }
    public DateOnly Date { get; set; }
    public int DelayMinuts { get; set; }
    public string Status { get; set; } =  string.Empty;
    
    public Train Train { get; set; } = new Train();
    public Route Route { get; set; } =  new Route();
    public List<Ticket> Tickets { get; set; } = new List<Ticket>();
}