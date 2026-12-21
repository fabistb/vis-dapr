using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class PubSubStreamingControllerTests
{
    private readonly Mock<IStreamingSubscriptionService> _subscriptions = new();
    private readonly Mock<IPubSubService> _pubSub = new();
    private readonly PubSubStreamingController _sut;

    public PubSubStreamingControllerTests() => _sut = new PubSubStreamingController(_subscriptions.Object, _pubSub.Object);

    [TestMethod]
    public async Task Subscribe_NewTopic_ReturnsOk()
    {
        _subscriptions.Setup(s => s.SubscribeAsync("t")).ReturnsAsync(true);

        (await _sut.Subscribe("t")).Should().BeOfType<OkResult>();
    }

    [TestMethod]
    public async Task Subscribe_ExistingTopic_ReturnsConflict()
    {
        _subscriptions.Setup(s => s.SubscribeAsync("t")).ReturnsAsync(false);

        (await _sut.Subscribe("t")).Should().BeOfType<ConflictObjectResult>();
    }

    [TestMethod]
    public async Task Unsubscribe_KnownTopic_ReturnsOk()
    {
        _subscriptions.Setup(s => s.UnsubscribeAsync("t")).ReturnsAsync(true);

        (await _sut.Unsubscribe("t")).Should().BeOfType<OkResult>();
    }

    [TestMethod]
    public async Task Unsubscribe_UnknownTopic_ReturnsNotFound()
    {
        _subscriptions.Setup(s => s.UnsubscribeAsync("t")).ReturnsAsync(false);

        (await _sut.Unsubscribe("t")).Should().BeOfType<NotFoundResult>();
    }

    [TestMethod]
    public void GetSubscriptions_Always_ReturnsTopics()
    {
        string[] topics = ["a", "b"];
        _subscriptions.Setup(s => s.GetTopics()).Returns(topics);

        _sut.GetSubscriptions().Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(topics);
    }

    [TestMethod]
    public async Task Publish_Message_PublishesToTopic()
    {
        var result = await _sut.Publish("t", new PubSubMessageDto("1", "hi"));

        result.Should().BeOfType<OkResult>();
        _pubSub.Verify(p => p.PublishMessage("t", "hi", "1"), Times.Once);
    }
}
