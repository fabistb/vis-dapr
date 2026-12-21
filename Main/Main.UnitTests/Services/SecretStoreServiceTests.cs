using AwesomeAssertions;
using Dapr.Client;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class SecretStoreServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();

    [TestMethod]
    public async Task GetSecretBySecretName_Name_ReturnsFirstValue()
    {
        _dapr.Setup(d => d.GetSecretAsync(SecretStoreService.StoreName, "k", It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string> { ["k"] = "v" });

        (await new SecretStoreService(_dapr.Object).GetSecretBySecretName("k")).Should().Be("v");
    }

    [TestMethod]
    public async Task GetSecrets_Always_ReturnsBulkSecrets()
    {
        var secrets = new Dictionary<string, Dictionary<string, string>> { ["k"] = new() { ["k"] = "v" } };
        _dapr.Setup(d => d.GetBulkSecretAsync(SecretStoreService.StoreName, It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(secrets);

        (await new SecretStoreService(_dapr.Object).GetSecrets()).Should().BeSameAs(secrets);
    }
}
