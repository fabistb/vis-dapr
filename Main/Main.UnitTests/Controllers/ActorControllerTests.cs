using AwesomeAssertions;
using Main.Actors;
using Main.Controllers;
using Main.Infrastructure;
using Main.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class ActorControllerTests
{
    private readonly Mock<IMathActor> _actor = new();
    private readonly ActorController _sut;

    public ActorControllerTests()
    {
        var factory = new Mock<IActorFactory<IMathActor>>();
        factory.Setup(f => f.CreateActor("mathactor")).Returns(_actor.Object);
        _sut = new ActorController(factory.Object);
    }

    [TestMethod]
    public async Task SetActorState_State_SetsStateOnActorAndReturnsOk()
    {
        var state = new MathActorState { CurrentValue = 3 };

        var result = await _sut.SetActorState(state);

        result.Should().BeOfType<OkResult>();
        _actor.Verify(a => a.SetActorState(state), Times.Once);
    }

    [TestMethod]
    public async Task Addition_Value_ReturnsActorResult()
    {
        _actor.Setup(a => a.Addition(2)).ReturnsAsync(5);

        var result = await _sut.Addition(new MathOperationDto(2));

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(5);
    }

    [TestMethod]
    public async Task Substraction_Value_ReturnsActorResult()
    {
        _actor.Setup(a => a.Substraction(2)).ReturnsAsync(1);

        var result = await _sut.Substraction(new MathOperationDto(2));

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(1);
    }

    [TestMethod]
    public async Task ActorState_Always_ReturnsActorState()
    {
        var state = new MathActorState { CurrentValue = 7 };
        _actor.Setup(a => a.Get()).ReturnsAsync(state);

        var result = await _sut.ActorState();

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(state);
    }
}
