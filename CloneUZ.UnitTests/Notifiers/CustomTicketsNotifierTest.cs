using CloneUZ.API.Hubs;
using CloneUZ.API.Hubs.Notifiers;
using Moq;
using Xunit;

using Microsoft.AspNetCore.SignalR;
namespace Unit_Tests.Notifiers;

public class CustomTicketsNotifierTest
{
    [Fact]
    public async Task TicketCreated_SendsEventToTicketGroup()
    {
        // Arrange
        var ticketId = Guid.NewGuid();
        var clientProxyMock = new Mock<IClientProxy>();
        var hubClientsMock = new Mock<IHubClients>();
        var hubContextMock = new Mock<IHubContext<CustomTicketsHub>>();

        hubClientsMock
            .Setup(c => c.Group(ticketId.ToString()))
            .Returns(clientProxyMock.Object);
        hubContextMock
            .Setup(h => h.Clients)
            .Returns(hubClientsMock.Object);

        var notifier = new CustomTicketsNotifier(hubContextMock.Object);

        // Act
        await notifier.TicketCreated(ticketId);

        // Assert
        hubClientsMock.Verify(c => c.Group(ticketId.ToString()), Times.Once);
        clientProxyMock.Verify(
            p => p.SendCoreAsync(
                "TicketCreated",
                It.Is<object[]>(args => args.Length == 1 && args[0]!.Equals(ticketId)),
                default),
            Times.Once);
    }
}