using AwesomeAssertions;
using Dapr.Actors;
using Dapr.Actors.Runtime;
using Moq;
using Second.Actors;
using Second.Models;

namespace Second.UnitTests.Actors;

[TestClass]
public sealed class ResiliencyActorTests
{
    private const string StateName = "actorstate";
    private readonly Mock<IActorStateManager> _state = new();
    private readonly Mock<ActorTimerManager> _timers = new();
    private readonly ResiliencyActor _sut;

    public ResiliencyActorTests()
    {
        var host = ActorHost.CreateForTest<ResiliencyActor>(new ActorTestOptions { ActorId = new ActorId("resiliency"), TimerManager = _timers.Object });
        _sut = new ResiliencyActor(host, _state.Object);
    }

    [TestMethod]
    public async Task SimulateExhaustedResource_NoState_CreatesStateAndSaves()
    {
        _state.Setup(s => s.TryGetStateAsync<ResiliencyState>(StateName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalValue<ResiliencyState>(false, null!));

        await _sut.SimulateExhaustedResource();

        _state.Verify(s => s.SetStateAsync(StateName, It.Is<ResiliencyState>(r => r.CallCount == 0), It.IsAny<CancellationToken>()), Times.Once);
        _state.Verify(s => s.SaveStateAsync(It.IsAny<CancellationToken>()), Times.Once);
        _timers.Verify(t => t.RegisterReminderAsync(It.Is<ActorReminder>(r => r.Name == "ResiliencyActor")), Times.Once);
    }

    [TestMethod]
    public async Task SimulateExhaustedResource_BelowLimit_Increments()
    {
        var existing = new ResiliencyState { CallCount = 5 };
        _state.Setup(s => s.TryGetStateAsync<ResiliencyState>(StateName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalValue<ResiliencyState>(true, existing));

        await _sut.SimulateExhaustedResource();

        existing.CallCount.Should().Be(6);
        _state.Verify(s => s.SetStateAsync(StateName, It.Is<ResiliencyState>(r => r.CallCount == 6), It.IsAny<CancellationToken>()), Times.Once);
        _state.Verify(s => s.SaveStateAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task SimulateExhaustedResource_LimitReached_Throws()
    {
        _state.Setup(s => s.TryGetStateAsync<ResiliencyState>(StateName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConditionalValue<ResiliencyState>(true, new ResiliencyState { CallCount = 199 }));

        await Assert.ThrowsAsync<SystemException>(() => _sut.SimulateExhaustedResource());
    }

    [TestMethod]
    public async Task ReceiveReminderAsync_Always_RemovesAndSavesState()
    {
        await _sut.ReceiveReminderAsync("ResiliencyActor", [], TimeSpan.Zero, TimeSpan.Zero);

        _state.Verify(s => s.RemoveStateAsync(StateName, It.IsAny<CancellationToken>()), Times.Once);
        _state.Verify(s => s.SaveStateAsync(It.IsAny<CancellationToken>()), Times.Once);
        _timers.Verify(t => t.UnregisterReminderAsync(It.IsAny<ActorReminderToken>()), Times.Once);
    }
}
