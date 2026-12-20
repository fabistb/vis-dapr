using Dapr.Client;
using Dapr.Extensions.Configuration;

namespace Main.Infrastructure;

public static class WebApplicationBuilderExtension
{
    public static WebApplicationBuilder AddDaprClientAndSecretStore(this WebApplicationBuilder builder)
    {
        var client = new DaprClientBuilder().Build();
        builder.Services.AddSingleton(client);

        if (!builder.Environment.IsDevelopment())
        {
            builder.Configuration.AddDaprSecretStore("secret-store", client);
        }

        return builder;
    }
}
