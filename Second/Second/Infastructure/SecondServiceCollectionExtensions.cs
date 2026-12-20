using Asp.Versioning;
using Second.Actors;
using Second.Services;

namespace Second.Infastructure;

public static class SecondServiceCollectionExtensions
{
    public static IServiceCollection AddSecondServices(this IServiceCollection services)
    {
        services.AddTransient<IActorFactory<IResiliencyActor>, ActorFactory<IResiliencyActor>>();
        services.AddTransient<IStateStoreService, StateStoreService>();

        services.AddDaprClient();
        services.AddControllers().AddDapr();

        services.AddActors(options =>
        {
            options.Actors.RegisterActor<ResiliencyActor>();
        });

        services.AddApiVersioning(v =>
        {
            v.ReportApiVersions = true;
            v.ApiVersionReader = new UrlSegmentApiVersionReader();
            v.DefaultApiVersion = new ApiVersion(1, 0);
        }).AddMvc();

        return services;
    }
}
