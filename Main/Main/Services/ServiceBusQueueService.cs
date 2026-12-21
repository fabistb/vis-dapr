using System.Text.Json;
using Dapr.Client;
using Main.Models;

namespace Main.Services;

public class ServiceBusQueueService : IServiceBusQueueService
{
    internal const string BindingName = "servicebusqueue";

    private readonly DaprClient _daprClient;

    public ServiceBusQueueService(DaprClient daprClient)
    {
        _daprClient = daprClient;
    }
    
    public async Task AddMessage(ServiceBusMessageDto message)
    {
        var bindingRequest = new BindingRequest(BindingName, "create")
        {
            Data = JsonSerializer.SerializeToUtf8Bytes(message),
        };

        await _daprClient.InvokeBindingAsync(bindingRequest);
    }
}