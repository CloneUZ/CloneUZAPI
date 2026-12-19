using System.Collections.ObjectModel;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;

namespace CloneUZ.Api.Services;

public interface ITrainRunService
{
    public Task<ReadOnlyCollection<TicketsAnswer>> FindTickets(FindTicket request);
}

public sealed class TrainRunService(IRouteService _routeService,ITrainRunRepository _repository,ITicketDraftLockService _lockService):ITrainRunService
{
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
            double price = killometrs * train.Train.MoneyPerKiloMeter;
            if(request.PriceTo > 0 && price>request.PriceTo || price<request.PriceFrom) continue;
            var ticket = new TicketsAnswer()
            {
                CustomTicketId = Guid.NewGuid(),
                TrainsId = new List<Guid>(){train.TrainId },
                RoutesIds = new List<Guid>(){route.RoutesOrigin[0].Id},
                
                StartedTime = route.StartedAt,
                EndedTime = route.EndedAt,
                
                FullRouteTime = route.FullDuration,
                
                StartedDate = train.Date,
                EndedDate =  train.Date.AddDays((int)route.DaysInRun),
                
                RoutesOrigin = route.RoutesOrigin.ListToDTO(),
                StationsTransfer = null,
                RoutesClientOrder = route.RoutesClientOrder.ListToDTO(),
                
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