using AwesomeAssertions;
using Dapr.Client;
using Main.Controllers;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class ConfigurationControllerTests
{
    [TestMethod]
    public async Task Get_Always_ReturnsConfiguration()
    {
        var configuration = new GetConfigurationResponse(new Dictionary<string, ConfigurationItem>());
        var service = new Mock<IConfigurationService>();
        service.Setup(s => s.Configuration()).ReturnsAsync(configuration);

        var result = await new ConfigurationController(service.Object).Get();

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(configuration);
    }
}
