using System.Net;
using AwesomeAssertions;
using Main.Services;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class ResiliencyServiceTests
{
    [TestMethod]
    public async Task ExhaustResource_SuccessStatus_Calls300Times()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK);

        await new ResiliencyService(new HttpClient(handler)).ExhaustResource();

        handler.Requests.Should().HaveCount(300);
    }

    [TestMethod]
    public async Task ExhaustResource_FailureStatus_Throws()
    {
        var client = new HttpClient(new StubHttpMessageHandler(HttpStatusCode.TooManyRequests));

        await Assert.ThrowsAsync<Exception>(() => new ResiliencyService(client).ExhaustResource());
    }
}
