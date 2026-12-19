using System.Text.Json;
using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Services;

public interface ITicketService
{
   public Task<List<TicketDto>?> BuyTickets(Guid druftId, Guid userId, CancellationToken ct);
   public Task<byte[]> GetTicketPdf(Guid ticketId, Guid userId, CancellationToken ct);
   public Task<List<TicketDto>?> GetAllTicketsUserId(Guid userId, CancellationToken ct);
   public Task<TicketsAnswer?> GetTicketDruft(Guid druftId);
}
public sealed class TicketService(ITicketRepository ticketRepository,ITicketDraftLockService draftService,ITrainRunRepository trainRunRepository,IAdditionalOffersRepository offersRepository,ISeatRepository seatRepository,ITrainRepository trainRepository):ITicketService
{
   private async Task<decimal> CountPrice(double routePrice, WagonType? wagonType, List<AdditionalOffers> additionoffers)
   {
      decimal totalPrice = (decimal)routePrice;
      switch (wagonType)
      {
         case WagonType.Compartment:
            totalPrice = totalPrice + 50;
            break;
         case WagonType.Platzkart:
            totalPrice = (totalPrice + 50) * (decimal)1.1428;
            break;
         case WagonType.Lux:
            totalPrice = (totalPrice + 50) * (decimal)3.5714;
            break;
      }
      if (additionoffers.Count == 0) return totalPrice;
      foreach (var offer in additionoffers)
      {
         totalPrice += offer.Price;
      }
      return totalPrice;

   }
   
   private bool MatchesStation(RouteStation station,RouteStationDto stationDto)
   {
      if(station.StationOrder != stationDto.StationOrder) return false;
      if(station.ArrivalTime != stationDto.ArrivalTime) return false;
      if(station.DepartTime != stationDto.DepartTime) return false;
      if(station.Station.Name != stationDto.Station.Name) return false;
      return true;
   }
   private List<Guid> GetTripIdsInCustomRoute(ref RouteDto route, List<Trip> trips)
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

   private void DraftInfoAdd(TicketsAnswer druft, ref Ticket ticket)
   {
      ticket.From = druft.StationFromName;
      ticket.To = druft.StationToName;
      
      ticket.EndedDate = druft.EndedDate;
      ticket.FullDuration = druft.FullRouteTime;
      
   }
   private async Task SeatWagonInfoAdd(List<Guid> Trips,double druftPrice, Ticket ticket,CancellationToken ct)
   {
      List<int> seatNumbers = new List<int>();
      List<int> wagonNumbers = new List<int>();
      List<string> wagonsTypes = new List<string>();

      var tripSet = Trips.ToHashSet();
      var addition = await offersRepository.GetOffersByUserId(ticket.UserId,ct);
      var uniqueOffers = addition
         .Where(o => o.TripIds is { Count: > 0 } && o.TripIds.Any(tripId => tripSet.Contains(tripId)))
         .DistinctBy(o => o.OriginOfferId ?? o.Id)
         .ToList();
      
      
      foreach (var trip in Trips)
      {
         var seats = await seatRepository.GetReservedSeatsByUserIdTripId(ticket.UserId,trip,ct);
         foreach (var seat in seats)
         {
            seatNumbers.Add(seat.SeatNumber);
            wagonNumbers.Add(seat.WagonNumber);
            
            var wagonType = await seatRepository.GetWagonTypeAsync(seat.TripId,seat.WagonNumber,ct);
            
            if(wagonType == null) continue;
            wagonsTypes.Add(wagonType.Value.ToString());
            ticket.Price += await CountPrice(druftPrice,wagonType,uniqueOffers);
         }
         
         ticket.SeatNumbers = seatNumbers.Distinct().ToList();
         ticket.WagonNumbers = wagonNumbers.Distinct().ToList();
         ticket.WagonsTypes = wagonsTypes.Distinct().ToList();
      }
   }
   private async Task<List<Guid>?> GetCustomTrips(Guid trainId, RouteDto route)
   {
      var train = await trainRepository.GetTrainById(trainId);
      if(train == null) return null;
      return GetTripIdsInCustomRoute(ref route,train.Trips);
   }
   
