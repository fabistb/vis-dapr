using Asp.Versioning;
using Dapr.AI.Conversation.Extensions;
using Dapr.Jobs.Extensions;
using Dapr.Messaging.PublishSubscribe.Extensions;
using Main.Actors;
using Main.Infrastructure;
using Main.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddDaprClientAndSecretStore();

// Add services to the container.
builder.Services.AddHttpClient();
builder.Services.AddControllers().AddDapr();
builder.Services.AddHealthChecks();

builder.Services.AddTransient<IActorFactory<IMathActor>, ActorFactory<IMathActor>>();

builder.Services.AddTransient<IPubSubService, PubSubService>();
builder.Services.AddTransient<IStateStoreService, StateStoreService>();
builder.Services.AddTransient<ISecretStoreService, SecretStoreService>();
builder.Services.AddTransient<IServiceInvocationService, ServiceInvocationService>();
builder.Services.AddTransient<IBlobStorageService, BlobStorageService>();
builder.Services.AddTransient<IServiceBusQueueService, ServiceBusQueueService>();
builder.Services.AddTransient<IConfigurationService, ConfigurationService>();
builder.Services.AddTransient<ILockService, LockService>();
builder.Services.AddTransient<IResiliencyService, ResiliencyService>();
builder.Services.AddTransient<ICryptographyService, CryptographyService>();
builder.Services.AddTransient<IConversationService, ConversationService>();
builder.Services.AddTransient<IJobsService, JobsService>();
builder.Services.AddSingleton<IStreamingSubscriptionService, StreamingSubscriptionService>();

builder.Services.AddDaprConversationClient();
builder.Services.AddDaprJobsClient();
builder.Services.AddDaprPubSubClient();

builder.Services.AddActors(options =>
{
    options.Actors.RegisterActor<MathActor>();
});

builder.Services.AddApiVersioning(v =>
{
    v.ReportApiVersions = true;
    v.AssumeDefaultVersionWhenUnspecified = true;
    v.ApiVersionReader = new UrlSegmentApiVersionReader();
    v.DefaultApiVersion = new ApiVersion(1, 0);
}).AddMvc();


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
