using AwesomeAssertions;
using Dapr.Actors;
using Dapr.Actors.Runtime;
using Main.Actors;
using Main.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Main.UnitTests.Actors;

[TestClass]
public sealed class MathActorTests
{
    private const string StateName = "statestore";
    private readonly Mock<IActorStateManager> _state = new();
    private readonly Mock<ActorTimerManager> _timers = new();
    private readonly MathActor _sut;

    public MathActorTests()
    {
        var host = ActorHost.CreateForTest<MathActor>(new ActorTestOptions { ActorId = new ActorId("mathactor"), TimerManager = _timers.Object });
        _sut = new MathActor(NullLogger<MathActor>.Instance, host, _state.Object);
    }

    private void GivenState(MathActorState? state) =>
        _state.Setup(s => s.TryGetStateAsync<MathActorState>(StateName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(state is null ? new ConditionalValue<MathActorState>(false, null!) : new ConditionalValue<MathActorState>(true, state));

    [TestMethod]
    public async Task SetActorState_State_StoresStateAndRegistersReminder()
    {
        var state = new MathActorState { CurrentValue = 1 };

        await _sut.SetActorState(state);

        _state.Verify(s => s.SetStateAsync(StateName, state, It.IsAny<CancellationToken>()), Times.Once);
        _timers.Verify(t => t.RegisterReminderAsync(It.Is<ActorReminder>(r => r.Name == "mathreminder")), Times.Once);
    }

    [TestMethod]
    public async Task Addition_StatePresent_AddsValue()
    {
        var state = new MathActorState { CurrentValue = 1 };
        GivenState(state);

        (await _sut.Addition(2)).Should().Be(3);
        state.LastOperation.Should().Be("addition");
    }

    [TestMethod]
    public async Task Addition_NoState_Throws()
    {
        GivenState(null);

        await Assert.ThrowsAsync<Exception>(() => _sut.Addition(2));
    }

    [TestMethod]
    public async Task Substraction_StatePresent_SubtractsValue()
    {
        var state = new MathActorState { CurrentValue = 5 };
        GivenState(state);

        (await _sut.Substraction(2)).Should().Be(3);
        state.LastOperation.Should().Be("substraction");
    }

    [TestMethod]
    public async Task Substraction_NoState_Throws()
    {
        GivenState(null);

        await Assert.ThrowsAsync<Exception>(() => _sut.Substraction(2));
    }

    [TestMethod]
    public async Task Get_Always_ReturnsStoredState()
    {
        var state = new MathActorState { CurrentValue = 9 };
        _state.Setup(s => s.GetStateAsync<MathActorState>(StateName, It.IsAny<CancellationToken>())).ReturnsAsync(state);

        (await _sut.Get()).Should().BeSameAs(state);
    }

    [TestMethod]
    public async Task ReceiveReminderAsync_StatePresent_SetsLastReminderCall()
    {
        var state = new MathActorState();
        GivenState(state);

        await _sut.ReceiveReminderAsync("mathreminder", [], TimeSpan.Zero, TimeSpan.Zero);

        state.LastReminderCall.Should().NotBeNull();
    }
}
