using CloneUZ.Api.Contracts.Common;

namespace CloneUZ.Api.Contracts.Responses;

public sealed record TicketsAnswer
{
    public required Guid CustomTicketId { get; init; }
    public IReadOnlyList<Guid> RoutesIds { get; init; } = new List<Guid>();
    public IReadOnlyList<Guid> TrainsId { get; init; } =  new List<Guid>();
    
    public IReadOnlyList<RouteDto> RoutesOrigin { get; init; } =  new List<RouteDto>();
    public IReadOnlyList<RouteStationDto>? StationsTransfer { get; init; }
    public IReadOnlyList<RouteDto> RoutesClientOrder { get; init; } =  new List<RouteDto>();
    
    public int Number { get; init; }
    public string Type { get; init; } = string.Empty;
    
    public string StationFromName { get; init; } = string.Empty;
    public string StationToName { get; init; } =  string.Empty;
    
    public DateOnly StartedDate { get; init; }
    public DateOnly EndedDate { get; init; }
    
    public TimeOnly StartedTime { get; init; }
    public TimeOnly EndedTime { get; init; }
    
    public TimeSpan FullRouteTime  { get; init; }
    public double Price { get; init; }
}