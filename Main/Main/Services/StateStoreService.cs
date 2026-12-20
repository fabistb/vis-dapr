using Dapr.Client;
using Main.Models;

namespace Main.Services;

public class StateStoreService : IStateStoreService
{
    internal const string StoreName = "statestore";
    internal const string SharedStoreName = "sharedstatestore";
    internal const string Key = "123456";
    
    private readonly DaprClient _daprClient;

    public StateStoreService(DaprClient daprClient)
    {
        _daprClient = daprClient;
    }
    
    public async Task<StateStoreDto> Get()
    {
        return await _daprClient.GetStateAsync<StateStoreDto>(StoreName, Key);
    }

    public async Task<(StateStoreDto, string)> GetEtag()
    {
        return await _daprClient.GetStateAndETagAsync<StateStoreDto>(StoreName, Key);
    }

    public async Task Set(StateStoreDto state)
    {
        await _daprClient.SaveStateAsync(StoreName, Key, state);
    }

    public async Task<bool> Update(StateStoreEtagDto request)
    {
        var response = await _daprClient.TrySaveStateAsync(StoreName, Key, request.StateStore, request.ETag);
        return response;
    }

    public async Task Delete()
    {
        await _daprClient.DeleteStateAsync(StoreName, Key);
    }

    public async Task SetSharedState(StateStoreDto state)
    {
        await _daprClient.SaveStateAsync(SharedStoreName, Key, state);
    }
}