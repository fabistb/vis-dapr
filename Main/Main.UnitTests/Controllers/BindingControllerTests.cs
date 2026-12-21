using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class BindingControllerTests
{
    private readonly Mock<IBlobStorageService> _blobs = new();
    private readonly Mock<IServiceBusQueueService> _queue = new();
    private readonly BindingController _sut;

    public BindingControllerTests() =>
        _sut = new BindingController(_blobs.Object, _queue.Object, NullLogger<BindingController>.Instance);

    [TestMethod]
    public async Task CreateBlob_Request_ReturnsBlobUrl()
    {
        var request = new CreateBlobDto("a.json", new BlobData("x"));
        _blobs.Setup(b => b.Create(request)).ReturnsAsync("https://blob/a.json");

        var result = await _sut.CreateBlob(request);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be("https://blob/a.json");
    }

    [TestMethod]
    public async Task GetBlob_Name_ReturnsBlob()
    {
        var blob = new object();
        _blobs.Setup(b => b.Get("a.json", true)).ReturnsAsync(blob);

        var result = await _sut.GetBlob("a.json", true);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(blob);
    }

    [TestMethod]
    public async Task ListBlobs_Request_ReturnsList()
    {
        var request = new BlobStorageListDto(10, null, null, null);
        var list = new object();
        _blobs.Setup(b => b.List(request)).ReturnsAsync(list);

        var result = await _sut.ListBlobs(request);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(list);
    }

    [TestMethod]
    public async Task DeleteBlob_Name_DeletesAndReturnsOk()
    {
        var result = await _sut.DeleteBlob("a.json");

        result.Should().BeOfType<OkResult>();
        _blobs.Verify(b => b.Delete("a.json"), Times.Once);
    }

    [TestMethod]
    public async Task SendServiceBusMessage_Message_AddsMessageAndReturnsOk()
    {
        var message = new ServiceBusMessageDto("hi");

        var result = await _sut.SendServiceBusMessage(message);

        result.Should().BeOfType<OkResult>();
        _queue.Verify(q => q.AddMessage(message), Times.Once);
    }

    [TestMethod]
    public void ReceiveServiceBusMessage_Message_ReturnsOk() =>
        _sut.ReceiveServiceBusMessage(new ServiceBusMessageDto("hi")).Should().BeOfType<OkResult>();
}
