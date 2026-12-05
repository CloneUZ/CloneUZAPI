using CloneUZ.BLL.Interfaces;
using CloneUZ.BLL.Services;
using CloneUZ.DAL.Interfaces;
using CloneUZ.Domain.DTOs;
using CloneUZ.Domain.Models;
using System.Text.Json;
using Moq;
using Xunit;

namespace Unit_Tests.Services;

public class RouteServiceTest
{
    private readonly Mock<IRouteRepository> _repository;
    private readonly RouteService _service;

    public RouteServiceTest()
    {
        _repository = new Mock<IRouteRepository>();
        _service = new RouteService(_repository.Object);
    }
    [Theory]
    [InlineData(2200001, 2218000, null, null, 2)]
    [InlineData(2200001, 2218000, null, new[] { "Evening" }, 2)]
    [InlineData(2200001, 2218000, null, new[] { "Night", "Evening" }, 2)]
    [InlineData(2200001, 2218000, 8u, null, 1)]
    [InlineData(2200001, 2218000, 8u, new[] { "Night", "Evening" }, 1)]

    public async Task GetFromToTestPositiv(int From, int To, uint? FullTimeLimit,IReadOnlyList<string>? StartLimits,int minNumbers)
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "routes_4.json"));   
        var routesFromRepo = JsonSerializer.Deserialize<List<Route>>(json)!;
        
        _repository.Setup(r =>r .GetRotesFromTo(From, To)).ReturnsAsync(routesFromRepo);
        var result = await _service.GetFromTo(From, To, FullTimeLimit, StartLimits);
        
        Assert.NotNull(result);
        Assert.NotEmpty(result);
        Assert.True(result.Count >= minNumbers);
        _repository.Verify(r => r.GetRotesFromTo(From, To), Times.Once);
    }
    [Theory]
    [InlineData(2218000, 2200001, null, null)]
    [InlineData(2200001, 2200001, 6u, null)]
    [InlineData(2200001, 2218000, null, new[] { "Night" })]
    [InlineData(2200001, 2218000, null, new[] { "Night", "Morning" })]
    public async Task GetFromToTestNegativ(int From, int To, uint? FullTimeLimit,IReadOnlyList<string>? StartLimits)
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "routes_4.json"));   
        var routesFromRepo = JsonSerializer.Deserialize<List<Route>>(json)!;
        
        _repository.Setup(r =>r .GetRotesFromTo(From, To)).ReturnsAsync(routesFromRepo);
        var result = await _service.GetFromTo(From, To, FullTimeLimit, StartLimits);
        
        Assert.NotNull(result);
        Assert.Empty(result);
        _repository.Verify(r => r.GetRotesFromTo(From, To), Times.Once);
    }
    
}