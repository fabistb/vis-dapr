using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Second.Actors;
using Second.Controllers;
using Second.Infastructure;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Second.UnitTests.Controllers;

[TestClass]
public sealed class ResiliencyControllerTests
{
    [TestMethod]
    public async Task ExhauseResource_Always_CallsActorAndReturnsOk()
    {
        var actor = new Mock<IResiliencyActor>();
        var factory = new Mock<IActorFactory<IResiliencyActor>>();
        factory.Setup(f => f.CreateActor("resiliency")).Returns(actor.Object);

        var result = await new ResiliencyController(factory.Object).ExhauseResource();

        result.Should().BeOfType<OkResult>();
        actor.Verify(a => a.SimulateExhaustedResource(), Times.Once);
    }
}
