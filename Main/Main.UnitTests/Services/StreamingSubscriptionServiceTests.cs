using GrpcDaprClient = Dapr.Client.Autogen.Grpc.v1.Dapr.DaprClient;
using AwesomeAssertions;
using Dapr.Messaging.PublishSubscribe;
using Main.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class StreamingSubscriptionServiceTests
{
    private readonly Mock<DaprPublishSubscribeClient> _client = new Mock<DaprPublishSubscribeClient>(Mock.Of<GrpcDaprClient>(), new HttpClient(), (string?)null);
    private readonly Mock<IAsyncDisposable> _subscription = new();
    private readonly StreamingSubscriptionService _sut;

    public StreamingSubscriptionServiceTests()
    {
        _client.Setup(c => c.SubscribeAsync(PubSubService.PubSubName, It.IsAny<string>(), It.IsAny<DaprSubscriptionOptions>(),
                It.IsAny<TopicMessageHandler>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_subscription.Object);
        _sut = new StreamingSubscriptionService(_client.Object, NullLogger<StreamingSubscriptionService>.Instance);
    }

    [TestMethod]
    public async Task SubscribeAsync_NewTopic_ReturnsTrueAndTracksTopic()
    {
        (await _sut.SubscribeAsync("t")).Should().BeTrue();

        _sut.GetTopics().Should().BeEquivalentTo(["t"]);
    }

    [TestMethod]
    public async Task SubscribeAsync_ExistingTopic_ReturnsFalse()
    {
        await _sut.SubscribeAsync("t");

        (await _sut.SubscribeAsync("t")).Should().BeFalse();
    }

    [TestMethod]
    public async Task UnsubscribeAsync_KnownTopic_DisposesSubscriptionAndRemovesTopic()
    {
        await _sut.SubscribeAsync("t");

        (await _sut.UnsubscribeAsync("t")).Should().BeTrue();

        _subscription.Verify(s => s.DisposeAsync(), Times.Once);
        _sut.GetTopics().Should().BeEmpty();
    }

    [TestMethod]
    public async Task UnsubscribeAsync_UnknownTopic_ReturnsFalse() =>
        (await _sut.UnsubscribeAsync("t")).Should().BeFalse();

    [TestMethod]
    public async Task DisposeAsync_ActiveSubscription_DisposesItAndRejectsNewSubscriptions()
    {
        await _sut.SubscribeAsync("t");

        await _sut.DisposeAsync();

        _subscription.Verify(s => s.DisposeAsync(), Times.Once);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => _sut.SubscribeAsync("u"));
    }
}
