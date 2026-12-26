namespace CloneUZ.Api.Contracts.Common;

public sealed record RouteDto (
    string Name,
    List<RouteStationDto> Sations
);