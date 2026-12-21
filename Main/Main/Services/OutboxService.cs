using System.Text.Json;
using Dapr.Client;
using Main.Models;

namespace Main.Services;

public class OutboxService(DaprClient daprClient) : IOutboxService
{
    internal const string StoreName = "outboxstatestore";
    internal const string TopicName = "outbox-orders";

    // Without it Dapr publishes the outbox event as text/plain and the JSON subscriber endpoint would answer 415.
    // daprd copies state-op metadata verbatim onto the CloudEvent, so keys are plain attribute names;
    // the SDK's DaprOutboxMetadata.CloudEvent* ("cloudevent.*") keys only land as unused extension attributes.
    internal const string ContentTypeKey = "datacontenttype";
    internal const string TypeKey = "type";
    internal const string SourceKey = "source";
    internal const string SubjectKey = "subject";
    private static readonly Dictionary<string, string> Json = new() { [ContentTypeKey] = "application/json" };

    // Saved state is also published to TopicName in the same transaction.
    public Task SaveOrder(OutboxOrderDto order) =>
        daprClient.ExecuteStateTransactionAsync(StoreName,
            new OutboxTransactionBuilder().Upsert(order.Id, JsonSerializer.SerializeToUtf8Bytes(order), metadata: Json).Build());

    // State keeps the full order, the published event only carries the projection.
    public Task SaveOrderWithProjection(OutboxOrderDto order) =>
        daprClient.ExecuteStateTransactionAsync(StoreName,
            new OutboxTransactionBuilder().UpsertWithProjection(
                order.Id,
                JsonSerializer.SerializeToUtf8Bytes(order),
                JsonSerializer.SerializeToUtf8Bytes(new { order.Id, Status = "created" }),
                stateMetadata: Json,
                projectionMetadata: Json).Build());

    // Overrides must sit on the state op: daprd reads CloudEvent attributes from it, not from a projection op.
    public Task SaveOrderWithCloudEventOverrides(OutboxOrderDto order) =>
        daprClient.ExecuteStateTransactionAsync(StoreName,
            new OutboxTransactionBuilder().Upsert(
                order.Id,
                JsonSerializer.SerializeToUtf8Bytes(order),
                metadata: new Dictionary<string, string>(Json)
                {
                    [TypeKey] = "order.created",
                    [SourceKey] = "main/outbox",
                    [SubjectKey] = order.Id
                }).Build());

    public Task<OutboxOrderDto?> GetOrder(string id) =>
        daprClient.GetStateAsync<OutboxOrderDto?>(StoreName, id);
}
