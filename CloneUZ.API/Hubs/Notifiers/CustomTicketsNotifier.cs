using CloneUZ.BLL.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace CloneUZ.API.Hubs.Notifiers;

public class CustomTicketsNotifier:ICustomTicketsNotifier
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