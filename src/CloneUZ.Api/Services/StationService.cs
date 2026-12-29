using CloneUZ.Api.Contracts.Common;
using CloneUZ.Api.Data;

namespace CloneUZ.Api.Services;

public interface IStationService
{
    public Task<List<StationDto>> GetStations(string? name, string? city, int? code);
}
public sealed class StationService(IStationRepository repository):IStationService
{
    private async Task<List<StationDto>> GetStationsByNameAndCity(string namePart, string cityPart)
    {
        var stations =  await repository.GetStationsByNameAndCity(namePart, cityPart);
        return stations.ListToDTO();
    }

    private async Task<List<StationDto>> GetStationsByCode(int code)
    {
        var stations = await repository.GetStationsByCode(code);
        return stations.ListToDTO();
    }

    private async Task<List<StationDto>> GetStationsByName(string name)
    {
        var stations = await repository.GetStationsByNamePart(name);
        return stations.ListToDTO();
    }
    private async Task<List<StationDto>> GetStationsByCity(string city)
    {
        var stations = await repository.GetStationsByCityPart(city);
        return stations.ListToDTO();
    }

    private async Task<List<StationDto>> GetAllStations()
    {
        var stations = await repository.GetAllStations();
        return stations.ListToDTO();
    }

    public async Task<List<StationDto>> GetStations(string? name, string? city, int? code)
    {
        if (code is not null)
            return await GetStationsByCode(code.Value);

        var normalizedName = string.IsNullOrWhiteSpace(name) ? null : name.ToLower().Trim();
        var normalizedCity = string.IsNullOrWhiteSpace(city) ? null : city.ToLower().Trim();

        if (normalizedName is not null && normalizedCity is not null)
            return await GetStationsByNameAndCity(normalizedName, normalizedCity);

        if (normalizedName is not null)
            return await GetStationsByName(normalizedName);

        if (normalizedCity is not null)
            return await GetStationsByCity(normalizedCity);

        return await GetAllStations();
    }
}