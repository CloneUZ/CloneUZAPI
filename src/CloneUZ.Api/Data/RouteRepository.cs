using Microsoft.EntityFrameworkCore;
using Route = CloneUZ.Api.Domain.Route;

namespace CloneUZ.Api.Data;

public interface IRouteRepository
{
    public Task<List<Route>> GetRotesFromTo(int From, int To);

    public Task<List<Route>> GetRoutes(int city);
}

public sealed class RouteRepository (AppDbContext db):IRouteRepository
{
    
    public async Task<List<Route>> GetRotesFromTo(int From , int To)
    {
        return await db.Routes.Include(r => r.Sations)          
            .ThenInclude(rs => rs.Station).Where(r =>
                r.Sations.Any(rs => rs.Station.Code == From) &&
                r.Sations.Any(rs => rs.Station.Code == To))
            .ToListAsync();
    }
    public async Task<List<Route>> GetRoutes(int city)
    {
        return await db.Routes.Include(r => r.Sations)
            .ThenInclude(rs => rs.Station).Where(r =>
                r.Sations.Any(rs => rs.Station.Code == city)).ToListAsync();
    }
}