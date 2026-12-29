using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CloneUZ.Api.Data.Migrations;

public static class DevTicketDataSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        DateOnly? startDate = null,
        string timeZoneId = "Europe/Kyiv",
        int extraDaysHorizon = 0)
    {
        const string baseSql = """
            INSERT INTO public."Stations" ("Code", "Name", "City", "Latitude", "Longitude") VALUES
            (2200250, 'Бердичів', 'Бердичів', 49.8931, 28.5997),
            (2200001, 'Київ-Пасажирський', 'Київ', 50.4402, 30.4883),
            (2218100, 'Підзамче', 'Львів', 49.855, 24.045),
            (2200350, 'Шепетівка', 'Шепетівка', 50.1833, 27.0667),
            (2218200, 'Трускавець', 'Трускавець', 49.2829, 23.5097),
            (2218220, 'Дрогобич', 'Дрогобич', 49.35, 23.5),
            (2200150, 'Козятин 1', 'Козятин', 49.7183, 28.8411),
            (2200200, 'Вінниця', 'Вінниця', 49.2331, 28.4682),
            (2200300, 'Хмельницький', 'Хмельницький', 49.4229, 26.9871),
            (2200400, 'Тернопіль', 'Тернопіль', 49.5556, 25.5902),
            (2218000, 'Львів', 'Львів', 49.8397, 24.0297),
            (3200500, 'Перемишль', 'Перемишль', 49.776, 22.7745),
            (2214000, 'Чоп', 'Чоп', 48.4297, 22.2114),
            (2213000, 'Мукачево', 'Мукачево', 48.4442, 22.7187)
            ON CONFLICT ("Code") DO NOTHING;

            INSERT INTO public."Routes" ("Id", "Name") VALUES
            ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', '031К Київ-Пас — Перемишль'),
            ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', '028К Київ-Пас — Чоп'),
            ('cccccccc-cccc-cccc-cccc-cccccccccccc', '050К Київ-Пас — Трускавець'),
            ('dddddddd-dddd-dddd-dddd-dddddddddddd', '092К Київ-Пас — Львів')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO public."Trains" ("Id", "Number", "Type", "AvgSpeed", "MoneyPerKiloMeter") VALUES
            ('11111111-aaaa-1111-aaaa-111111111111', 31, 'Нічний експрес', 88.5, 0.0028),
            ('22222222-bbbb-2222-bbbb-222222222222', 28, 'Нічний швидкий', 76, 0.0021),
            ('33333333-cccc-3333-cccc-333333333333', 50, 'Нічний експрес', 84, 0.0025),
            ('44444444-dddd-4444-dddd-444444444444', 92, 'Нічний швидкий', 74.5, 0.0019)
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO public."RouteStations" ("Id", "StationCode", "StationOrder", "ArrivalTime", "DepartTime", "RoutesId") VALUES
            ('782a90d5-83b2-4c90-be02-0e9a2d4f5948', 2218200, 8, '08:30:00', '08:30:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('b4f1f3fe-9bf9-4809-ac27-165091b5e674', 2218100, 3, '06:10:00', '06:12:00', 'dddddddd-dddd-dddd-dddd-dddddddddddd'),
            ('7173c85c-1906-44a8-8eb3-24b570974c52', 2218000, 4, '06:25:00', '06:25:00', 'dddddddd-dddd-dddd-dddd-dddddddddddd'),
            ('ac56755e-350f-43ef-88f9-24b83f82142f', 2200300, 4, '02:17:00', '02:22:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('c708d22c-a9c0-42d7-a0e3-26008420a26f', 2200001, 1, '21:00:00', '21:00:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('cefa5018-d61e-4460-b06c-382e187cec85', 2214000, 5, '09:30:00', '09:30:00', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
            ('64ea5d8f-c30b-4797-b182-3e68972857c1', 2200350, 2, '03:15:00', '03:30:00', 'dddddddd-dddd-dddd-dddd-dddddddddddd'),
            ('6691dfb3-9dd3-45af-ada7-47b047a3ffd8', 2200001, 1, '21:29:00', '21:29:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('2133c255-9a22-4f12-be82-56d7718ece77', 3200500, 7, '08:19:00', '08:19:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('b0500e37-105f-4abb-8a9b-58d27609208c', 2200200, 3, '00:05:00', '00:10:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('4d88627a-8358-4cff-9e90-5e43fea29676', 2213000, 4, '08:30:00', '08:35:00', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
            ('13727868-c0e2-4bb1-a68d-60a5481b2453', 2218000, 3, '04:30:00', '05:00:00', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
            ('1598469d-5fcb-4d9f-bd4b-6a3a9058ec3a', 2200150, 2, '23:15:00', '23:17:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('6b63beb7-65ab-463b-b7a9-72b02dc92893', 2200200, 3, '00:17:00', '00:22:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('f5da3cc0-d2a6-42e2-897c-7b0b26f1e216', 2200300, 4, '02:00:00', '02:05:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('06dadb38-861f-4030-a8eb-96fde27e001c', 2218220, 7, '07:50:00', '08:10:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('c298d88c-dba2-43a4-a082-a115ee812333', 2200400, 5, '03:45:00', '03:50:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc'),
            ('f59cb35a-f8d5-46f0-8110-a266595ae6f0', 2200150, 2, '23:24:00', '23:26:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('d10a8355-25c0-495f-99e2-b360387620b1', 2218000, 6, '06:00:00', '06:20:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('c69b9a24-a778-41df-8627-bbe7a873eb27', 2200400, 5, '04:03:00', '04:08:00', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
            ('f573c717-4ab4-4ff7-b93b-bd4f219c79d9', 2200001, 1, '22:10:00', '22:10:00', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
            ('44de8388-669d-431d-ad72-c6e2d3459fae', 2200001, 1, '23:00:00', '23:00:00', 'dddddddd-dddd-dddd-dddd-dddddddddddd'),
            ('7f7c3dc4-9fa5-4bf5-b179-f9f3f412bb2b', 2200250, 2, '00:10:00', '00:12:00', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'),
            ('eb5b6883-401d-43f0-b6f6-fe1d901c6489', 2218000, 6, '05:45:00', '06:10:00', 'cccccccc-cccc-cccc-cccc-cccccccccccc')
            ON CONFLICT ("Id") DO NOTHING;

            INSERT INTO public."Trips" ("Id", "TrainId", "FromId", "ToId") VALUES
            ('f1000004-0000-0000-0000-000000000004', '22222222-bbbb-2222-bbbb-222222222222', 'f573c717-4ab4-4ff7-b93b-bd4f219c79d9', '7f7c3dc4-9fa5-4bf5-b179-f9f3f412bb2b'),
            ('f1000005-0000-0000-0000-000000000005', '22222222-bbbb-2222-bbbb-222222222222', '7f7c3dc4-9fa5-4bf5-b179-f9f3f412bb2b', '13727868-c0e2-4bb1-a68d-60a5481b2453'),
            ('f1000008-0000-0000-0000-000000000008', '22222222-bbbb-2222-bbbb-222222222222', '13727868-c0e2-4bb1-a68d-60a5481b2453', '4d88627a-8358-4cff-9e90-5e43fea29676'),
            ('f1000009-0000-0000-0000-000000000009', '22222222-bbbb-2222-bbbb-222222222222', '4d88627a-8358-4cff-9e90-5e43fea29676', 'cefa5018-d61e-4460-b06c-382e187cec85')
            ON CONFLICT ("Id") DO NOTHING;
            """;

        await db.Database.ExecuteSqlRawAsync(baseSql);

        var today = startDate ?? GetLocalToday(timeZoneId);

        const string trainRunsSql = """
            INSERT INTO public."TrainRuns" ("Id", "TrainId", "RouteId", "Date", "DelayMinuts", "Status") VALUES
            ('e1000001-0000-0000-0000-000000000001', '11111111-aaaa-1111-aaaa-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', @d0, 0, 'За розкладом'),
            ('e1000002-0000-0000-0000-000000000002', '11111111-aaaa-1111-aaaa-111111111111', 'cccccccc-cccc-cccc-cccc-cccccccccccc', @d2, 5, 'Затримується'),
            ('e1000003-0000-0000-0000-000000000003', '22222222-bbbb-2222-bbbb-222222222222', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', @d0, 0, 'За розкладом'),
            ('e1000004-0000-0000-0000-000000000004', '22222222-bbbb-2222-bbbb-222222222222', 'dddddddd-dddd-dddd-dddd-dddddddddddd', @d1, 0, 'За розкладом'),
            ('e1000005-0000-0000-0000-000000000005', '33333333-cccc-3333-cccc-333333333333', 'cccccccc-cccc-cccc-cccc-cccccccccccc', @d0, 12, 'Затримується'),
            ('e1000006-0000-0000-0000-000000000006', '33333333-cccc-3333-cccc-333333333333', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', @d3, 0, 'За розкладом'),
            ('e1000007-0000-0000-0000-000000000007', '44444444-dddd-4444-dddd-444444444444', 'dddddddd-dddd-dddd-dddd-dddddddddddd', @d0, 0, 'За розкладом'),
            ('e1000008-0000-0000-0000-000000000008', '44444444-dddd-4444-dddd-444444444444', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', @d4, 0, 'Заплановано')
            ON CONFLICT ("Id") DO UPDATE SET
                "Date" = EXCLUDED."Date",
                "DelayMinuts" = EXCLUDED."DelayMinuts",
                "Status" = EXCLUDED."Status";
            """;

        var runParams = new[]
        {
            new NpgsqlParameter("d0", today),
            new NpgsqlParameter("d1", today.AddDays(1)),
            new NpgsqlParameter("d2", today.AddDays(2)),
            new NpgsqlParameter("d3", today.AddDays(3)),
            new NpgsqlParameter("d4", today.AddDays(4)),
        };

        await db.Database.ExecuteSqlRawAsync(trainRunsSql, runParams);

        if (extraDaysHorizon > 0)
        {
            await SeedRollingRunsAsync(db, today, extraDaysHorizon);
        }

        const string offersSql = """
            INSERT INTO public."AdditionalOffers" ("Id", "OriginOfferId", "Type", "Price", "ChoosedBy", "TripIds") VALUES
            ('a1000001-0000-0000-0000-000000000001', NULL, 'Чай у дорогу', 35.00, NULL, @emptyTrips),
            ('a1000002-0000-0000-0000-000000000002', NULL, 'Подорож із твариною', 150.00, NULL, @emptyTrips)
            ON CONFLICT ("Id") DO NOTHING;
            """;

        var emptyTripsParam = new NpgsqlParameter("emptyTrips", Array.Empty<Guid>());
        await db.Database.ExecuteSqlRawAsync(offersSql, emptyTripsParam);
    }

    private static DateOnly GetLocalToday(string timeZoneId)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return DateOnly.FromDateTime(localNow);
        }
        catch (TimeZoneNotFoundException)
        {
            return DateOnly.FromDateTime(DateTime.Now);
        }
    }

    private static async Task SeedRollingRunsAsync(AppDbContext db, DateOnly today, int days)
    {
        var routeIds = new[]
        {
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
        };

        var trainIds = new[]
        {
            Guid.Parse("11111111-aaaa-1111-aaaa-111111111111"),
            Guid.Parse("22222222-bbbb-2222-bbbb-222222222222"),
            Guid.Parse("33333333-cccc-3333-cccc-333333333333"),
            Guid.Parse("44444444-dddd-4444-dddd-444444444444"),
        };

        for (var offset = 0; offset < days; offset++)
        {
            var date = today.AddDays(offset);
            var routeId = routeIds[offset % routeIds.Length];
            var trainId = trainIds[offset % trainIds.Length];

            // Детермінований GUID на день, щоб перезапуск оновлював ті самі тестові рейси
            var bytes = new byte[16];
            BitConverter.GetBytes(0xE2000000).CopyTo(bytes, 0);
            BitConverter.GetBytes(offset).CopyTo(bytes, 12);
            var runId = new Guid(bytes);

            const string sql = """
                INSERT INTO public."TrainRuns" ("Id", "TrainId", "RouteId", "Date", "DelayMinuts", "Status")
                VALUES (@id, @trainId, @routeId, @date, 0, 'За розкладом')
                ON CONFLICT ("Id") DO UPDATE SET
                    "Date" = EXCLUDED."Date",
                    "TrainId" = EXCLUDED."TrainId",
                    "RouteId" = EXCLUDED."RouteId";
                """;

            await db.Database.ExecuteSqlRawAsync(
                sql,
                new NpgsqlParameter("id", runId),
                new NpgsqlParameter("trainId", trainId),
                new NpgsqlParameter("routeId", routeId),
                new NpgsqlParameter("date", date));
        }
    }
}
