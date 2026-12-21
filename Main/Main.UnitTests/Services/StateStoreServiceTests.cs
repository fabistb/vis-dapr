using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class StateStoreServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();
    private readonly StateStoreDto _dto = new("Ada", "Lovelace", 36);

    [TestMethod]
    public async Task Get_Always_ReadsKeyFromStateStore()
    {
        _dapr.Setup(d => d.GetStateAsync<StateStoreDto>(StateStoreService.StoreName, StateStoreService.Key,
                It.IsAny<ConsistencyMode?>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_dto);

        (await new StateStoreService(_dapr.Object).Get()).Should().Be(_dto);
    }

    [TestMethod]
    public async Task GetEtag_Always_ReturnsStateAndETag()
    {
        _dapr.Setup(d => d.GetStateAndETagAsync<StateStoreDto>(StateStoreService.StoreName, StateStoreService.Key,
                It.IsAny<ConsistencyMode?>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((_dto, "7"));

        (await new StateStoreService(_dapr.Object).GetEtag()).Should().Be((_dto, "7"));
    }

    [TestMethod]
    public async Task Set_State_SavesToStateStore()
    {
        await new StateStoreService(_dapr.Object).Set(_dto);

        _dapr.Verify(d => d.SaveStateAsync(StateStoreService.StoreName, StateStoreService.Key, _dto,
            It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SetSharedState_State_SavesToSharedStore()
    {
        await new StateStoreService(_dapr.Object).SetSharedState(_dto);

        _dapr.Verify(d => d.SaveStateAsync(StateStoreService.SharedStoreName, StateStoreService.Key, _dto,
            It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Update_ETagAccepted_ReturnsTrue()
    {
        _dapr.Setup(d => d.TrySaveStateAsync(StateStoreService.StoreName, StateStoreService.Key, _dto, "1",
                It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        (await new StateStoreService(_dapr.Object).Update(new StateStoreEtagDto("1", _dto))).Should().BeTrue();
    }

    [TestMethod]
    public async Task Update_ETagRejected_ReturnsFalse()
    {
        _dapr.Setup(d => d.TrySaveStateAsync(StateStoreService.StoreName, StateStoreService.Key, _dto, "1",
                It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        (await new StateStoreService(_dapr.Object).Update(new StateStoreEtagDto("1", _dto))).Should().BeFalse();
    }

    [TestMethod]
    public async Task Delete_Always_DeletesKeyFromStateStore()
    {
        await new StateStoreService(_dapr.Object).Delete();

        _dapr.Verify(d => d.DeleteStateAsync(StateStoreService.StoreName, StateStoreService.Key,
            It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
