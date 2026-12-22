using System.Text.Json;
using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class OutboxControllerTests
{
    private readonly Mock<IOutboxService> _service = new();
    private readonly OutboxController _sut;
    private readonly OutboxOrderDto _order = new("o1", "book", 2);

    public OutboxControllerTests() => _sut = new OutboxController(_service.Object, NullLogger<OutboxController>.Instance);

    [TestMethod]
    public async Task SaveOrder_Order_SavesAndReturnsOk()
    {
        (await _sut.SaveOrder(_order)).Should().BeOfType<OkResult>();
        _service.Verify(s => s.SaveOrder(_order), Times.Once);
    }

    [TestMethod]
    public async Task SaveOrderWithProjection_Order_SavesAndReturnsOk()
    {
        (await _sut.SaveOrderWithProjection(_order)).Should().BeOfType<OkResult>();
        _service.Verify(s => s.SaveOrderWithProjection(_order), Times.Once);
    }

    [TestMethod]
    public async Task SaveOrderWithCloudEventOverrides_Order_SavesAndReturnsOk()
    {
        (await _sut.SaveOrderWithCloudEventOverrides(_order)).Should().BeOfType<OkResult>();
        _service.Verify(s => s.SaveOrderWithCloudEventOverrides(_order), Times.Once);
    }

    [TestMethod]
    public async Task GetOrder_Exists_ReturnsOrder()
    {
        _service.Setup(s => s.GetOrder("o1")).ReturnsAsync(_order);

        (await _sut.GetOrder("o1")).Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(_order);
    }

    [TestMethod]
    public async Task GetOrder_Missing_ReturnsNotFound()
    {
        (await _sut.GetOrder("nope")).Should().BeOfType<NotFoundResult>();
    }

    [TestMethod]
    public void Receive_Payload_ReturnsOk()
    {
        _sut.Receive(JsonSerializer.SerializeToElement(new { Id = "o1" })).Should().BeOfType<OkResult>();
    }
}
