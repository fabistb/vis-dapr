using GrpcDaprClient = Dapr.Client.Autogen.Grpc.v1.Dapr.DaprClient;
using AwesomeAssertions;
using Dapr.AI.Conversation;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class ConversationServiceTests
{
    [TestMethod]
    public async Task Conversation_Prompt_ConcatenatesChoiceContents()
    {
        var client = new Mock<DaprConversationClient>(Mock.Of<GrpcDaprClient>(), new HttpClient(), (string?)null);
        client.Setup(c => c.ConverseAsync(It.IsAny<IReadOnlyList<ConversationInput>>(),
                It.IsAny<ConversationOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationResponse([new ConversationResponseResult([new ConversationResultChoice(null, 0, new ResultMessage("hello"))])], null));

        (await new ConversationService(client.Object).Conversation(new ConversationDto { Prompt = "hi" })).Should().Be("hello");
    }
}
