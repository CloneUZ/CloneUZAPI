using DTOs.Requests;

namespace Unit_Tests.Providers.Positiv;

public static class TrainRunTestDataPositiv
{
    public static IEnumerable<object[]> TicketSearchCases()
    {
        yield return new object[]
        {
            new FindTicket()
            {
                From = 2200001,
                To = 2218000,
                Date = new DateOnly(2026, 11, 21),
                TransfersCount = 0,
                TimeStartLimits = null,
                FullRouteTimeLimit = 8u,
                TrainsType = null,
                PriceFrom = 0u,
                PriceTo = 1000u
            }
        };
        //only max price decrise
        yield return new object[]
        {
            new FindTicket()
            {
                From = 2200001,
                To = 2218000,
                Date = new DateOnly(2026, 11, 21),
                TransfersCount = 0,
                TimeStartLimits = null,
                FullRouteTimeLimit = 8u,
                TrainsType = null,
                PriceFrom = 0u,
                PriceTo = 2u
            }
        };
        // only type changed
        yield return new object[]
        {
            new FindTicket()
            {
                From = 2200001,
                To = 2218000,
                Date = new DateOnly(2026, 11, 21),
                TransfersCount = 0,
                TimeStartLimits = null,
                FullRouteTimeLimit = 8u,
                TrainsType = new []{"Нічний швидкий"},
                PriceFrom = 0u,
                PriceTo = 1000u
            }
        };
        // type and price changed
        yield return new object[]
        {
            new FindTicket()
            {
                From = 2200001,
                To = 2218000,
                Date = new DateOnly(2026, 11, 21),
                TransfersCount = 0,
                TimeStartLimits = null,
                FullRouteTimeLimit = 8u,
                TrainsType = new []{"Нічний швидкий"},
                PriceFrom = 1u,
                PriceTo = 2u
            }
        };
    }
}