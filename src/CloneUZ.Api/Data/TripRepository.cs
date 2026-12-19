using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface ITripRepository
{
    public Task<List<Trip>> GetTripsByTrain(Guid trainId);
}
public class TripRepository(AppDbContext db):ITripRepository
{
    public async Task<List<Trip>> GetTripsByTrain(Guid trainId)
    {
        return await db.Trips.Where(t => t.TrainId == trainId).ToListAsync();
    }
}