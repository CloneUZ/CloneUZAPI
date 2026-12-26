using CloneUZ.Api.Contracts.Common;
using Route = CloneUZ.Api.Domain.Route;

namespace CloneUZ.Api.Contracts.Internal;

public sealed record OperationRouteDTO
{
    public List<Route> RoutesOrigin { get; set; } = new List<Route>();
    public List<RouteStationDto>? StationsTransfer { get; set; }

    public List<Route> RoutesClientOrder { get; set; } = new List<Route>();
    
    public string? RouteTag { get; set; }

    public TimeSpan FullDuration { get; set; }
    public int DaysInRun { get; set; }
    
    public TimeOnly StartedAt { get; set; }
    public TimeOnly EndedAt { get; set; }
}