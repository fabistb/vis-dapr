using Dapr.Client;
using Dapr.Extensions.Configuration;

namespace Main.Infrastructure;

public static class WebApplicationBuilderExtension
{
    public static WebApplicationBuilder AddDaprSecretStore(this WebApplicationBuilder builder)
    {
        // The DI DaprClient comes from AddMainServices; the config source needs one before the container exists.
        if (!builder.Environment.IsDevelopment())
        {
            builder.Configuration.AddDaprSecretStore("secret-store", new DaprClientBuilder().Build());
        }

        return builder;
    }
}
