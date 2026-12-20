using Dapr.Client;
using Second.Models;

namespace Second.Services;

public class StateStoreService : IStateStoreService
{
    internal const string StoreName = "sharedstatestore";
    internal const string Key = "123456";
    
    private readonly DaprClient _daprClient;

    public StateStoreService(DaprClient daprClient)
    {
        _daprClient = daprClient;
    }
    
    public async Task<StateStoreDto> GetSharedState()
    {
        var result = await _daprClient.GetStateAsync<StateStoreDto>(StoreName, Key);

        return result;
    }
}