using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface ITicketRepository
{
    public Task<Guid> AddNewTicketAsync(Ticket ticket);
    public Task<Ticket?> GetTicketById(Guid ticketId,CancellationToken ct);
    public Task<bool> AddInTicketQrAsync(Guid ticketId,string qrTocken);
    public Task<List<Guid>> AddNewTicketsRangeAsync(IReadOnlyList<Ticket> tickets, CancellationToken ct);
    public Task<bool> RemoveTicketById(Guid ticketId,CancellationToken ct);
    public Task<List<Ticket>> GetTicketsByUserId(Guid userId, CancellationToken ct);
    public Task<Ticket?> GetTicketByUserIdAndId(Guid userId, Guid ticketId, CancellationToken ct);
}
public sealed class TicketRepository(AppDbContext db):ITicketRepository
{
    public async Task<Guid> AddNewTicketAsync(Ticket ticket)
    {
        var dbTicket = await  db.Tickets.AddAsync(ticket);
        await db.SaveChangesAsync();
        return dbTicket.Entity.Id;
    }
    public async Task<List<Guid>> AddNewTicketsRangeAsync(IReadOnlyList<Ticket> tickets,CancellationToken ct)
    {
        await  db.Tickets.AddRangeAsync(tickets,ct);
        await db.SaveChangesAsync(ct);
        return tickets.Select(t => t.Id).ToList();
    }

    public async Task<bool> AddInTicketQrAsync(Guid ticketId, string qrToken)
    {
        var updatedRows = await db.Tickets.Where(t=>t.Id==ticketId)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.QrToken, qrToken));
        return updatedRows>0;
    }
    public async Task<Ticket?> GetTicketById(Guid ticketId, CancellationToken ct)
    {
        return await db.Tickets
            .AsNoTracking()
            .AsSplitQuery()
            .Include(t => t.User)
            .Include(t => t.AdditionalOffers)
            .Include(t => t.TrainRun)
            .ThenInclude(tr => tr.Train)
            .Include(t => t.TrainRun)
            .ThenInclude(tr => tr.Route)
            .ThenInclude(r => r.Sations)
            .ThenInclude(rs => rs.Station).FirstOrDefaultAsync(t => t.Id == ticketId,ct);
    }

    public async Task<List<Ticket>> GetTicketsByUserId(Guid userId, CancellationToken ct)
    {
        return await db.Tickets.Where(t => t.UserId == userId && t.Status == "bought").ToListAsync();
    }
    public async Task<Ticket?> GetTicketByUserIdAndId(Guid userId,Guid ticketId, CancellationToken ct)
    {
        return await db.Tickets.FirstOrDefaultAsync(t=>t.UserId == userId && t.Id == ticketId && t.Status == "bought",ct);
    }
    public async Task<bool> RemoveTicketById(Guid ticketId, CancellationToken ct)
    {
        var ticket =  await GetTicketById(ticketId,ct);
        if(ticket==null) return false;
        db.Tickets.Remove(ticket);
        var results =  await db.SaveChangesAsync(ct);
        return results>0;
    }
}