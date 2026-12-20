using System.Text.Json;
using AwesomeAssertions;
using Dapr.Client;
using Moq;
using Workflow.Models;
using Workflow.Services;

namespace Workflow.UnitTests.Services;

[TestClass]
public sealed class StateStoreInventoryTests
{
    // Fake state store: keeps the document as JSON (like Redis) with a version number as ETag.
    private string? _json;
    private int _version;
    private int _conflictsToSimulate;
    private readonly Mock<DaprClient> _dapr = new();
    private readonly StateStoreInventory _sut;

    public StateStoreInventoryTests()
    {
        _dapr.Setup(d => d.GetStateAndETagAsync<StateStoreInventory.State>(
                StateStoreInventory.StoreName, StateStoreInventory.Key, It.IsAny<ConsistencyMode?>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => (_json is null ? null! : JsonSerializer.Deserialize<StateStoreInventory.State>(_json)!,
                _json is null ? "" : _version.ToString()));
        _dapr.Setup(d => d.TrySaveStateAsync(
                StateStoreInventory.StoreName, StateStoreInventory.Key, It.IsAny<StateStoreInventory.State>(), It.IsAny<string>(),
                It.IsAny<StateOptions>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string _, StateStoreInventory.State state, string etag, StateOptions _,
                IReadOnlyDictionary<string, string> _, CancellationToken _) =>
            {
                if (_conflictsToSimulate-- > 0) { _version++; return false; } // another writer won
                if (etag != (_json is null ? "" : _version.ToString())) return false;
                _json = JsonSerializer.Serialize(state);
                _version++;
                return true;
            });
        _sut = new StateStoreInventory(_dapr.Object);
    }

    [TestMethod]
    public async Task TryReserve_AllInStock_ReducesStock()
    {
        (await _sut.TryReserveAsync("o", [new("gizmo", 5)])).Should().BeTrue();

        (await _sut.IsAvailableAsync("gizmo", 1)).Should().BeFalse();
    }

    [TestMethod]
    public async Task TryReserve_OneItemShort_ReservesNothing()
    {
        (await _sut.TryReserveAsync("o", [new("widget", 10), new("sold-out", 1)])).Should().BeFalse();

        (await _sut.IsAvailableAsync("widget", 100)).Should().BeTrue(); // untouched
    }

    [TestMethod]
    public async Task TryReserve_SameProductTwice_ChecksCombinedQuantity()
    {
        (await _sut.TryReserveAsync("o", [new("gizmo", 3), new("gizmo", 3)])).Should().BeFalse();

        (await _sut.IsAvailableAsync("gizmo", 5)).Should().BeTrue(); // untouched
    }

    [TestMethod]
    public async Task Release_AfterReserve_RestoresStock()
    {
        await _sut.TryReserveAsync("o", [new("gizmo", 5)]);

        await _sut.ReleaseAsync("o");

        (await _sut.IsAvailableAsync("gizmo", 5)).Should().BeTrue();
    }

    [TestMethod]
    public async Task TryReserve_SameOrderTwice_DeductsOnce()
    {
        (await _sut.TryReserveAsync("o", [new("gizmo", 2)])).Should().BeTrue();
        (await _sut.TryReserveAsync("o", [new("gizmo", 2)])).Should().BeTrue();

        (await _sut.IsAvailableAsync("gizmo", 3)).Should().BeTrue();
        (await _sut.IsAvailableAsync("gizmo", 4)).Should().BeFalse();
    }

    [TestMethod]
    public async Task Release_Twice_RestoresOnce()
    {
        await _sut.TryReserveAsync("o", [new("gizmo", 2)]);
        await _sut.ReleaseAsync("o");
        await _sut.ReleaseAsync("o");

        (await _sut.IsAvailableAsync("gizmo", 5)).Should().BeTrue();
        (await _sut.IsAvailableAsync("gizmo", 6)).Should().BeFalse();
    }

    [TestMethod]
    public async Task Release_UnknownOrder_DoesNotWrite()
    {
        await _sut.ReleaseAsync("unknown");

        _json.Should().BeNull();
    }

    [TestMethod]
    public async Task Reservation_SurvivesNewInstance()
    {
        await _sut.TryReserveAsync("o", [new("gizmo", 5)]);

        var restarted = new StateStoreInventory(_dapr.Object);

        (await restarted.IsAvailableAsync("gizmo", 1)).Should().BeFalse();
        await restarted.ReleaseAsync("o");
        (await restarted.IsAvailableAsync("gizmo", 5)).Should().BeTrue();
        (await restarted.IsAvailableAsync("gizmo", 6)).Should().BeFalse();
    }

    [TestMethod]
    public async Task TryReserve_EtagConflict_RetriesAndDeductsOnce()
    {
        _conflictsToSimulate = 2;

        (await _sut.TryReserveAsync("o", [new("gizmo", 2)])).Should().BeTrue();

        (await _sut.IsAvailableAsync("gizmo", 3)).Should().BeTrue();
        (await _sut.IsAvailableAsync("gizmo", 4)).Should().BeFalse();
    }

    [TestMethod]
    public async Task TryReserve_PermanentConflict_Throws()
    {
        _conflictsToSimulate = int.MaxValue;

        var act = () => _sut.TryReserveAsync("o", [new("gizmo", 2)]);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [TestMethod]
    public void GetUnitPrice_UnknownProduct_ReturnsNull() =>
        _sut.GetUnitPrice("nope").Should().BeNull();
}
