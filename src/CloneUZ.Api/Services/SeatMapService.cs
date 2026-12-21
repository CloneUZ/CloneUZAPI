using CloneUZ.Api.Common;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;

namespace CloneUZ.Api.Services;

public sealed record SeatDto(
    int Number, int Compartment, BerthLevel Berth, SeatFeatures Features, int X, int Y,
    SeatStatus Status, bool IsMine, DateTimeOffset? ReservedUntil);

public sealed record SeatMapDto(Guid TripId, int WagonNumber, WagonType WagonType, int AvailableCount, List<SeatDto> Seats);

public sealed record RouteWagonDto(int WagonNumber, WagonType WagonType, int AvailableCount, List<SeatDto> Seats);

public sealed record RouteSeatMapDto(IReadOnlyList<Guid> TripIds, int AvailableCount, List<RouteWagonDto> Wagons);

public interface ISeatMapService
{
    Task<SeatMapDto?> GetSeatMapAsync(Guid tripId, int wagonNumber, Guid? currentUserId, CancellationToken ct);

    /// <summary>Места на маршруте из нескольких участков: свободно только то, что свободно на каждом участке.</summary>
    Task<Result<RouteSeatMapDto>> GetRouteSeatMapAsync(IReadOnlyCollection<Guid> tripIds, int? wagonNumber, Guid? currentUserId, CancellationToken ct);
}

/// <summary>
/// Схема вагона = геометрия (из памяти, WagonLayouts) + текущие статусы мест (из БД).
/// </summary>
public sealed class SeatMapService(ISeatRepository seats, TimeProvider clock) : ISeatMapService
{
    public const int MaxTripsPerRoute = 50;

    public async Task<SeatMapDto?> GetSeatMapAsync(Guid tripId, int wagonNumber, Guid? currentUserId, CancellationToken ct)
    {
        var wagonType = await seats.GetWagonTypeAsync(tripId, wagonNumber, ct);
        if (wagonType is null) return null;

        var wagonSeats = await seats.GetSeatsAsync(tripId, wagonNumber, ct);
        var result = BuildSeats(wagonType.Value, wagonSeats, tripCount: 1, currentUserId, clock.GetUtcNow());

        return new SeatMapDto(tripId, wagonNumber, wagonType.Value, CountAvailable(result), result);
    }

    public async Task<Result<RouteSeatMapDto>> GetRouteSeatMapAsync(
        IReadOnlyCollection<Guid> tripIds, int? wagonNumber, Guid? currentUserId, CancellationToken ct)
    {
        var route = tripIds.Distinct().ToArray();
        if (route.Length == 0)
            return Error.Validation("trips_required", "At least one trip id is required.");
        if (route.Length > MaxTripsPerRoute)
            return Error.Validation("too_many_trips", $"At most {MaxTripsPerRoute} trips per route.");

        var wagons = await seats.GetWagonsAsync(route, ct);

        // Неизвестный участок нельзя молча пропустить: иначе покажем место свободным, не проверив часть пути.
        var unknown = route.Except(wagons.Select(w => w.TripId)).ToArray();
        if (unknown.Length > 0)
            return Error.NotFound("trip_not_found", $"Trips not found: {string.Join(", ", unknown)}.");

        // Вагон подходит, только если он едет на всех участках: иначе пассажиру пришлось бы пересаживаться.
        var throughWagons = wagons
            .Where(w => wagonNumber is null || w.Number == wagonNumber)
            .GroupBy(w => (w.Number, w.Type))
            .Where(g => g.Count() == route.Length)
            .Select(g => g.Key)
            .OrderBy(w => w.Number)
            .ToList();
        if (wagonNumber is not null && throughWagons.Count == 0)
            return Error.NotFound("wagon_not_found", $"Wagon {wagonNumber} does not run on every trip of the route.");

        // Все участки читаются одним запросом: нет N+1, и данные взяты на один момент времени.
        var seatsByWagon = (await seats.GetSeatsAsync(route, throughWagons.Select(w => w.Number).ToArray(), ct))
            .ToLookup(s => s.WagonNumber);
        var now = clock.GetUtcNow();

        var result = throughWagons.Select(w =>
        {
            var wagonSeats = BuildSeats(w.Type, seatsByWagon[w.Number], route.Length, currentUserId, now);
            return new RouteWagonDto(w.Number, w.Type, CountAvailable(wagonSeats), wagonSeats);
        }).ToList();

        return new RouteSeatMapDto(route, result.Sum(w => w.AvailableCount), result);
    }

    private static int CountAvailable(List<SeatDto> seats) => seats.Count(s => s.Status == SeatStatus.Available);

    private static List<SeatDto> BuildSeats(WagonType type, IEnumerable<Seat> wagonSeats, int tripCount, Guid? userId, DateTimeOffset now)
    {
        var seatsByNumber = wagonSeats.ToLookup(s => s.SeatNumber);

        return WagonLayouts.For(type).Select(layout =>
        {
            var (status, isMine, reservedUntil) = GetState(seatsByNumber[layout.Number].ToList(), tripCount, userId, now);
            return new SeatDto(layout.Number, layout.Compartment, layout.Berth, layout.Features,
                layout.X, layout.Y, status, isMine, reservedUntil);
        }).ToList();
    }

    /// <summary>
    /// Сводит одно место на всех участках к одному статусу. <paramref name="segments"/> — по строке на участок.
    /// </summary>
    private static (SeatStatus Status, bool IsMine, DateTimeOffset? ReservedUntil) GetState(
        List<Seat> segments, int tripCount, Guid? userId, DateTimeOffset now)
    {
        // Нет строки хотя бы на одном участке — продать место нельзя.
        if (segments.Count < tripCount) return (SeatStatus.Sold, false, null);

        if (segments.All(s => s.IsAvailable(now))) return (SeatStatus.Available, false, null);
        if (segments.Any(s => s.Status == SeatStatus.Sold)) return (SeatStatus.Sold, false, null);

        // «Моё» — только если я держу место на всём маршруте; бронь истекает вместе с самой ранней.
        var isMine = userId is not null && segments.All(s => !s.IsAvailable(now) && s.ReservedBy == userId);

        return (SeatStatus.Reserved, isMine, isMine ? segments.Min(s => s.ReservedUntil) : null);
    }
}
