using Dapr.Client;

namespace Main.Services;

public class ConfigurationService : IConfigurationService
{
    internal const string StoreName = "configuration";
    internal static readonly string[] Keys = ["orderId1", "orderId2"];

    private readonly DaprClient _daprClient;

    public ConfigurationService(DaprClient daprClient)
    {
        _daprClient = daprClient;
    }
    
    public async Task<GetConfigurationResponse> Configuration()
    {
        var result = await _daprClient.GetConfiguration(StoreName, Keys);
        return result;
    }
}