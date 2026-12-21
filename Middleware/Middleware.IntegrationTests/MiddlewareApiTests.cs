using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Dapr.Testcontainers.Common;
using Dapr.Testcontainers.Common.Options;
using Dapr.Testcontainers.Common.Testing;
using Dapr.Testcontainers.Harnesses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Middleware.Controllers;
using Middleware.Infrastructure;

[assembly: DoNotParallelize]

namespace Middleware.IntegrationTests;

// One daprd sidecar + app for the whole class: starting containers is slow.
[TestClass]
public sealed class MiddlewareApiTests
{
    private const string AppId = "middleware";
    private const string InvokeUrl = $"v1.0/invoke/{AppId}/method/api/v1.0/middleware";
    private const string DaprRuntimeVersion = "1.19.1"; // keep in step with the Dapr.Testcontainers package version

    private static DaprTestEnvironment _environment = null!;
    private static DaprTestApplication _app = null!;
    private static HttpClient _http = null!;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        var ct = context.CancellationToken;
        var componentsDir = TestDirectoryManager.CreateTestDirectory("middleware-components");

        _environment = await DaprTestEnvironment.CreateWithPooledNetworkAsync(cancellationToken: ct);
        await _environment.StartAsync(ct);

        var harness = new PipelineHarness(componentsDir, new DaprRuntimeOptions(DaprRuntimeVersion).WithAppId(AppId), _environment);

        _app = await DaprHarnessBuilder.ForHarness(harness)
            .ConfigureServices(builder =>
            {
                builder.Services.AddMiddlewareServices();
                // The entry assembly is the test project, so MVC must be told where the controllers live.
                builder.Services.AddControllers().AddApplicationPart(typeof(MiddlewareController).Assembly);
            })
            .ConfigureApp(app => app.MapControllers())
            .BuildAndStartAsync();

        _http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{harness.DaprHttpPort}/") };
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        _http?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        if (_environment is not null) await _environment.DisposeAsync();
    }

    [TestMethod]
    public async Task Invoke_LowercaseBody_ReturnsUppercasedBody()
    {
        // ratelimit allows 1 req/s and the other test may have just used the slot
        await Task.Delay(TimeSpan.FromSeconds(1.1), TestContext.CancellationToken);

        using var response = await _http.PostAsync(InvokeUrl, new StringContent("""{"dapr":"dapr is awesome"}""", Encoding.UTF8, "application/json"), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        Assert.AreEqual("""{"DAPR":"DAPR IS AWESOME"}""", JsonSerializer.Serialize(JsonSerializer.Deserialize<JsonElement>(body)));
    }

    [TestMethod]
    public async Task Invoke_BurstOverLimit_Returns429()
    {
        var calls = Enumerable.Range(0, 10)
            .Select(_ => _http.PostAsync(InvokeUrl, new StringContent("{}", Encoding.UTF8, "application/json"), TestContext.CancellationToken));
        var responses = await Task.WhenAll(calls);
        var statuses = responses.Select(r => (int)r.StatusCode).ToList();
        foreach (var r in responses) r.Dispose();

        Assert.IsTrue(statuses.Contains((int)HttpStatusCode.TooManyRequests),
            $"Expected at least one 429, got: {string.Join(", ", statuses)}");
    }
}
