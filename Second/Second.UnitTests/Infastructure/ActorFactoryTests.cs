using AwesomeAssertions;
using Dapr.Actors;
using Dapr.Actors.Client;
using Moq;
using Second.Actors;
using Second.Infastructure;

namespace Second.UnitTests.Infastructure;

[TestClass]
public sealed class ActorFactoryTests
{
    [TestMethod]
    public void CreateActor_ActorId_CreatesProxyWithTypeNameWithoutInterfacePrefix()
    {
        var actor = Mock.Of<IResiliencyActor>();
        var proxies = new Mock<IActorProxyFactory>();
        proxies.Setup(p => p.CreateActorProxy<IResiliencyActor>(It.Is<ActorId>(i => i.GetId() == "x"), "ResiliencyActor", null))
            .Returns(actor);

        new ActorFactory<IResiliencyActor>(proxies.Object).CreateActor("x").Should().BeSameAs(actor);
    }
}
