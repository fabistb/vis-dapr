using Asp.Versioning;
using Dapr.AI.Conversation.Extensions;
using Dapr.Client;
using Dapr.Jobs.Extensions;
using Dapr.Messaging.PublishSubscribe.Extensions;
using Main.Actors;
using Main.Services;

namespace Main.Infrastructure;

public static class MainServiceCollectionExtensions
{
    public static IServiceCollection AddMainServices(this IServiceCollection services)
    {
        services.AddControllers().AddDapr();

        services.AddTransient<IActorFactory<IMathActor>, ActorFactory<IMathActor>>();

        services.AddTransient<IPubSubService, PubSubService>();
        services.AddTransient<IStateStoreService, StateStoreService>();
        services.AddTransient<IOutboxService, OutboxService>();
        services.AddTransient<ISecretStoreService, SecretStoreService>();
        services.AddTransient<IBlobStorageService, BlobStorageService>();
        services.AddTransient<IServiceBusQueueService, ServiceBusQueueService>();
        services.AddTransient<IConfigurationService, ConfigurationService>();
        services.AddTransient<ILockService, LockService>();
        services.AddTransient<ICryptographyService, CryptographyService>();
        services.AddTransient<IConversationService, ConversationService>();
        services.AddTransient<IJobsService, JobsService>();
        services.AddSingleton<IStreamingSubscriptionService, StreamingSubscriptionService>();

        // Service invocation goes through the Dapr invoke handler (app-id as host name).
        services.AddHttpClient<IServiceInvocationService, ServiceInvocationService>()
            .ConfigurePrimaryHttpMessageHandler(CreateInvokeHandler);
        services.AddHttpClient<IResiliencyService, ResiliencyService>()
            .ConfigurePrimaryHttpMessageHandler(CreateInvokeHandler);

        services.AddDaprClient();
        services.AddDaprConversationClient();
        services.AddDaprJobsClient();
        services.AddDaprPubSubClient();

        services.AddActors(options =>
        {
            options.Actors.RegisterActor<MathActor>();
        });

        services.AddApiVersioning(v =>
        {
            v.ReportApiVersions = true;
            v.AssumeDefaultVersionWhenUnspecified = true;
            v.ApiVersionReader = new UrlSegmentApiVersionReader();
            v.DefaultApiVersion = new ApiVersion(1, 0);
        }).AddMvc();

        return services;
    }

    private static HttpMessageHandler CreateInvokeHandler() =>
        new InvocationHandler { InnerHandler = new HttpClientHandler() };
}
