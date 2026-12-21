using AwesomeAssertions;
using Dapr.Actors;
using Dapr.Actors.Client;
using Main.Actors;
using Main.Infrastructure;
using Moq;

namespace Main.UnitTests.Infrastructure;

[TestClass]
public sealed class ActorFactoryTests
{
    [TestMethod]
    public void CreateActor_ActorId_CreatesProxyWithTypeNameWithoutInterfacePrefix()
    {
        var actor = Mock.Of<IMathActor>();
        var proxies = new Mock<IActorProxyFactory>();
        proxies.Setup(p => p.CreateActorProxy<IMathActor>(It.Is<ActorId>(i => i.GetId() == "x"), "MathActor", null))
            .Returns(actor);

        new ActorFactory<IMathActor>(proxies.Object).CreateActor("x").Should().BeSameAs(actor);
    }
}
