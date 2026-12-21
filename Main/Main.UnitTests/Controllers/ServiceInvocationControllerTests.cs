using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class ServiceInvocationControllerTests
{
    [TestMethod]
    public async Task InvokeService_Request_InvokesAndReturnsOk()
    {
        var service = new Mock<IServiceInvocationService>();
        var request = new ServiceInvocationDto("hi");

        var result = await new ServiceInvocationController(service.Object).InvokeService(request);

        result.Should().BeOfType<OkResult>();
        service.Verify(s => s.Invoke(request), Times.Once);
    }
}
