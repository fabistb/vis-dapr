using AwesomeAssertions;
using Dapr.Client;
using Moq;
using Second.Models;
using Second.Services;

namespace Second.UnitTests.Services;

[TestClass]
public sealed class StateStoreServiceTests
{
    [TestMethod]
    public async Task GetSharedState_Always_ReadsKeyFromSharedStore()
    {
        var dto = new StateStoreDto("Ada", "Lovelace", 36);
        var dapr = new Mock<DaprClient>();
        dapr.Setup(d => d.GetStateAsync<StateStoreDto>(StateStoreService.StoreName, StateStoreService.Key,
                It.IsAny<ConsistencyMode?>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await new StateStoreService(dapr.Object).GetSharedState();

        result.Should().Be(dto);
    }
}
