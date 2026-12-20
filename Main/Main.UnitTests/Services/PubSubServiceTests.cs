using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class PubSubServiceTests
{
    [TestMethod]
    public async Task PublishMessage_Message_PublishesDtoToMessageBus()
    {
        var dapr = new Mock<DaprClient>();

        await new PubSubService(dapr.Object).PublishMessage("t", "hi", "2");

        dapr.Verify(d => d.PublishEventAsync(PubSubService.PubSubName, "t",
            It.Is<PubSubMessageDto>(m => m.Message == "hi" && m.Version == "2"), It.IsAny<CancellationToken>()), Times.Once);
    }
}
