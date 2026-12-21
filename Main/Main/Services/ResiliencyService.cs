namespace Main.Services;

public class ResiliencyService : IResiliencyService
{
    private const int NumbCalls = 300;
    
    private readonly HttpClient _daprHttpClient;

    public ResiliencyService(HttpClient daprHttpClient)
    {
        _daprHttpClient = daprHttpClient;
    }
    
    public async Task ExhaustResource()
    { 
        for (var i = 0; i < NumbCalls; i++)
        {
            var response = await _daprHttpClient.PostAsync($"http://second/api/v1.0/resiliency?Guid={Guid.NewGuid()}", null);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception("Resiliency policy didn't worked as expected.");
            }
        }
    }
}