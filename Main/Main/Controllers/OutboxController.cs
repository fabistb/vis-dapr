using Asp.Versioning;
using Dapr;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers;

[ApiController]
[ApiVersion("1.0")]
// Literal route: Dapr's MapSubscribe handler (Dapr.AspNetCore) throws on parameterized route segments like {v:apiVersion}.
[Route("api/v1.0/outbox")]
public class OutboxController(IOutboxService outboxService, ILogger<OutboxController> logger) : ControllerBase
{
    [HttpPost("")]
    public async Task<IActionResult> SaveOrder([FromBody] OutboxOrderDto order)
    {
        await outboxService.SaveOrder(order);
        return Ok();
    }

    [HttpPost("projection")]
    public async Task<IActionResult> SaveOrderWithProjection([FromBody] OutboxOrderDto order)
    {
        await outboxService.SaveOrderWithProjection(order);
        return Ok();
    }

    [HttpPost("cloudevent")]
    public async Task<IActionResult> SaveOrderWithCloudEventOverrides([FromBody] OutboxOrderDto order)
    {
        await outboxService.SaveOrderWithCloudEventOverrides(order);
        return Ok();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrder(string id) =>
        await outboxService.GetOrder(id) is { } order ? Ok(order) : NotFound();

    [Topic(PubSubService.PubSubName, OutboxService.TopicName)]
    [HttpPost("receive")]
    public IActionResult Receive([FromBody] System.Text.Json.JsonElement payload)
    {
        logger.LogInformation("Outbox message: {Payload}", payload);
        return Ok();
    }
}
