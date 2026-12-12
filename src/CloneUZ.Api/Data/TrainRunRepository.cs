using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface ITrainRunRepository
{
    public Task<TrainRun?> GetTrainRunsBy(Guid routeId);
}

public sealed class TrainRunRepository(AppDbContext db):ITrainRunRepository
{
    public async Task<TrainRun?> GetTrainRunsBy(Guid routeId)
    {
        return await db.TrainRuns.Include(tr=>tr.Train).Where(tr=>tr.RouteId == routeId).FirstOrDefaultAsync();
    }
}