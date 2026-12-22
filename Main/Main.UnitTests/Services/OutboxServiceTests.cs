using System.Text.Json;
using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class OutboxServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();
    private readonly OutboxOrderDto _order = new("o1", "book", 2);
    private IReadOnlyList<StateTransactionRequest>? _ops;

    public OutboxServiceTests() =>
        _dapr.Setup(d => d.ExecuteStateTransactionAsync(OutboxService.StoreName, It.IsAny<IReadOnlyList<StateTransactionRequest>>(),
                It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .Callback<string, IReadOnlyList<StateTransactionRequest>, IReadOnlyDictionary<string, string>, CancellationToken>((_, ops, _, _) => _ops = ops)
            .Returns(Task.CompletedTask);

    [TestMethod]
    public async Task SaveOrder_Order_UpsertsOrderUnderItsId()
    {
        await new OutboxService(_dapr.Object).SaveOrder(_order);

        var op = _ops.Should().ContainSingle().Which;
        op.Key.Should().Be("o1");
        op.OperationType.Should().Be(StateOperationType.Upsert);
        JsonSerializer.Deserialize<OutboxOrderDto>(op.Value!).Should().Be(_order);
        op.Metadata.Should().Contain(OutboxService.ContentTypeKey, "application/json");
    }

    [TestMethod]
    public async Task SaveOrderWithProjection_Order_AddsProjectionForSameKey()
    {
        await new OutboxService(_dapr.Object).SaveOrderWithProjection(_order);

        _ops.Should().HaveCount(2);
        _ops!.Select(o => o.Key).Should().AllBe("o1");
        var projection = _ops!.Single(o => o.Metadata?.GetValueOrDefault(DaprOutboxMetadata.Projection) == DaprOutboxMetadata.ProjectionEnabled);
        JsonSerializer.Deserialize<JsonElement>(projection.Value!).GetProperty("Status").GetString().Should().Be("created");
        var state = _ops!.Single(o => o != projection);
        _ops!.Should().OnlyContain(o => o.Metadata!.GetValueOrDefault(OutboxService.ContentTypeKey) == "application/json");
        JsonSerializer.Deserialize<OutboxOrderDto>(state.Value!).Should().Be(_order);
    }

    [TestMethod]
    public async Task SaveOrderWithCloudEventOverrides_Order_SetsCloudEventMetadata()
    {
        await new OutboxService(_dapr.Object).SaveOrderWithCloudEventOverrides(_order);

        _ops.Should().ContainSingle().Which.Metadata.Should().Contain(new Dictionary<string, string>
        {
            [OutboxService.TypeKey] = "order.created",
            [OutboxService.SourceKey] = "main/outbox",
            [OutboxService.SubjectKey] = "o1",
            [OutboxService.ContentTypeKey] = "application/json"
        });
    }

    [TestMethod]
    public async Task GetOrder_Id_ReadsFromOutboxStore()
    {
        _dapr.Setup(d => d.GetStateAsync<OutboxOrderDto?>(OutboxService.StoreName, "o1",
                It.IsAny<ConsistencyMode?>(), It.IsAny<IReadOnlyDictionary<string, string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_order);

        (await new OutboxService(_dapr.Object).GetOrder("o1")).Should().Be(_order);
    }
}
