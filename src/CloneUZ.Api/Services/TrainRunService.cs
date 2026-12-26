using System.Collections.ObjectModel;
using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Services;

public interface ITrainRunService
{
    public Task<ReadOnlyCollection<TicketsAnswer>> FindTickets(FindTicket request);
}

public sealed class TrainRunService(IRouteService _routeService,ITrainRunRepository _repository,ITicketDraftLockService _lockService,IPriceService _priceService):ITrainRunService
{
    private bool MatchesStation(RouteStation station,RouteStationDto stationDto)
    {
        if(station.StationOrder != stationDto.StationOrder) return false;
        if(station.ArrivalTime != stationDto.ArrivalTime) return false;
        if(station.DepartTime != stationDto.DepartTime) return false;
        
        if(station.Station.Code != stationDto.Station.Code) return false;
        return true;
    }
    private List<Guid> GetTripIdsInCustomRoute(RouteDto route, List<Trip> trips)
    {
        var tripsInRow = new List<Guid>();
        var stations = route.Sations.OrderBy(s => s.StationOrder);
        RouteStationDto? tempStation = null;
        foreach (var station in stations)
        {
            if (tempStation == null)
            {
                tempStation = station;
                continue;
            }

            foreach (var trip in trips)
            {
                if (!MatchesStation(trip.From, tempStation) || !MatchesStation(trip.To, station))
                    continue;
            
                tripsInRow.Add(trip.Id);
            }
            tempStation =  station;
        }
        return tripsInRow;
    }

    private List<Guid> GetTripsInRoutes(ref List<RouteDto> routes, List<Trip> trips)
    {
        List<Guid> tripsIs = new List<Guid>();
        foreach (var routeDto in routes)
        {
            var tripsIds = GetTripIdsInCustomRoute(routeDto, trips);
            tripsIs.AddRange(tripsIds);
        }
        return tripsIs;
    }

    public async Task<ReadOnlyCollection<TicketsAnswer>> FindTickets(FindTicket request)
    {
        var routes = await _routeService.GetFromTo(request.From, request.To,request.FullRouteTimeLimit,request.TimeStartLimits);
        List<TicketsAnswer> result = new List<TicketsAnswer>();
        foreach (var route in routes)
        {
            var train = await _repository.GetTrainRunsBy(route.RoutesOrigin[0].Id);
            if (train == null) continue;
            if( train.Date != request.Date ) continue;
            if (request.TrainsType != null && request.TrainsType.Count > 0 && request.TrainsType.Contains(train.Train.Type) != true)continue;
            double killometrs = train.Train.AvgSpeed * route.FullDuration.TotalHours;
            decimal price = await _priceService.RoutePrice(train.Train.AvgSpeed,route.FullDuration.TotalHours,(decimal)train.Train.MoneyPerKiloMeter);
            if(request.PriceTo > 0 && price>request.PriceTo || price<request.PriceFrom) continue;
            var customRoutesDTO = route.RoutesClientOrder.ListToDTO();
            Guid ticketId = Guid.NewGuid();
            await _priceService.AddPriceRedis(ticketId, price);
            var ticket = new TicketsAnswer()
            {
                CustomTicketId = ticketId,
                TrainsId = new List<Guid>(){train.TrainId },
                RoutesIds = new List<Guid>(){route.RoutesOrigin[0].Id},
                
                StartedTime = route.StartedAt,
                EndedTime = route.EndedAt,
                
                FullRouteTime = route.FullDuration,
                
                StartedDate = train.Date,
                EndedDate =  train.Date.AddDays((int)route.DaysInRun),
                
                RoutesOrigin = route.RoutesOrigin.ListToDTO(),
                StationsTransfer = null,
                RoutesClientOrder = customRoutesDTO,
                
                TripsId = GetTripsInRoutes(ref customRoutesDTO,train.Train.Trips),
                
                StationFromName = route.RoutesClientOrder[0].Sations.First().Station.Name,
                StationToName = route.RoutesClientOrder[0].Sations.Last().Station.Name,
                
                Number = train.Train.Number,
                Type = train.Train.Type,
                Price = price
            };
            result.Add(ticket);
            await _lockService.CreateTicketNoNotifier(ticket);
        }
        return result.AsReadOnly();
    }
}