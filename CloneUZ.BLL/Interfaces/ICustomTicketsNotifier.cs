namespace CloneUZ.BLL.Interfaces;

public interface ICustomTicketsNotifier
{
    public Task TicketDeleted(Guid ticketId);

    public Task TicketCreated(Guid ticketId);
}