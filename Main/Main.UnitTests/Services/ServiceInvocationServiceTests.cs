using System.Net;
using AwesomeAssertions;
using Main.Models;
using Main.Services;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class ServiceInvocationServiceTests
{
    [TestMethod]
    public async Task Invoke_SuccessStatus_PostsToSecondService()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK);

        await new ServiceInvocationService(new HttpClient(handler)).Invoke(new ServiceInvocationDto("hi"));

        handler.Requests.Should().ContainSingle().Which.RequestUri!.ToString().Should().Be("http://second/api/v1.0/service-invocation");
    }

    [TestMethod]
    public async Task Invoke_FailureStatus_Throws()
    {
        var client = new HttpClient(new StubHttpMessageHandler(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<Exception>(() => new ServiceInvocationService(client).Invoke(new ServiceInvocationDto("hi")));
    }
}
