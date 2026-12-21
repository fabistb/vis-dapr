using AwesomeAssertions;
using Main.Controllers;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class LockControllerTests
{
    private readonly Mock<ILockService> _service = new();

    [TestMethod]
    public async Task LockResource_Always_LocksAndReturnsOk()
    {
        var result = await new LockController(_service.Object).LockResource();

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.LockResource(), Times.Once);
    }

    [TestMethod]
    public async Task UnlockResource_Always_UnlocksAndReturnsOk()
    {
        var result = await new LockController(_service.Object).UnlockResource();

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.UnlockResource(), Times.Once);
    }
}
