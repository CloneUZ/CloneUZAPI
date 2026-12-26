using System.ComponentModel.DataAnnotations;

namespace CloneUZ.Api.Domain;

public sealed class Route
{
    public Guid Id {  get; set; }
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    public List<RouteStation> Sations { get; set; } = [];

    public List<TrainRun> TrainRun { get; set; } = [];
}