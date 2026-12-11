using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Domain;
using Route = CloneUZ.Api.Domain.Route;

namespace CloneUZ.Api.Services;

public static class RouteMapper
{
    public static RouteDto ToDTO(this Route route)
    {
        RouteDto routesDTO = new RouteDto(route.Name, new List<RouteStationDto>());
        foreach (var routestation in route.Sations)
        {
            routesDTO.Sations.Add(routestation.ToDTO());
        }
        return routesDTO;
    }

    public static List<RouteDto> ListToDTO(this List<Route> routes)
    {
        List<RouteDto> listDTO = new  List<RouteDto>();
        foreach (var route in routes)
        {
            listDTO.Add(route.ToDTO());
        }
        return listDTO;
    }
}
public static class RouteStationMapper
{
    public static RouteStationDto ToDTO(this RouteStation routeStation)
    {
        return new RouteStationDto(routeStation.StationOrder,
            routeStation.ArrivalTime,
            routeStation.DepartTime,
            routeStation.Station.ToDTO()
        );
    }
}
public static class StationMapper
{
    public static StationDto ToDTO(this Station station)
    {
        return new StationDto(station.City,
            station.Name);
    }
}