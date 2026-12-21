using Dapr.Client;
using Main.Models;

namespace Main.Services;

public class PubSubService : IPubSubService
{
    internal const string PubSubName = "messagebus";

    private readonly DaprClient _daprClient;

    public PubSubService(DaprClient daprClient)
    {
        _daprClient = daprClient;
    }
    
    public async Task PublishMessage(string topic, string message, string? version = null)
    {
        var messageDto = new PubSubMessageDto(version, message);
        await _daprClient.PublishEventAsync(PubSubName, topic, messageDto);
    }
}