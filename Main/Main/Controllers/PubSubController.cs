using Asp.Versioning;
using Dapr;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers;

[ApiController]
[ApiVersion("1.0")]
// Literal route: Dapr's MapSubscribe handler (Dapr.AspNetCore) throws on parameterized route segments like {v:apiVersion}.
[Route("api/v1.0/pub-sub")]
public class PubSubController : ControllerBase
{
    private readonly IPubSubService _pubSubService;
    private readonly ILogger<PubSubController> _logger;

    public PubSubController(IPubSubService pubSubService, ILogger<PubSubController> logger)
    {
        _pubSubService = pubSubService;
        _logger = logger;
    }

    [HttpPost("pub-sub-send")]
    public async Task<IActionResult> PublishMessage([FromBody] PubSubMessageDto message)
    {
        await _pubSubService.PublishMessage("pub-sub-receive", message.Message);
        return Ok();
    }
    
    [Topic(PubSubService.PubSubName, "pub-sub-receive")]
    [HttpPost("pub-sub-receive")]
    public IActionResult ReceiveMessage([FromBody] PubSubMessageDto messageDto)
    {
        _logger.LogInformation("PubSub message: {Message}", messageDto.Message);
        return Ok();
    }
    
    [HttpPost("pub-sub-filter")]
    public async Task<IActionResult> PublishMessageFilter([FromBody] PubSubMessageDto message)
    {
        await _pubSubService.PublishMessage("pub-sub-filter", message.Message, message.Version);
        return Ok();
    }
    
    [Topic(PubSubService.PubSubName, "pub-sub-filter", "event.data.version ==\"1\"", 1)]
    [HttpPost("version-1")]
    public IActionResult ReceiveMessageVersion1([FromBody] PubSubMessageDto messageDto)
    {
        _logger.LogInformation("PubSub filter message: {Message}", messageDto.Message);
        return Ok();
    }
    
    [Topic(PubSubService.PubSubName, "pub-sub-filter", "event.data.version ==\"2\"", 2)]
    [HttpPost("version-2")]
    public IActionResult ReceiveMessageVersion2([FromBody] PubSubMessageDto messageDto)
    {
        _logger.LogInformation("PubSub filter message: {Message}", messageDto.Message);
        return Ok();
    }

    [Topic(PubSubService.PubSubName, "active-messages", "deadletter-messages", false)]
    [HttpPost("active-message-subscription")]
    public IActionResult ReceiveActiveMessage([FromBody] PubSubMessageDto messageDto)
    {
        throw new Exception("invalid message");
    }

    [Topic(PubSubService.PubSubName, "deadletter-messages")]
    [HttpPost("deadletter-message-subscription")]
    public IActionResult ReceiveDeadletterMessage([FromBody] PubSubMessageDto messageDto)
    {
        _logger.LogInformation("PubSub deadletter message received: {Message}", messageDto.Message);

        return Ok();
    }
}