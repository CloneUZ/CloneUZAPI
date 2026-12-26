using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface ITrainRunRepository
{
    public Task<TrainRun?> GetTrainRunsBy(Guid routeId);
    public Task<TrainRun?> GetTrainRunByRouteTrainIds(Guid routeId,Guid trainId);
}

public sealed class TrainRunRepository(AppDbContext db):ITrainRunRepository
{
    public async Task<TrainRun?> GetTrainRunsBy(Guid routeId)
    {
        return await db.TrainRuns
            .AsSplitQuery()
            .Include(tr => tr.Train)
            .ThenInclude(t => t.Trips)
            .ThenInclude(trip => trip.From)
            .ThenInclude(rs => rs.Station)
            .Include(tr => tr.Train)
            .ThenInclude(t => t.Trips)
            .ThenInclude(trip => trip.To)
            .ThenInclude(rs => rs.Station)
            .Where(tr => tr.RouteId == routeId)
            .FirstOrDefaultAsync();
    }
    public async Task<TrainRun?> GetTrainRunByRouteTrainIds(Guid routeId,Guid trainId)
    {
        return await db.TrainRuns.Include(tr=>tr.Train).Where(tr=>tr.RouteId == routeId && tr.TrainId == trainId).FirstOrDefaultAsync();
    }
}