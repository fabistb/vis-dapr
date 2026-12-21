using Dapr.Jobs.Extensions;
using Main.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddDaprSecretStore();

// Add services to the container.
builder.Services.AddHttpClient();
builder.Services.AddMainServices();
builder.Services.AddHealthChecks();

// Configure the HTTP request pipeline
var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseCloudEvents();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapSubscribeHandler();
app.MapActorsHandlers();

app.MapDaprScheduledJobHandler((string jobName, ReadOnlyMemory<byte> jobPayload, ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    cancellationToken.ThrowIfCancellationRequested();
    logger.LogInformation("Receive trigger invocation for job '{JobName}'", jobName);
});

app.MapMethods("/servicebusqueue", new[] {"OPTIONS"}, () => "servicebusqueue input binding is available");

app.Run();
