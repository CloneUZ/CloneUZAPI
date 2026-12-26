using CloneUZ.Api.Contracts.Internal;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Data;
using CloneUZ.Api.Domain;
using CloneUZ.Api.Services;
using Moq;
using System.Text.Json;

namespace CloneUZ.Api.Tests.Services;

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

public class TrainRunServiceTest
{
    private readonly Mock<IRouteService> _routeService;
    private readonly Mock<ITrainRunRepository> _repository;
    private readonly Mock<ITicketDraftLockService> _lockService;
    private readonly Mock<IPriceService> _priceService;
    
    private readonly TrainRunService _service;

    public TrainRunServiceTest()
    {
        _routeService = new Mock<IRouteService>();
        _repository = new Mock<ITrainRunRepository>();
        _lockService = new Mock<ITicketDraftLockService>();
        _priceService = new Mock<IPriceService>();
        _service = new TrainRunService(_routeService.Object, _repository.Object, _lockService.Object,_priceService.Object);
    }
    
    [Theory]
    [MemberData(nameof(TrainRunTestDataPositiv.TicketSearchCases), MemberType = typeof(TrainRunTestDataPositiv))]
    public async Task FindTicketTestPositiv(FindTicket request)
    {
        var json1 = await File.ReadAllTextAsync(Path.Combine("TestData", "service_routes_2.json"));  
        var json2 = await File.ReadAllTextAsync(Path.Combine("TestData", "trainsrun_2.json"));   
        
        var routes = JsonSerializer.Deserialize<List<OperationRouteDTO>>(json1)!;
        var trainsrun = JsonSerializer.Deserialize<List<TrainRun>>(json2)!;
        
        _routeService
            .Setup(r => r.GetFromTo(request.From, request.To, request.FullRouteTimeLimit, request.TimeStartLimits))
            .ReturnsAsync(routes);
        var firstOriginId = routes[0].RoutesOrigin.First().Id;
        var secondOriginId = routes[1].RoutesOrigin.First().Id;
        _repository.Setup(rep => rep.GetTrainRunsBy(firstOriginId)).ReturnsAsync(trainsrun.First());
        _repository.Setup(rep => rep.GetTrainRunsBy(secondOriginId)).ReturnsAsync(trainsrun.Last());
        _lockService.Setup(s => s.CreateTicketNoNotifier(It.IsAny<TicketsAnswer>())).ReturnsAsync(true);
        

        var result = await _service.FindTickets(request);
        
        Assert.NotEmpty(result);
        Assert.NotNull(result);
        
        _routeService.Verify(r=>r.GetFromTo(request.From, request.To, request.FullRouteTimeLimit, request.TimeStartLimits),Times.Once);
        _repository.Verify(rep => rep.GetTrainRunsBy(routes[0].RoutesOrigin.First().Id), Times.Once);
        _repository.Verify(rep => rep.GetTrainRunsBy(routes[1].RoutesOrigin.First().Id), Times.Once);
        _lockService.Verify(s => s.CreateTicketNoNotifier(It.IsAny<TicketsAnswer>()), Times.Once);
    }
    
    [Theory]
    [MemberData(nameof(TrainRunTestDataNegativ.TicketSearchCases), MemberType = typeof(TrainRunTestDataNegativ))]
    public async Task FindTicketTestNegativ(FindTicket request)
    {
        var json1 = await File.ReadAllTextAsync(Path.Combine("TestData", "service_routes_2.json"));  
        var json2 = await File.ReadAllTextAsync(Path.Combine("TestData", "trainsrun_2.json"));   
        
        var routes = JsonSerializer.Deserialize<List<OperationRouteDTO>>(json1)!;
        var trainsrun = JsonSerializer.Deserialize<List<TrainRun>>(json2)!;
        
        _routeService
            .Setup(r => r.GetFromTo(request.From, request.To, request.FullRouteTimeLimit, request.TimeStartLimits))
            .ReturnsAsync(routes);
        var firstOriginId = routes[0].RoutesOrigin.First().Id;
        var secondOriginId = routes[1].RoutesOrigin.First().Id;
        _repository.Setup(rep => rep.GetTrainRunsBy(firstOriginId)).ReturnsAsync(trainsrun.First());
        _repository.Setup(rep => rep.GetTrainRunsBy(secondOriginId)).ReturnsAsync(trainsrun.Last());
        _lockService.Setup(s => s.CreateTicketNoNotifier(It.IsAny<TicketsAnswer>())).ReturnsAsync(true);

        var result = await _service.FindTickets(request);
        
        Assert.Empty(result);
        Assert.NotNull(result);
        
        _routeService.Verify(r=>r.GetFromTo(request.From, request.To, request.FullRouteTimeLimit, request.TimeStartLimits),Times.Once);
        _repository.Verify(rep => rep.GetTrainRunsBy(routes[0].RoutesOrigin.First().Id), Times.Once);
        _repository.Verify(rep => rep.GetTrainRunsBy(routes[1].RoutesOrigin.First().Id), Times.Once);
        _lockService.Verify(s => s.CreateTicketNoNotifier(It.IsAny<TicketsAnswer>()), Times.Never);
    }
}