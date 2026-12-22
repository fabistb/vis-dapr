using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dapr.AI.Conversation.Extensions;
using Dapr.Client;
using Dapr.Jobs.Extensions;
using Dapr.Messaging.PublishSubscribe;
using Dapr.Messaging.PublishSubscribe.Extensions;
using Dapr.Testcontainers.Common;
using Dapr.Testcontainers.Common.Testing;
using Dapr.Testcontainers.Harnesses;
using Main.Controllers;
using Main.Infrastructure;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

[assembly: DoNotParallelize]

namespace Main.IntegrationTests;

// One daprd sidecar + app for the whole class: starting containers is slow.
[TestClass]
public sealed class MainApiTests
{
    private const int RedisContainerPort = 6379;

    private static readonly System.Collections.Concurrent.ConcurrentQueue<TopicMessage> _outboxMessages = new();
    private static IAsyncDisposable _outboxSubscription = null!;
    private const string OutboxTestPubSub = "outboxtestbus";
    private static DaprTestEnvironment _environment = null!;
    private static DaprTestApplication _app = null!;
    private static IServiceScope _scope = null!;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        var ct = context.CancellationToken;
        var componentsDir = TestDirectoryManager.CreateTestDirectory("main-components");

        _environment = await DaprTestEnvironment.CreateWithPooledNetworkAsync(needsActorState: true, cancellationToken: ct);
        await _environment.StartAsync(ct);

        var harness = new DaprHarnessBuilder(componentsDir).WithEnvironment(_environment).BuildActors();
        var redisHost = $"{_environment.RedisContainer!.NetworkAlias}:{RedisContainerPort}";

        // Same names/types as Main/Main/components, pointed at the test Redis. The harness only provides its own actor store.
        await WriteComponent(componentsDir, StateStoreService.SharedStoreName, "state.redis", redisHost, [("keyPrefix", "name")], ct);
        await WriteComponent(componentsDir, OutboxService.StoreName, "state.redis", redisHost,
            [("keyPrefix", "name"), ("outboxPublishPubsub", OutboxTestPubSub), ("outboxPublishTopic", OutboxService.TopicName)], ct);
        await WriteComponent(componentsDir, PubSubService.PubSubName, "pubsub.redis", redisHost, ct: ct);
        // Test-only bus: on messagebus the app's own [Topic] subscription would compete with the test subscriber for each message.
        await WriteComponent(componentsDir, OutboxTestPubSub, "pubsub.redis", redisHost, ct: ct);
        await WriteComponent(componentsDir, LockService.StoreName, "lock.redis", redisHost, ct: ct);
        await WriteComponent(componentsDir, ConfigurationService.StoreName, "configuration.redis", redisHost, ct: ct);
        await WriteComponent(componentsDir, ConversationService.ComponentName, "conversation.echo", redisHost: null, ct: ct);

        _app = await DaprHarnessBuilder.ForHarness(harness)
            .ConfigureServices(builder =>
            {
                builder.Services.AddMainServices();
                // Jobs/Conversation/PubSub clients fall back to localhost:50001 here; registered after AddMainServices so the sidecar endpoint wins.
                var grpcEndpoint = builder.Configuration["DAPR_GRPC_ENDPOINT"]!;
                builder.Services.AddDaprJobsClient((_, b) => b.UseGrpcEndpoint(grpcEndpoint));
                builder.Services.AddDaprConversationClient((_, b) => b.UseGrpcEndpoint(grpcEndpoint));
                builder.Services.AddDaprPubSubClient((_, b) => b.UseGrpcEndpoint(grpcEndpoint));
                // The entry assembly is the test project, so MVC must be told where the controllers live.
                builder.Services.AddControllers().AddApplicationPart(typeof(StateStoreController).Assembly);
            })
            .ConfigureApp(app =>
            {
                app.MapControllers();
                app.MapActorsHandlers();
            })
            .BuildAndStartAsync();

