using Dapr.Client;
using Main.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class LockServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();

    [TestMethod]
    public async Task LockResource_Always_LocksResourceInLockStore()
    {
        _dapr.Setup(d => d.Lock(LockService.StoreName, LockService.ResourceId, LockService.Owner, 120, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TryLockResponse { Success = true });

        await new LockService(_dapr.Object, NullLogger<ILockService>.Instance).LockResource();

        _dapr.VerifyAll();
    }

    [TestMethod]
    public async Task UnlockResource_Always_UnlocksResourceInLockStore()
    {
        _dapr.Setup(d => d.Unlock(LockService.StoreName, LockService.ResourceId, LockService.Owner, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UnlockResponse(LockStatus.Success));

        await new LockService(_dapr.Object, NullLogger<ILockService>.Instance).UnlockResource();

        _dapr.VerifyAll();
    }
}
