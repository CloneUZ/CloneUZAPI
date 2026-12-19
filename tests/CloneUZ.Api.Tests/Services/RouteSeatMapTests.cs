using CloneUZ.Api.Common;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CloneUZ.Api.Tests.Services;

public sealed class RouteSeatMapTests : IDisposable
{
    private const int Wagon = 2;
    private static readonly Guid Trip1 = Guid.NewGuid();
    private static readonly Guid Trip2 = Guid.NewGuid();
    private static readonly Guid Trip3 = Guid.NewGuid();
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
    private readonly AppDbContext _db = new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly SeatMapService _sut;

    public RouteSeatMapTests()
    {
        foreach (var trip in new[] { Trip1, Trip2, Trip3 }) AddWagon(trip, Wagon, WagonType.Compartment);
        _sut = new SeatMapService(new SeatRepository(_db), _clock);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task Seat_is_available_only_if_free_on_every_trip()
    {
        Sell(Trip1, 2);
        Sell(Trip2, 2, 3);
        Sell(Trip3, 2, 4);

        var wagon = await GetWagonAsync(Trip1, Trip2, Trip3);

        Assert.Equal([1], AvailableInFirstCompartment(wagon));
        Assert.Equal(33, wagon.AvailableCount);
    }

    [Fact]
    public async Task Trips_outside_the_client_route_do_not_matter()
    {
        Sell(Trip1, 2);
        Sell(Trip3, 3);

        var wagon = await GetWagonAsync(Trip2);

        Assert.Equal([1, 2, 3, 4], AvailableInFirstCompartment(wagon));
    }

    [Fact]
    public async Task Sold_wins_over_reserved()
    {
        Reserve(Trip1, 1, Other);
        Sell(Trip2, 1);
        Reserve(Trip1, 2, Other);

        var wagon = await GetWagonAsync(Trip1, Trip2);

        Assert.Equal(SeatStatus.Sold, SeatOf(wagon, 1).Status);
        Assert.Equal(SeatStatus.Reserved, SeatOf(wagon, 2).Status);
    }

    [Fact]
    public async Task Expired_reservation_does_not_block_the_seat()
    {
        Reserve(Trip2, 1, Other);
        _clock.Advance(TimeSpan.FromMinutes(16));

        Assert.Equal(SeatStatus.Available, SeatOf(await GetWagonAsync(Trip1, Trip2), 1).Status);
    }

    [Fact]
    public async Task Seat_is_mine_only_if_held_on_the_whole_route()
    {
        Reserve(Trip1, 1, Me);
        var firstExpiry = _clock.GetUtcNow().AddMinutes(15);
        _clock.Advance(TimeSpan.FromMinutes(5));
        Reserve(Trip2, 1, Me);
        Reserve(Trip1, 2, Me);

        var wagon = await GetWagonAsync(Trip1, Trip2);

        Assert.True(SeatOf(wagon, 1).IsMine);
        Assert.Equal(firstExpiry, SeatOf(wagon, 1).ReservedUntil);
        Assert.Equal(SeatStatus.Reserved, SeatOf(wagon, 2).Status);
        Assert.False(SeatOf(wagon, 2).IsMine);
        Assert.Null(SeatOf(wagon, 2).ReservedUntil);
    }

    [Fact]
    public async Task Only_wagons_running_the_whole_route_are_returned()
    {
        AddWagon(Trip1, 5, WagonType.Lux);
        AddWagon(Trip1, 6, WagonType.Lux);
        AddWagon(Trip2, 6, WagonType.Platzkart);

        var result = await _sut.GetRouteSeatMapAsync([Trip1, Trip2], null, null, CancellationToken.None);
        var missing = await _sut.GetRouteSeatMapAsync([Trip1, Trip2], 5, null, CancellationToken.None);

        Assert.Equal(Wagon, Assert.Single(result.Value.Wagons).WagonNumber);
        Assert.Equal("wagon_not_found", missing.Error!.Code);
    }

    [Fact]
    public async Task Duplicate_trip_ids_are_ignored()
    {
        var result = await _sut.GetRouteSeatMapAsync([Trip1, Trip1, Trip2], null, null, CancellationToken.None);

        Assert.Equal([Trip1, Trip2], result.Value.TripIds);
        Assert.Equal(36, result.Value.AvailableCount);
    }

    [Fact]
    public async Task Unknown_trip_fails_instead_of_being_skipped()
    {
        var result = await _sut.GetRouteSeatMapAsync([Trip1, Guid.NewGuid()], null, null, CancellationToken.None);

        Assert.Equal(ErrorKind.NotFound, result.Error!.Kind);
        Assert.Equal("trip_not_found", result.Error.Code);
    }

    [Fact]
    public async Task Empty_or_too_long_trip_list_is_rejected()
    {
        var tooMany = Enumerable.Range(0, SeatMapService.MaxTripsPerRoute + 1).Select(_ => Guid.NewGuid()).ToArray();

        var empty = await _sut.GetRouteSeatMapAsync([], null, null, CancellationToken.None);
        var tooLong = await _sut.GetRouteSeatMapAsync(tooMany, null, null, CancellationToken.None);

        Assert.Equal("trips_required", empty.Error!.Code);
        Assert.Equal("too_many_trips", tooLong.Error!.Code);
    }

    [Fact]
    public async Task Single_trip_seat_map_still_works()
    {
        Reserve(Trip1, 1, Me);
        Sell(Trip1, 2);

        var map = await _sut.GetSeatMapAsync(Trip1, Wagon, Me, CancellationToken.None);

        Assert.Equal(34, map!.AvailableCount);
        Assert.True(map.Seats.Single(s => s.Number == 1).IsMine);
        Assert.Equal(SeatStatus.Sold, map.Seats.Single(s => s.Number == 2).Status);
    }

    private async Task<RouteWagonDto> GetWagonAsync(params Guid[] trips) =>
        Assert.Single((await _sut.GetRouteSeatMapAsync(trips, Wagon, Me, CancellationToken.None)).Value.Wagons);

    private static SeatDto SeatOf(RouteWagonDto wagon, int number) => wagon.Seats.Single(s => s.Number == number);

    private static int[] AvailableInFirstCompartment(RouteWagonDto wagon) =>
        wagon.Seats.Where(s => s.Compartment == 1 && s.Status == SeatStatus.Available).Select(s => s.Number).ToArray();

    private void AddWagon(Guid trip, int number, WagonType type)
    {
        _db.TripWagons.Add(new TripWagon { TripId = trip, Number = number, Type = type });
        _db.Seats.AddRange(WagonLayouts.For(type).Select(l => new Seat(trip, number, l.Number)));
        _db.SaveChanges();
    }

    private void Reserve(Guid trip, int seat, Guid user)
    {
        FindSeat(trip, seat).Reserve(user, _clock.GetUtcNow(), TimeSpan.FromMinutes(15));
        _db.SaveChanges();
    }

    private void Sell(Guid trip, params int[] seats)
    {
        foreach (var number in seats)
        {
            Reserve(trip, number, Other);
            FindSeat(trip, number).Sell(Other, _clock.GetUtcNow());
        }
        _db.SaveChanges();
    }

    private Seat FindSeat(Guid trip, int number) =>
        _db.Seats.Single(s => s.TripId == trip && s.WagonNumber == Wagon && s.SeatNumber == number);
}
