using Asp.Versioning;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v1.0/pub-sub-streaming")]
public class PubSubStreamingController(
    IStreamingSubscriptionService subscriptions,
    IPubSubService pubSubService) : ControllerBase
{
    // Route-template escaping: [ ] { } are doubled.
    private const string Topic = "{topic:regex(^[[A-Za-z0-9._-]]{{1,100}}$)}";

    [HttpPost("subscriptions/" + Topic)]
    public async Task<IActionResult> Subscribe(string topic)
        => await subscriptions.SubscribeAsync(topic) ? Ok() : Conflict($"Already subscribed to '{topic}'.");

    [HttpDelete("subscriptions/" + Topic)]
    public async Task<IActionResult> Unsubscribe(string topic)
        => await subscriptions.UnsubscribeAsync(topic) ? Ok() : NotFound();

    [HttpGet("subscriptions")]
    public IActionResult GetSubscriptions() => Ok(subscriptions.GetTopics());

    [HttpPost("publish/" + Topic)]
    public async Task<IActionResult> Publish(string topic, [FromBody] PubSubMessageDto message)
    {
        await pubSubService.PublishMessage(topic, message.Message, message.Version);
        return Ok();
    }
}
