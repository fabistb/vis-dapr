using AwesomeAssertions;
using Main.Controllers;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class SecretsControllerTests
{
    private readonly Mock<ISecretStoreService> _service = new();

    [TestMethod]
    public async Task GetSecretValue_Name_ReturnsSecret()
    {
        _service.Setup(s => s.GetSecretBySecretName("k")).ReturnsAsync("v");

        var result = await new SecretsController(_service.Object).GetSecretValue("k");

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be("v");
    }

    [TestMethod]
    public async Task GetSecrets_Always_ReturnsAllSecrets()
    {
        var secrets = new Dictionary<string, Dictionary<string, string>>();
        _service.Setup(s => s.GetSecrets()).ReturnsAsync(secrets);

        var result = await new SecretsController(_service.Object).GetSecrets();

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(secrets);
    }
}
