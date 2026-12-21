using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Middleware.Controllers;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Middleware.UnitTests.Controllers;

[TestClass]
public sealed class MiddlewareControllerTests
{
    [TestMethod]
    public void RateLimit_AnyBody_ReturnsOkWithSameBody()
    {
        var body = JsonDocument.Parse("""{"dapr":"dapr is awesome"}""").RootElement;

        var result = new MiddlewareController().RateLimit(body);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        ((JsonElement)ok.Value!).GetRawText().Should().Be(body.GetRawText());
    }
}
