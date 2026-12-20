using Main.Models;

namespace Main.Services;

public class ServiceInvocationService : IServiceInvocationService
{
    private readonly HttpClient _daprHttpClient;

    public ServiceInvocationService(HttpClient daprHttpClient)
    {
        _daprHttpClient = daprHttpClient;
    }
    
    public async Task Invoke(ServiceInvocationDto request)
    {
        var response = await _daprHttpClient.PostAsJsonAsync("http://second/api/v1.0/service-invocation", request);
        
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("service invocation failed.");
        }
    }
}