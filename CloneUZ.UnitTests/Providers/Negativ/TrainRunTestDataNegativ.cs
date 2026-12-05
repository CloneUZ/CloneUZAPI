using DTOs.Requests;

namespace Unit_Tests.Providers.Negativ;

public static class TrainRunTestDataNegativ
{
    public static IEnumerable<object[]> TicketSearchCases()
    {
        //day changed
        yield return new object[]
        {
            new FindTicket()
            {
                From = 2200001,
                To = 2218000,
                Date = new DateOnly(2026, 11, 19),
                TransfersCount = 0,
                TimeStartLimits = null,
                FullRouteTimeLimit = 8u,
                TrainsType = null,
                PriceFrom = 0u,
                PriceTo = 1000u
            }
        };
        //min price changed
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
                PriceFrom = 5u,
                PriceTo = 1000u
            }
        };
        //changed min price 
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
                PriceFrom = 3,
                PriceTo = 1000u
            }
        };
        //changed max price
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
                PriceFrom = 0,
                PriceTo = 1u
            }
        };
    }
}