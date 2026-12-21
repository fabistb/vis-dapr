using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class PubSubControllerTests
{
    private readonly Mock<IPubSubService> _service = new();
    private readonly PubSubController _sut;

    public PubSubControllerTests() => _sut = new PubSubController(_service.Object, NullLogger<PubSubController>.Instance);

    [TestMethod]
    public async Task PublishMessage_Message_PublishesToReceiveTopic()
    {
        var result = await _sut.PublishMessage(new PubSubMessageDto(null, "hi"));

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.PublishMessage("pub-sub-receive", "hi", null), Times.Once);
    }

    [TestMethod]
    public async Task PublishMessageFilter_Message_PublishesWithVersion()
    {
        var result = await _sut.PublishMessageFilter(new PubSubMessageDto("2", "hi"));

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.PublishMessage("pub-sub-filter", "hi", "2"), Times.Once);
    }

    [TestMethod]
    public void Receivers_Message_ReturnOk()
    {
        var message = new PubSubMessageDto("1", "hi");

        _sut.ReceiveMessage(message).Should().BeOfType<OkResult>();
        _sut.ReceiveMessageVersion1(message).Should().BeOfType<OkResult>();
        _sut.ReceiveMessageVersion2(message).Should().BeOfType<OkResult>();
        _sut.ReceiveDeadletterMessage(message).Should().BeOfType<OkResult>();
    }

    [TestMethod]
    public void ReceiveActiveMessage_Message_Throws()
    {
        var act = () => _sut.ReceiveActiveMessage(new PubSubMessageDto(null, "hi"));

        act.Should().Throw<Exception>().WithMessage("invalid message");
    }
}
