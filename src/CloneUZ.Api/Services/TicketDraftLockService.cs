using System.Text.Json;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Realtime;
using StackExchange.Redis;

namespace CloneUZ.Api.Services;

public interface ITicketDraftLockService
{
    public Task<bool> CreateTicket(TicketsAnswer ticket);
    public Task<bool> DeleteTicket(TicketsAnswer ticket);
    public Task<TicketsAnswer?> GetTicketDraft(Guid ticketId);
    public Task<bool> CreateTicketNoNotifier(TicketsAnswer ticket);
}

public sealed class TicketDraftLockService(ICustomTicketsNotifier _notifier,IDatabase _database):ITicketDraftLockService
{
    //45 min
    private static readonly TimeSpan DraftTTL = TimeSpan.FromMinutes(45);

    private bool ValidateTicket(TicketsAnswer? ticket)
    {
        if (ticket is null  || ticket.CustomTicketId == Guid.Empty) return false;
        return true;
    }
    private async Task AddTicketRedis(TicketsAnswer ticket)
    {
        string key = $"custom-ticket:{ticket.CustomTicketId}";
        string json = JsonSerializer.Serialize(ticket);
        await _database.StringSetAsync(key, json,DraftTTL);
    }

    private async Task DeleteTicketRedis(Guid ticketId)
    {
        string key = $"custom-ticket:{ticketId}";
        await _database.KeyDeleteAsync(key);
    }

    public async Task<bool> CreateTicket(TicketsAnswer ticket)
    {
        if (!ValidateTicket(ticket)) return false;
        await AddTicketRedis(ticket); 
        await _notifier.TicketCreated(ticket.CustomTicketId);
        return true;
    }

    public async Task<bool> CreateTicketNoNotifier(TicketsAnswer ticket)
    {
        if (!ValidateTicket(ticket)) return false;
        await AddTicketRedis(ticket); 
        return true;
    }

    public async Task<bool> DeleteTicket(TicketsAnswer ticket)
    {
        if (!ValidateTicket(ticket)) return false;
        await DeleteTicketRedis(ticket.CustomTicketId);
        await _notifier.TicketDeleted(ticket.CustomTicketId);
        return true;
    }
    
    public async Task<bool> DeleteTicketNoNotifier(TicketsAnswer ticket)
    {
        if (!ValidateTicket(ticket)) return false;
        await DeleteTicketRedis(ticket.CustomTicketId);
        return true;
    }

    public async Task<TicketsAnswer?> GetTicketDraft(Guid ticketId)
    {
        if(ticketId == Guid.Empty) return null;
        string key = $"custom-ticket:{ticketId}";
        var value =  await _database.StringGetSetExpiryAsync(key,DraftTTL);
        if  (value.IsNullOrEmpty) return null;
        return JsonSerializer.Deserialize<TicketsAnswer>(value.ToString());
    }
}