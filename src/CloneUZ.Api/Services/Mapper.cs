using System.Text.Json;
using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Data;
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
            station.Name,station.Code);
    }

    public static List<StationDto> ListToDTO(this List<Station> stations)
    {
        var newList =  new List<StationDto>();
        foreach (var station in stations)
        {
            newList.Add(station.ToDTO());
        }
        return newList;
    }
}

public static class TicketMapper
{
    public static string ToJson(this Ticket ticket)
    {
        return JsonSerializer.Serialize(ticket);
    }
    public static TicketDto ToDto(this Ticket ticket)
    {
        var stations = ticket.TrainRun.Route.Sations.OrderBy(s=>s.StationOrder).ToList();
        return new TicketDto()
        {
            Id = ticket.Id,
            From = ticket.From,
            To = ticket.To,
            
            TrainNumber = ticket.TrainRun.Train.Number,
            Seats = ticket.SeatNumbers,
            WagonNumbers = ticket.WagonNumbers,
            WagonTypes = ticket.WagonsTypes,
            
            FirstName = ticket.User.FirstName,
            LastName = ticket.User.LastName,
            
            FromOrigin = stations.First().Station.Name,
            ToOrigin = stations.Last().Station.Name,
            
            StartTime = stations.First().ArrivalTime,
            EndTime = stations.Last().DepartTime,
            
            StartDate = ticket.TrainRun.Date,
            EndDate = ticket.EndedDate,
            
            FullDuration = ticket.FullDuration,
            
            Price = ticket.Price,
            
            ExtraOffers = ticket.AdditionalOffers.Select(o=>o.Type).ToList(),
            QrTocken = ticket.QrToken ?? string.Empty
        };
    }
}

public static class TicketDtoMapper
{
    public static string ToJson(this TicketDto ticket)
    {
        return JsonSerializer.Serialize(ticket);
    }
}