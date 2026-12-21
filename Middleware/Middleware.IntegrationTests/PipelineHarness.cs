using Dapr.Testcontainers.Common.Options;
using Dapr.Testcontainers.Harnesses;

namespace Middleware.IntegrationTests;

// Plain daprd harness that loads the production httpPipeline (configuration.yaml) and its components.
public sealed class PipelineHarness(string componentsDir, DaprRuntimeOptions options, DaprTestEnvironment environment)
    : BaseHarness(componentsDir, null, options, environment)
{
    protected override Task OnInitializeAsync(CancellationToken cancellationToken)
    {
        var source = Path.Combine(AppContext.BaseDirectory, "dapr");
        foreach (var file in Directory.GetFiles(Path.Combine(source, "components"), "*.yaml"))
            File.Copy(file, Path.Combine(ComponentsDirectory, Path.GetFileName(file)), overwrite: true);
        File.Copy(Path.Combine(source, "configuration.yaml"), Path.Combine(ComponentsDirectory, "configuration.yaml"), overwrite: true);

        // components dir is mounted at /components inside daprd
        DaprConfigFilePath = "/components/configuration.yaml";
        return Task.CompletedTask;
    }
}