   private async Task<List<Ticket>?> CreateTicket(Guid druftId , Guid userId, CancellationToken ct)
   {
      List<Ticket> tickets = new List<Ticket>();
      
      var draft = await draftService.GetTicketDraft(druftId);
      if (draft == null) return null;
      var iterations = draft.TrainsId.Count;
      if (draft.RoutesIds.Count != iterations || draft.RoutesClientOrder.Count != iterations) return null;
      int index = 0;
      foreach (var iteration in Enumerable.Range(0,iterations))
      {
         var ticket =  new Ticket();
         ticket.UserId = userId;
         ticket.Status = "Operate";
         DraftInfoAdd(draft, ref ticket);
         
         
         var trainRun = await trainRunRepository.GetTrainRunByRouteTrainIds(draft.RoutesIds[index], draft.TrainsId[index]);
         if (trainRun == null) return null;
         ticket.TrainRunId = trainRun.Id;

         var customTrips = await GetCustomTrips(trainRun.TrainId,draft.RoutesClientOrder[index]);
         if(customTrips == null) return null;
         
         await SeatWagonInfoAdd(customTrips, draft.Price, ticket, ct);
         tickets.Add(ticket);
         index++;
      }

      return tickets;
   }
   private async Task<List<Guid>> AddTickets(List<Ticket> tickets, CancellationToken ct)
   {
      return await ticketRepository.AddNewTicketsRangeAsync(tickets, ct);
   }
   private async Task<bool> AddToTicketQRtocken(TicketDto ticket,Guid TicketId)
   {
      if (!await ticketRepository.AddInTicketQrAsync(TicketId, ticket.ToJson())) return false;
      return true;
   }

   private async Task<List<TicketDto>?> MakeTickets(Guid druftId, Guid userId, CancellationToken ct)
   {
      var tickets = await CreateTicket(druftId, userId, ct);
      if(tickets == null) return null;
      var ticketDtos = new List<TicketDto>();
      var ids = await AddTickets(tickets, ct);
      int index = 0;
      if(tickets.Count != ids.Count) return null;
      foreach (var iteration in Enumerable.Range(0,tickets.Count))
      {
         var ticketDto = tickets[index].ToDto();
         if (!await AddToTicketQRtocken(ticketDto, ids[index]))
         {
            if (!await ticketRepository.RemoveTicketById(ids[index], ct))
            {
               index++;
               continue;
            }
            tickets.Remove(tickets[index]);
            ids.Remove(ids[index]);
            continue;
         }
         ticketDtos.Add(ticketDto);
         index++;
      }

      return ticketDtos;
   }
   private async Task<TicketDto> MakePurchase()
   {
      return new TicketDto();
   }

   public async Task<List<TicketDto>?> BuyTickets(Guid druftId, Guid userId,CancellationToken ct)
   {
      await MakePurchase();
      return await MakeTickets(druftId, userId, ct);
   }
   
   public async Task<byte[]> GetTicketPdf(Guid ticketId, Guid userId,CancellationToken ct)
   {
      var ticket = await ticketRepository.GetTicketByUserIdAndId(userId, ticketId,ct);
      
      return new byte[66];
   }

   public async Task<List<TicketDto>?> GetAllTicketsUserId(Guid userId, CancellationToken ct)
   {
      var tickets = await ticketRepository.GetTicketsByUserId(userId, ct);
      if (tickets.Count == 0) return null;
      var ticketDtos = new List<TicketDto>();
      foreach (var ticket in tickets)
      {
         ticketDtos.Add(ticket.ToDto());
      }

      return ticketDtos;
   }

   public async Task<TicketsAnswer?> GetTicketDruft(Guid druftId)
   {
      return await draftService.GetTicketDraft(druftId);
   }
}