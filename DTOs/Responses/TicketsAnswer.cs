using CloneUZ.Domain.DTOs;

namespace DTOs.Responses;

public sealed record TicketsAnswer
{
    public required Guid CustomTicketId { get; init; }
    public IReadOnlyList<Guid> RoutesIds { get; init; }
    public IReadOnlyList<Guid> TrainsId { get; init; }
    
    public IReadOnlyList<RouteDTO> RoutesOrigin { get; init; }
    public IReadOnlyList<RouteStationDTO>? StationsTransfer { get; init; }
    public IReadOnlyList<RouteDTO> RoutesClientOrder { get; init; }
    
    public int Number { get; init; }
    public string Type  { get; init; } 
    
    public string StationFromName { get; init; }
    public string StationToName { get; init; }
    
    public DateOnly StartedDate { get; init; }
    public DateOnly EndedDate { get; init; }
    
    public TimeOnly StartedTime { get; init; }
    public TimeOnly EndedTime { get; init; }
    
    public TimeSpan FullRouteTime  { get; init; }
    public double Price { get; init; }
}