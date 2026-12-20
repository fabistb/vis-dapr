using System.Collections.Concurrent;
using System.Text;
using Dapr.Messaging.PublishSubscribe;

namespace Main.Services;

public sealed class StreamingSubscriptionService(
    DaprPublishSubscribeClient client,
    ILogger<StreamingSubscriptionService> logger) : IStreamingSubscriptionService, IAsyncDisposable
{
    private const string PubSubName = "messagebus";
    private readonly ConcurrentDictionary<string, IAsyncDisposable> _subscriptions = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private bool _disposed;

    public async Task<bool> SubscribeAsync(string topic)
    {
        await _gate.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_subscriptions.ContainsKey(topic))
                return false;

            // Tied to the service lifetime, not the HTTP request: the stream must outlive the call that created it.
            _subscriptions[topic] = await client.SubscribeAsync(
                PubSubName,
                topic,
                new DaprSubscriptionOptions(new MessageHandlingPolicy(TimeSpan.FromSeconds(30), TopicResponseAction.Retry)),
                (message, _) =>
                {
                    logger.LogInformation("Streaming message on {Topic}: {Payload}", topic, Encoding.UTF8.GetString(message.Data.Span));
                    return Task.FromResult(TopicResponseAction.Success);
                },
                _shutdown.Token);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> UnsubscribeAsync(string topic)
    {
        await _gate.WaitAsync();
        try
        {
            if (!_subscriptions.TryRemove(topic, out var subscription))
                return false;

            await subscription.DisposeAsync();
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public IReadOnlyCollection<string> GetTopics() => _subscriptions.Keys.ToArray();

    public async ValueTask DisposeAsync()
    {
        await _shutdown.CancelAsync(); // abort a hanging stream setup so the gate below is released
        await _gate.WaitAsync();
        try
        {
            _disposed = true;
            foreach (var (topic, subscription) in _subscriptions)
            {
                try
                {
                    await subscription.DisposeAsync();
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to dispose subscription on {Topic}", topic);
                }
            }

            _subscriptions.Clear();
        }
        finally
        {
            _shutdown.Dispose();
            _gate.Release(); // semaphore intentionally not disposed: late waiters then hit _disposed instead of ObjectDisposedException from the semaphore
        }
    }
}