        _scope = _app.CreateScope();
        _outboxSubscription = await _scope.ServiceProvider.GetRequiredService<DaprPublishSubscribeClient>().SubscribeAsync(
            OutboxTestPubSub, OutboxService.TopicName,
            new DaprSubscriptionOptions(new MessageHandlingPolicy(TimeSpan.FromSeconds(30), TopicResponseAction.Retry)),
            (message, _) =>
            {
                _outboxMessages.Enqueue(message);
                return Task.FromResult(TopicResponseAction.Success);
            },
            ct);
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_outboxSubscription is not null) await _outboxSubscription.DisposeAsync();
        _scope?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        if (_environment is not null) await _environment.DisposeAsync();
    }

    private static Task WriteComponent(string dir, string name, string type, string? redisHost, (string Name, string Value)[]? extra = null, CancellationToken ct = default)
    {
        // Each line carries its own indent: "metadata:" sits under spec (2), list items at 4, values at 6.
        var metadata = redisHost is null ? "" : string.Join("\n",
            "  metadata:",
            "    - name: redisHost",
            $"      value: {redisHost}",
            "    - name: redisPassword",
            "      value: \"\"")
            + string.Concat((extra ?? []).Select(e => $"\n    - name: {e.Name}\n      value: {e.Value}"));
        return File.WriteAllTextAsync(Path.Combine(dir, $"{name}.yaml"), $"""
            apiVersion: dapr.io/v1alpha1
            kind: Component
            metadata:
              name: {name}
            spec:
              type: {type}
              version: v1
            {metadata}
            """, ct);
    }

    private HttpClient Http => _app.CreateHttpClient();

    [TestMethod]
    public async Task StateStore_SetThenGet_ReturnsState()
    {
        var expected = new StateStoreDto("Ada", "Lovelace", 36);
        using var http = Http;

        var set = await http.PutAsJsonAsync("api/v1/state-store", expected, TestContext.CancellationToken);
        var actual = await http.GetFromJsonAsync<StateStoreDto>("api/v1/state-store", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, set.StatusCode);
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public async Task StateStore_UpdateWithCurrentETag_Succeeds()
    {
        using var http = Http;
        await http.PutAsJsonAsync("api/v1/state-store", new StateStoreDto("Ada", "Lovelace", 36), TestContext.CancellationToken);
        var etag = await GetETag(http);

        var response = await http.PostAsJsonAsync("api/v1/state-store", new StateStoreEtagDto(etag, new StateStoreDto("Grace", "Hopper", 85)), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("Grace", (await http.GetFromJsonAsync<StateStoreDto>("api/v1/state-store", TestContext.CancellationToken))!.FirstName);
    }

    [TestMethod]
    public async Task StateStore_UpdateWithStaleETag_ReturnsBadRequest()
    {
        using var http = Http;
        await http.PutAsJsonAsync("api/v1/state-store", new StateStoreDto("Ada", "Lovelace", 36), TestContext.CancellationToken);
        var stale = await GetETag(http);
        await http.PutAsJsonAsync("api/v1/state-store", new StateStoreDto("Grace", "Hopper", 85), TestContext.CancellationToken);

        var response = await http.PostAsJsonAsync("api/v1/state-store", new StateStoreEtagDto(stale, new StateStoreDto("X", "Y", 1)), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task StateStore_Delete_RemovesState()
    {
        using var http = Http;
        await http.PutAsJsonAsync("api/v1/state-store", new StateStoreDto("Ada", "Lovelace", 36), TestContext.CancellationToken);

        var delete = await http.DeleteAsync("api/v1/state-store", TestContext.CancellationToken);
        var after = await http.GetStringAsync("api/v1/state-store", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, delete.StatusCode);
        Assert.IsTrue(string.IsNullOrEmpty(after) || after == "null", after);
    }

    [TestMethod]
    public async Task StateStore_SetSharedState_WritesToSharedStore()
    {
        var expected = new StateStoreDto("Ada", "Lovelace", 36);
        using var http = Http;

        var response = await http.PostAsJsonAsync("api/v1/state-store/set-shared-state", expected, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        // shortcut: reads via the same sidecar, so keyPrefix: name is applied on both sides and not proven; inspect the raw redis key to prove it.
        var dapr = _scope.ServiceProvider.GetRequiredService<DaprClient>();
        var actual = await dapr.GetStateAsync<StateStoreDto>(StateStoreService.SharedStoreName, StateStoreService.Key, cancellationToken: TestContext.CancellationToken);
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public async Task PubSub_Publish_ReturnsOk()
    {
        using var http = Http;

        var response = await http.PostAsJsonAsync("api/v1.0/pub-sub/pub-sub-send", new PubSubMessageDto(null, "hi"), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Outbox_SaveThenGet_ReturnsOrder()
    {
        var expected = new OutboxOrderDto("it-order-1", "book", 2);
        using var http = Http;

        var save = await http.PostAsJsonAsync("api/v1.0/outbox", expected, TestContext.CancellationToken);
        Assert.AreEqual(HttpStatusCode.OK, save.StatusCode, await save.Content.ReadAsStringAsync(TestContext.CancellationToken));
        var actual = await http.GetFromJsonAsync<OutboxOrderDto>("api/v1.0/outbox/it-order-1", TestContext.CancellationToken);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public async Task Outbox_Save_PublishesFullOrderAsJson()
    {
        using var http = Http;

        var save = await http.PostAsJsonAsync("api/v1.0/outbox", new OutboxOrderDto("it-order-plain", "book", 2), TestContext.CancellationToken);
        var message = await AwaitOutboxMessage("it-order-plain");

        Assert.AreEqual(HttpStatusCode.OK, save.StatusCode);
        Assert.AreEqual("application/json", message.DataContentType);
        // Dapr hands the state bytes over as a JSON string, so the order is JSON inside a JSON string.
        var order = JsonSerializer.Deserialize<OutboxOrderDto>(JsonSerializer.Deserialize<string>(message.Data.Span)!);
        Assert.AreEqual(new OutboxOrderDto("it-order-plain", "book", 2), order);
    }

    [TestMethod]
    public async Task Outbox_SaveWithProjection_PublishesProjection()
    {
        using var http = Http;

        var save = await http.PostAsJsonAsync("api/v1.0/outbox/projection", new OutboxOrderDto("it-order-projection", "book", 2), TestContext.CancellationToken);
        var message = await AwaitOutboxMessage("it-order-projection");
        var payload = Encoding.UTF8.GetString(message.Data.Span);

        Assert.AreEqual(HttpStatusCode.OK, save.StatusCode);
        Assert.AreEqual("application/json", message.DataContentType);
        StringAssert.Contains(payload, "created");
        Assert.IsFalse(payload.Contains("book"), payload);
    }

    [TestMethod]
    public async Task Outbox_SaveWithCloudEventOverrides_PublishesOverrides()
    {
        using var http = Http;

        var save = await http.PostAsJsonAsync("api/v1.0/outbox/cloudevent", new OutboxOrderDto("it-order-cloudevent", "book", 2), TestContext.CancellationToken);
        var message = await AwaitOutboxMessage("it-order-cloudevent");

        Assert.AreEqual(HttpStatusCode.OK, save.StatusCode);
        Assert.AreEqual("order.created", message.Type);
        Assert.AreEqual("main/outbox", message.Source);
        Assert.AreEqual("application/json", message.DataContentType);
        Assert.AreEqual("\"it-order-cloudevent\"", message.Extensions["subject"]?.ToString()); // extension values arrive JSON-encoded
    }

    // One subscription for the whole class: later per-test subscriptions on the same topic did not receive messages.
    // Tests share the topic, so each one picks its own message by order id.
    private async Task<TopicMessage> AwaitOutboxMessage(string orderId)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        while (true)
        {
            var match = _outboxMessages.FirstOrDefault(m => Encoding.UTF8.GetString(m.Data.Span).Contains(orderId));
            if (match is not null) return match;
            await Task.Delay(100, timeout.Token);
        }
    }

    [TestMethod]
    public async Task Lock_LockThenUnlock_ReturnsOk()
    {
        using var http = Http;

        var locked = await http.PostAsync("api/v1/lock/lock", null, TestContext.CancellationToken);
        var unlocked = await http.PostAsync("api/v1/lock/unlock", null, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, locked.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, unlocked.StatusCode);
    }

    [TestMethod]
    public async Task Jobs_ScheduleGetDelete_RoundTrips()
    {
        using var http = Http;

        var schedule = await http.PostAsJsonAsync("api/v1/jobs/schedule", new JobsDto { JobName = "it-job" }, TestContext.CancellationToken);
        var get = await http.GetAsync("api/v1/jobs/it-job", TestContext.CancellationToken);
        var delete = await http.DeleteAsync("api/v1/jobs/it-job", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, schedule.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, get.StatusCode);
        StringAssert.Contains(await get.Content.ReadAsStringAsync(TestContext.CancellationToken), "it-job");
        Assert.AreEqual(HttpStatusCode.OK, delete.StatusCode);
    }

    [TestMethod]
    public async Task Configuration_Get_ReturnsOk()
    {
        using var http = Http;

        var response = await http.GetAsync("api/v1/configuration", TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Conversation_Prompt_EchoesPrompt()
    {
        using var http = Http;

        var response = await http.PostAsJsonAsync("api/v1/conversation/ask-llm", new ConversationDto { Prompt = "ping" }, TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        StringAssert.Contains(await response.Content.ReadAsStringAsync(TestContext.CancellationToken), "ping");
    }

    [TestMethod]
    public async Task Actor_SetThenAdd_ReturnsSum()
    {
        using var http = Http;
        await http.PostAsJsonAsync("api/v1/actor/set", new MathActorState { CurrentValue = 1 }, TestContext.CancellationToken);

        var response = await http.PostAsJsonAsync("api/v1/actor/addition", new MathOperationDto(2), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(3, await response.Content.ReadFromJsonAsync<int>(TestContext.CancellationToken));
    }

    private async Task<string> GetETag(HttpClient http)
    {
        var json = await http.GetFromJsonAsync<System.Text.Json.JsonElement>("api/v1/state-store/etag", TestContext.CancellationToken);
        return json.GetProperty("eTag").GetString()!;
    }
}
