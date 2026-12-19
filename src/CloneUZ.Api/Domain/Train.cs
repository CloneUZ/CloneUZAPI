using System.ComponentModel.DataAnnotations;

namespace CloneUZ.Api.Domain;

public sealed class Train
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    [MaxLength(255)] public string Type { get; set; } = string.Empty;
    public double AvgSpeed { get; set; }
    public double MoneyPerKiloMeter { get; set; }

    public List<TrainRun> TrainsRun { get; set; } = new List<TrainRun>();
    public List<Trip> Trips { get; set; } = new List<Trip>();
}