using Dapr.Client;

namespace Main.Services;

public class LockService : ILockService
{
    internal const string StoreName = "lockstore";
    internal const string ResourceId = "resource_1";
    internal const string Owner = "main";

    private readonly DaprClient _daprClient;
    private readonly ILogger<ILockService> _logger;

    public LockService(DaprClient daprClient, ILogger<ILockService> logger)
    {
        _daprClient = daprClient;
        _logger = logger;
    }
    
    public async Task LockResource()
    {
        var fileLock = await _daprClient.Lock(StoreName, ResourceId, Owner, 120);

        _logger.LogInformation("Lock acquired: {Success}", fileLock.Success);
    }

    public async Task UnlockResource()
    {
        var lockResponse = await _daprClient.Unlock(StoreName, ResourceId, Owner);
        
        _logger.LogInformation("lock status: {Status}", lockResponse.status);
    }
}