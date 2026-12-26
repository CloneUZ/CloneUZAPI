using CloneUZ.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace CloneUZ.Api.Data;

/// <summary>
/// Demo record db
/// </summary>
public static class DevDataSeeder
{
    public static readonly Guid DemoTripId = Guid.Parse("f1000004-0000-0000-0000-000000000004");
    public static readonly Guid DemoTripId2 = Guid.Parse("f1000005-0000-0000-0000-000000000005");

    /// <summary>
    /// Маршрут из трёх участков; проданные места вагона 2 по участкам. В первом купе на весь маршрут свободно только место 1.
    /// </summary>
    private static readonly (Guid TripId, int[] SoldSeats)[] DemoRoute =
    [
        (Guid.Parse("f1000004-0000-0000-0000-000000000004"), [2]),
        (Guid.Parse("f1000005-0000-0000-0000-000000000005"), [2, 3]),
        (Guid.Parse("f1000008-0000-0000-0000-000000000008"), [2, 4]),
        (Guid.Parse("f1000009-0000-0000-0000-000000000009"), [5, 6,7]),
    ];

    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedTripAsync(db, DemoTripId, []);
        foreach (var (tripId, soldSeats) in DemoRoute)
            await SeedTripAsync(db, tripId, soldSeats);
        
    }

    private static async Task SeedTripAsync(AppDbContext db, Guid tripId, int[] soldInWagon2)
    {
        if (await db.TripWagons.AnyAsync(w => w.TripId == tripId)) return;

        var wagons = new[]
        {
            new TripWagon { TripId = tripId, Number = 1, Type = WagonType.Lux },
            new TripWagon { TripId = tripId, Number = 2, Type = WagonType.Compartment },
            new TripWagon { TripId = tripId, Number = 3, Type = WagonType.Platzkart },
        };
        db.TripWagons.AddRange(wagons);

        foreach (var wagon in wagons)
            foreach (var layout in WagonLayouts.For(wagon.Type))
            {
                var seat = new Seat(tripId, wagon.Number, layout.Number);
                if (wagon.Number == 2 && soldInWagon2.Contains(layout.Number))
                {
                    var now = DateTimeOffset.UtcNow;
                    seat.Reserve(Guid.Empty, now, TimeSpan.FromMinutes(1));
                    seat.Sell(Guid.Empty, now);
                }
                db.Seats.Add(seat);
            }

        await db.SaveChangesAsync();
    }
}
