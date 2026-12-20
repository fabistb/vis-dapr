using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Second.Controllers;
using Second.Models;

namespace Second.UnitTests.Controllers;

[TestClass]
public sealed class ServiceInvocationControllerTests
{
    [TestMethod]
    public void Receive_Message_ReturnsOk()
    {
        var controller = new ServiceInvocationController(NullLogger<ServiceInvocationController>.Instance);

        controller.Receive(new ServiceInvocationDto("hi")).Should().BeOfType<OkResult>();
    }
}
