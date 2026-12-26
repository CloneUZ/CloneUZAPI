using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface ITrainRepository
{
    public Task<Train?> GetTrainById(Guid trainId);
}
public sealed class TrainRepository(AppDbContext db):ITrainRepository
{
    public async Task<Train?> GetTrainById(Guid trainId)
    {
        return await db.Trains.FirstOrDefaultAsync(t => t.Id == trainId);
    }
}