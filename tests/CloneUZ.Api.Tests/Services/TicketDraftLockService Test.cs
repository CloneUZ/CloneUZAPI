using System.Text.Json;
using CloneUZ.Api.Contracts.Responses;
using CloneUZ.Api.Realtime;
using CloneUZ.Api.Services;
using Moq;
using StackExchange.Redis;

namespace CloneUZ.Api.Tests.Services;

public sealed class TicketDraftLockServiceTest
{
    private readonly Mock<ICustomTicketsNotifier> _notifier;
    private readonly Mock<StackExchange.Redis.IDatabase> _database;
    private readonly Mock<IConnectionMultiplexer> _redis;
    private readonly TicketDraftLockService _service;
    
    public TicketDraftLockServiceTest()
    {
        _notifier = new Mock<ICustomTicketsNotifier>();
        _database = new Mock<StackExchange.Redis.IDatabase>();
        _redis = new Mock<IConnectionMultiplexer>();
        _redis
            .Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(_database.Object);
        _service = new TicketDraftLockService(_notifier.Object,_database.Object );
    }
    
    [Fact]
    public async Task CreateTicketTestPositiv()
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "ticket_answer_1.json"));  
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var ticketjson = JsonSerializer.Deserialize<List<TicketsAnswer>>(json,options)!;
        var ticket = ticketjson[0];
        var expectedKey = $"custom-ticket:{ticket.CustomTicketId}";
        
        _notifier.Setup(n=>n.TicketCreated(ticket.CustomTicketId)).Returns(Task.CompletedTask);
        _database
            .Setup(db => db.StringSetAsync(
                It.Is<RedisKey>(k => k.ToString() == expectedKey),
                It.IsAny<RedisValue>(),
                It.IsAny<Expiration>(),
                It.IsAny<ValueCondition>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        var result = await _service.CreateTicket(ticket);

        Assert.True(result);

        _notifier.Verify(n => n.TicketCreated(ticket.CustomTicketId), Times.Once);
        _database
            .Verify(db => db.StringSetAsync(
                It.Is<RedisKey>(k => k.ToString() == expectedKey),
                It.IsAny<RedisValue>(),
                It.IsAny<Expiration>(),
                It.IsAny<ValueCondition>(),
                It.IsAny<CommandFlags>()), Times.Once);
    }
    [Fact]
    public async Task DeleteTicketTestPositiv()
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "ticket_answer_1.json"));  
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var ticketjson = JsonSerializer.Deserialize<List<TicketsAnswer>>(json,options)!;
        var ticket = ticketjson[0];
        var expectedKey = $"custom-ticket:{ticket.CustomTicketId}";
        
        _notifier.Setup(n=>n.TicketDeleted(ticket.CustomTicketId)).Returns(Task.CompletedTask);
        _database
            .Setup(db => db.KeyDeleteAsync(expectedKey))
            .ReturnsAsync(true);
        var result = await _service.DeleteTicket(ticket);
        Assert.True(result);
        
        _notifier.Verify(n=>n.TicketDeleted(ticket.CustomTicketId),Times.Once);
        _database
            .Verify(db => db.KeyDeleteAsync(expectedKey),Times.Once());
    }
    
    [Fact]
    public async Task CreateTicketNoNotifierTestPositiv()
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "ticket_answer_1.json"));  
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var ticketjson = JsonSerializer.Deserialize<List<TicketsAnswer>>(json,options)!;
        var ticket = ticketjson[0];
        var expectedKey = $"custom-ticket:{ticket.CustomTicketId}";
        
        _database
            .Setup(db => db.StringSetAsync(
                It.Is<RedisKey>(k => k.ToString() == expectedKey),
                It.IsAny<RedisValue>(),
                It.IsAny<Expiration>(),
                It.IsAny<ValueCondition>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);
        
        var result = await _service.CreateTicketNoNotifier(ticket);
        
        Assert.True(result);
        
        _database
            .Verify(db => db.StringSetAsync(
                It.Is<RedisKey>(k => k.ToString() == expectedKey),
                It.IsAny<RedisValue>(),
                It.IsAny<Expiration>(),
                It.IsAny<ValueCondition>(),
                It.IsAny<CommandFlags>()), Times.Once);
    }
    [Fact]
    public async Task DeleteTicketNoNotifierTestPositiv() 
    { 
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "ticket_answer_1.json"));  
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var ticketjson = JsonSerializer.Deserialize<List<TicketsAnswer>>(json,options)!;
        var ticket = ticketjson[0]; 
        var expectedKey = $"custom-ticket:{ticket.CustomTicketId}";
            
        _database
            .Setup(db => db.KeyDeleteAsync(expectedKey))
            .ReturnsAsync(true);
            
        var result = await _service.DeleteTicketNoNotifier(ticket);
            
        Assert.True(result);
            
        _database
            .Verify(db => db.KeyDeleteAsync(expectedKey),Times.Once());
        }

    [Fact]
    public async Task GetTicketDraftTestPositiv()
    {
        var json = await File.ReadAllTextAsync(Path.Combine("TestData", "ticket_answer_1.json"));  
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        var ticketjson = JsonSerializer.Deserialize<List<TicketsAnswer>>(json,options)!;
        var ticket = ticketjson[0];
        
        Guid ticketId = ticket.CustomTicketId;
        string key = $"custom-ticket:{ticketId}";

        _database.Setup(db => 
            db.StringGetSetExpiryAsync(key, TimeSpan.FromMinutes(5)))
            .ReturnsAsync(new RedisValue(JsonSerializer.Serialize(ticket)));
       var result = await  _service.GetTicketDraft(ticketId);

       Assert.NotNull(result);
       Assert.Equal(ticketId, result.CustomTicketId);

       _database.Verify(db =>
           db.StringGetSetExpiryAsync(key, TimeSpan.FromMinutes(5)),Times.Once());
    }
    
}