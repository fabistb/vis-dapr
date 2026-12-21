using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class ServiceBusQueueServiceTests
{
    [TestMethod]
    public async Task AddMessage_Message_InvokesCreateOnQueueBinding()
    {
        var dapr = new Mock<DaprClient>();

        await new ServiceBusQueueService(dapr.Object).AddMessage(new ServiceBusMessageDto("hi"));

        dapr.Verify(d => d.InvokeBindingAsync(
            It.Is<BindingRequest>(r => r.BindingName == ServiceBusQueueService.BindingName && r.Operation == "create"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
