using Asp.Versioning;

namespace Middleware.Infrastructure;

public static class MiddlewareServiceCollectionExtensions
{
    public static IServiceCollection AddMiddlewareServices(this IServiceCollection services)
    {
        services.AddControllers().AddDapr();
        services.AddHealthChecks();

        services.AddApiVersioning(v =>
        {
            v.ReportApiVersions = true;
            v.ApiVersionReader = new UrlSegmentApiVersionReader();
            v.DefaultApiVersion = new ApiVersion(1, 0);
        }).AddMvc();

        return services;
    }
}
