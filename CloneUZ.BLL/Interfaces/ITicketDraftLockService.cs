using DTOs.Responses;

namespace CloneUZ.BLL.Interfaces;

public interface ITicketDraftLockService
{
    public Task<bool> CreateTicket(TicketsAnswer ticket);
    public Task<bool> DeleteTicket(TicketsAnswer ticket);
    public Task<TicketsAnswer?> GetTicketDraft(Guid ticketId);
    public Task<bool> CreateTicketNoNotifier(TicketsAnswer ticket);
}