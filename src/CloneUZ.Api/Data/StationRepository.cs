using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

public interface IStationRepository
{
    public  Task<List<Station>> GetStationsByNamePart(string namePart);
    public  Task<List<Station>> GetStationsByCityPart(string cityPart);
    public  Task<List<Station>> GetStationsByCode(int code);
    public Task<List<Station>> GetAllStations();
    public  Task<List<Station>> GetStationsByNameAndCity(string namePart, string cityPart);
}
public sealed class StationRepository(AppDbContext db):IStationRepository
{
    public async Task<List<Station>> GetStationsByNamePart(string namePart)
    {
        return await db.Stations.AsNoTracking().Where(s=>s.Name.ToLower().Contains(namePart)).ToListAsync();
    }
    public async Task<List<Station>> GetStationsByCityPart(string cityPart)
    {
        return await db.Stations.AsNoTracking().Where(s=>s.City.ToLower().Contains(cityPart)).ToListAsync();
    }
    public async Task<List<Station>> GetStationsByCode(int code)
    {
        return await db.Stations.AsNoTracking().Where(s=>s.Code==code).ToListAsync();
    }
    
    public async Task<List<Station>> GetAllStations()
    {
        return await db.Stations.AsNoTracking().ToListAsync();
    }

    public async Task<List<Station>> GetStationsByNameAndCity(string namePart, string cityPart)
    {
        return await db.Stations.AsNoTracking()
            .Where(s => s.Name.ToLower().Contains(namePart) && s.City.ToLower().Contains(cityPart)).ToListAsync();
    }
}