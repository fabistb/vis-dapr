namespace Main.Services;

public interface IStreamingSubscriptionService
{
    Task<bool> SubscribeAsync(string topic);
    Task<bool> UnsubscribeAsync(string topic);
    IReadOnlyCollection<string> GetTopics();
}
