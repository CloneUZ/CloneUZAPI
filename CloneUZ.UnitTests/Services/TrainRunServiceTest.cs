using CloneUZ.BLL.Interfaces;
using CloneUZ.BLL.Services;
using CloneUZ.DAL.Interfaces;
using CloneUZ.Domain.DTOs;
using System.Text.Json;
using CloneUZ.Domain.Models;
using DTOs.Requests;
using DTOs.Responses;
using Moq;
using Unit_Tests.Providers.Negativ;
using Unit_Tests.Providers.Positiv;
using Xunit;

namespace Unit_Tests.Services;

public class TrainRunServiceTest
{
    private readonly Mock<IRouteService> _routeService;
    private readonly Mock<ITrainRunRepository> _repository;
    private readonly Mock<ITicketDraftLockService> _lockService;
    
    private readonly TrainRunService _service;

    public TrainRunServiceTest()
    {
        _routeService = new Mock<IRouteService>();
        _repository = new Mock<ITrainRunRepository>();
        _lockService = new Mock<ITicketDraftLockService>();
        _service = new TrainRunService(_routeService.Object, _repository.Object, _lockService.Object);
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