using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class ConversationControllerTests
{
    [TestMethod]
    public async Task AskLLM_Prompt_ReturnsAnswer()
    {
        var dto = new ConversationDto { Prompt = "hi" };
        var service = new Mock<IConversationService>();
        service.Setup(s => s.Conversation(dto)).ReturnsAsync("hello");

        var result = await new ConversationController(service.Object).AskLLM(dto);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be("hello");
    }
}
