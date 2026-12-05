using System.Collections.ObjectModel;
using DTOs.Requests;
using DTOs.Responses;

namespace CloneUZ.BLL.Interfaces;

public interface ITrainRunService
{
    public Task<ReadOnlyCollection<TicketsAnswer>> FindTickets(FindTicket request);
}