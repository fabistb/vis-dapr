using System.Net;
using System.Net.Http.Json;
using Dapr.Client;
using Dapr.Testcontainers.Common;
using Dapr.Testcontainers.Common.Testing;
using Dapr.Testcontainers.Harnesses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Second.Controllers;
using Second.Infastructure;
using Second.Models;
using Second.Services;

[assembly: DoNotParallelize]

namespace Second.IntegrationTests;

// One daprd sidecar + app for the whole class: starting containers is slow.
[TestClass]
public sealed class SecondApiTests
{
    private const int RedisContainerPort = 6379;

    private static DaprTestEnvironment _environment = null!;
    private static DaprTestApplication _app = null!;
    private static IServiceScope _scope = null!;

    public TestContext TestContext { get; set; } = null!;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        var ct = context.CancellationToken;
        var componentsDir = TestDirectoryManager.CreateTestDirectory("second-components");

        _environment = await DaprTestEnvironment.CreateWithPooledNetworkAsync(needsActorState: true, cancellationToken: ct);
        await _environment.StartAsync(ct);

        var harness = new DaprHarnessBuilder(componentsDir).WithEnvironment(_environment).BuildActors();
        // StateStoreService reads from the store "sharedstatestore", which the harness does not create.
        await File.WriteAllTextAsync(Path.Combine(componentsDir, $"{StateStoreService.StoreName}.yaml"), $"""
            apiVersion: dapr.io/v1alpha1
            kind: Component
            metadata:
              name: {StateStoreService.StoreName}
            spec:
              type: state.redis
              version: v1
              metadata:
                - name: redisHost
                  value: {_environment.RedisContainer!.NetworkAlias}:{RedisContainerPort}
                - name: redisPassword
                  value: ""
                - name: keyPrefix
                  value: name
            """, ct);

        _app = await DaprHarnessBuilder.ForHarness(harness)
            .ConfigureServices(builder =>
            {
                builder.Services.AddSecondServices();
                // The entry assembly is the test project, so MVC must be told where the controllers live.
                builder.Services.AddControllers().AddApplicationPart(typeof(ResiliencyController).Assembly);
            })
            .ConfigureApp(app =>
            {
                app.MapControllers();
                app.MapActorsHandlers();
            })
            .BuildAndStartAsync();

        _scope = _app.CreateScope();
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        _scope?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
        if (_environment is not null) await _environment.DisposeAsync();
    }

    [TestMethod]
    public async Task ServiceInvocation_Message_ReturnsOk()
    {
        using var http = _app.CreateHttpClient();

        var response = await http.PostAsJsonAsync("api/v1/service-invocation", new ServiceInvocationDto("hi"), TestContext.CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task StateStore_SeededState_ReturnsState()
    {
        var expected = new StateStoreDto("Ada", "Lovelace", 36);
        var dapr = _scope.ServiceProvider.GetRequiredService<DaprClient>();
        await dapr.SaveStateAsync(StateStoreService.StoreName, StateStoreService.Key, expected, cancellationToken: TestContext.CancellationToken);
        using var http = _app.CreateHttpClient();

        var actual = await http.GetFromJsonAsync<StateStoreDto>("api/v1/state-store/shared-state-store", TestContext.CancellationToken);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public async Task Resiliency_RepeatedCalls_ActorRespondsOk()
    {
        using var http = _app.CreateHttpClient();

        // Whether or not state already exists, the first call is OK; the second always hits the "state exists" branch.
        for (var i = 0; i < 2; i++)
        {
            var response = await http.PostAsync("api/v1/resiliency", null, TestContext.CancellationToken);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
