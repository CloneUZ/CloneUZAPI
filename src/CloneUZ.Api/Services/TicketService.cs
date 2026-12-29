using System.Net;
using System.Text.Json;
using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
//using Microsoft.Playwright;

namespace CloneUZ.Api.Services;

public interface ITicketService
{
   public Task<List<TicketDto>?> MakeTickets(Guid druftId, Guid userId, CancellationToken ct);
   public Task<byte[]> GetTicketPdf(Guid ticketId, Guid userId, CancellationToken ct);
   public Task<List<TicketDto>?> GetAllTicketsUserId(Guid userId, CancellationToken ct);
   public Task<TicketsAnswer?> GetTicketDruft(Guid druftId);
   public Task<TicketDto?> GetTicket(Guid ticketId, Guid userId, CancellationToken ct);
}
public sealed class TicketService(ITicketRepository ticketRepository,ITicketDraftLockService draftService,ITrainRunRepository trainRunRepository,IAdditionalOffersRepository offersRepository,ISeatRepository seatRepository,IPriceService priceService):ITicketService
{
   private void DraftInfoAdd(TicketsAnswer druft, ref Ticket ticket)
   {
      ticket.From = druft.StationFromName;
      ticket.To = druft.StationToName;
      
      ticket.EndedDate = druft.EndedDate;
      ticket.FullDuration = druft.FullRouteTime;
      
   }
   private async Task SeatWagonInfoAdd(List<Guid> Trips, Ticket ticket,CancellationToken ct)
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
         var seats = await seatRepository.GetSoldedSeatsByUserIdTripId(ticket.UserId,trip,ct);
         foreach (var seat in seats)
         {
            seatNumbers.Add(seat.SeatNumber);
            wagonNumbers.Add(seat.WagonNumber);
            
            var wagonType = await seatRepository.GetWagonTypeAsync(seat.TripId,seat.WagonNumber,ct);
            
            if(wagonType == null) continue;
            wagonsTypes.Add(wagonType.Value.ToString());
         }
         
         ticket.SeatNumbers = seatNumbers.Distinct().ToList();
         ticket.WagonNumbers = wagonNumbers.Distinct().ToList();
         ticket.WagonsTypes = wagonsTypes.Distinct().ToList();

         ticket.AdditionalOffers = uniqueOffers;
      }

      await offersRepository.BuyOffersList(addition,ticket.UserId, ct);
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

         var price = await priceService.GetPriceFromRedis(druftId);
         if (price == null) return null;
         ticket.Price = price.Value;
         DraftInfoAdd(draft, ref ticket);
         
         
         var trainRun = await trainRunRepository.GetTrainRunByRouteTrainIds(draft.RoutesIds[index], draft.TrainsId[index]);
         if (trainRun == null) return null;
         ticket.TrainRunId = trainRun.Id;

         var customTrips = draft.TripsId;
         if(customTrips.Count == 0) return null;
         
         await SeatWagonInfoAdd((List<Guid>)customTrips, ticket, ct);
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

   public async Task<List<TicketDto>?> MakeTickets(Guid druftId, Guid userId, CancellationToken ct)
   {
      var tickets = await CreateTicket(druftId, userId, ct);
      if(tickets == null) return null;
      var ticketDtos = new List<TicketDto>();
      var ids = await AddTickets(tickets, ct);
      int index = 0;
      if(tickets.Count != ids.Count) return null;
      foreach (var iteration in Enumerable.Range(0,tickets.Count))
      {
         var ticket = await ticketRepository.GetTicketById(ids[index], ct);
         if(ticket == null) continue;
         var ticketDto = ticket.ToDto();
         ticket.QrToken = ticketDto.ToJson();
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
         ticketDtos.Add(ticket.ToDto());
         index++;
      }

      return ticketDtos;
   }
   
   public async Task<byte[]> GetTicketPdf(Guid ticketId, Guid userId, CancellationToken ct)
{
    /*var ticket = await ticketRepository.GetTicketByUserIdAndId(userId, ticketId, ct);
    if (ticket == null) return [];

    var dto = ticket.ToDto();
    var templatePath = Path.Combine(env.ContentRootPath, "Templates", "TicketPdf.html");
    if (!File.Exists(templatePath))
        throw new FileNotFoundException("Ticket PDF template not found.", templatePath);

    var html = await File.ReadAllTextAsync(templatePath, ct);

    var passenger = $"{dto.FirstName} {dto.LastName}".Trim();
    var wagons = dto.WagonNumbers.Count > 0
        ? string.Join(", ", dto.WagonNumbers.Distinct().Select(w => w.ToString("00")))
        : "—";
    var seats = dto.Seats.Count > 0
        ? string.Join(", ", dto.Seats)
        : "—";

    html = html
        .Replace("{{TicketCode}}", WebUtility.HtmlEncode(dto.Id))
        .Replace("{{From}}", WebUtility.HtmlEncode(dto.From))
        .Replace("{{To}}", WebUtility.HtmlEncode(dto.To))
        .Replace("{{FromOrigin}}", WebUtility.HtmlEncode(dto.FromOrigin))
        .Replace("{{ToOrigin}}", WebUtility.HtmlEncode(dto.ToOrigin))
        .Replace("{{StartTime}}", WebUtility.HtmlEncode(dto.StartTime))
        .Replace("{{EndTime}}", WebUtility.HtmlEncode(dto.EndTime))
        .Replace("{{StartDate}}", WebUtility.HtmlEncode(dto.StartDate))
        .Replace("{{EndDate}}", WebUtility.HtmlEncode(dto.EndDate))
        .Replace("{{FullDuration}}", WebUtility.HtmlEncode(dto.FullDuration))
        .Replace("{{Passenger}}", WebUtility.HtmlEncode(passenger))
        .Replace("{{Price}}", ticket.Price.ToString("0.##"))
        .Replace("{{TrainNumber}}", dto.TrainNumber.ToString())
        .Replace("{{Wagons}}", WebUtility.HtmlEncode(wagons))
        .Replace("{{Seats}}", WebUtility.HtmlEncode(seats))
        .Replace("{{QrSvg}}", string.Empty);

    var page = await browser.NewPageAsync();
    try
    {
        await page.SetContentAsync(html, new PageSetContentOptions { WaitUntil = WaitUntilState.Load });
        return await page.PdfAsync(new PagePdfOptions
        {
            Format = "A4",
            PrintBackground = true
        });
    }
    finally
    {
        await page.CloseAsync();
    }*/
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

   public async Task<TicketDto?> GetTicket(Guid ticketId, Guid userId, CancellationToken ct)
   {
      var ticket = await ticketRepository.GetTicketByUserIdAndId(userId,ticketId, ct);
      if (ticket == null) return null;
      return ticket.ToDto();
   }
}