using AwesomeAssertions;
using Main.Controllers;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class ResiliencyControllerTests
{
    [TestMethod]
    public async Task TriggerResiliency_Always_ExhaustsResourceAndReturnsOk()
    {
        var service = new Mock<IResiliencyService>();

        var result = await new ResiliencyController(service.Object).TriggerResiliency();

        result.Should().BeOfType<OkResult>();
        service.Verify(s => s.ExhaustResource(), Times.Once);
    }
}
