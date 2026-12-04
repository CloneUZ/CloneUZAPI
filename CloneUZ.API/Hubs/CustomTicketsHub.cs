using Microsoft.AspNetCore.SignalR;

namespace CloneUZ.API.Hubs;

public class CustomTicketsHub:Hub
{
    public const string Path = "/hubs/ticket-draft-lock";
    
    public Task JoinTicket(Guid ticketId)=> 
        Groups.AddToGroupAsync(Context.ConnectionId, ticketId.ToString());
    public Task LeaveTicket(Guid ticketId)=>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, ticketId.ToString());
}