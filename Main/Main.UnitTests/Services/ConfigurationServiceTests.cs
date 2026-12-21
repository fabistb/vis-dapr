using AwesomeAssertions;
using Dapr.Client;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class ConfigurationServiceTests
{
    [TestMethod]
    public async Task Configuration_Always_ReadsKeysFromConfigurationStore()
    {
        var response = new GetConfigurationResponse(new Dictionary<string, ConfigurationItem>());
        var dapr = new Mock<DaprClient>();
        dapr.Setup(d => d.GetConfiguration(ConfigurationService.StoreName, ConfigurationService.Keys,
                It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        (await new ConfigurationService(dapr.Object).Configuration()).Should().BeSameAs(response);
    }
}
