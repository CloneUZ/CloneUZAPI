namespace CloneUZ.Api.Contracts.Common;

public sealed record RouteStationDto(
    int StationOrder,
    TimeOnly ArrivalTime,
    TimeOnly DepartTime,
    StationDto Station
);
