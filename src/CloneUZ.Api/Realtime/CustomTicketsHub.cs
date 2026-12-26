using Microsoft.AspNetCore.SignalR;

namespace CloneUZ.Api.Realtime;

public sealed class CustomTicketsHub:Hub
{
    public const string Path = "/hubs/ticket-draft-lock";
    
    public Task JoinTicket(Guid ticketId)=> 
        Groups.AddToGroupAsync(Context.ConnectionId, ticketId.ToString());
    public Task LeaveTicket(Guid ticketId)=>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, ticketId.ToString());
}

public interface ICustomTicketsNotifier
{
    public Task TicketDeleted(Guid ticketId);

    public Task TicketCreated(Guid ticketId);
}

public sealed class CustomTicketsNotifier:ICustomTicketsNotifier
{
    private readonly IHubContext<CustomTicketsHub> _hubContext;

    public CustomTicketsNotifier(IHubContext<CustomTicketsHub>  hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task TicketDeleted(Guid ticketId)
    {
        await _hubContext.Clients.Group(ticketId.ToString()).SendAsync("TicketDeleted", ticketId);
    }

    public async Task TicketCreated(Guid ticketId)
    {
        await _hubContext.Clients.Group(ticketId.ToString()).SendAsync("TicketCreated", ticketId);
    }
}