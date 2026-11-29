using Dapr.Client;
using Workflow.Models;

namespace Workflow.Services;

// Stock and reservations live in one state document, so a reserve/release is a single ETag-guarded write:
// all-or-nothing per order, durable across restarts and safe across replicas.
public sealed class StateStoreInventory(DaprClient dapr) : IInventory
{
    public sealed record State(Dictionary<string, int> Stock, Dictionary<string, Dictionary<string, int>> Reservations);

    internal const string StoreName = "statestore";
    internal const string Key = "inventory";
    private const int MaxAttempts = 10;

    // FirstWrite makes the very first save (empty ETag) fail if another writer seeded the document already.
    private static readonly StateOptions FirstWrite = new() { Concurrency = ConcurrencyMode.FirstWrite };

    private static readonly Dictionary<string, (int Stock, decimal Price)> Catalog = new()
    {
        ["widget"] = (100, 9.99m),
        ["gadget"] = (50, 24.50m),
        ["gizmo"] = (5, 199.00m),
        ["sold-out"] = (0, 5.00m),
    };

    public decimal? GetUnitPrice(string productId) =>
        Catalog.TryGetValue(productId, out var p) ? p.Price : null;

    public async Task<bool> IsAvailableAsync(string productId, int quantity) =>
        HasStock((await LoadAsync()).State, productId, quantity);

    public Task<bool> TryReserveAsync(string orderId, IEnumerable<OrderItem> items)
    {
        // Sum per product so repeated lines of one product cannot oversell.
        var totals = items.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        return UpdateAsync(state =>
        {
            if (state.Reservations.ContainsKey(orderId)) return (true, false); // replayed activity: already reserved
            if (!totals.All(t => HasStock(state, t.Key, t.Value))) return (false, false);
            foreach (var (productId, quantity) in totals) state.Stock[productId] -= quantity;
            state.Reservations[orderId] = totals;
            return (true, true);
        });
    }

    public Task ReleaseAsync(string orderId) =>
        UpdateAsync(state =>
        {
            if (!state.Reservations.Remove(orderId, out var totals)) return (false, false); // nothing reserved or already released
            foreach (var (productId, quantity) in totals) state.Stock[productId] += quantity;
            return (true, true);
        });

    private static bool HasStock(State state, string productId, int quantity) =>
        state.Stock.TryGetValue(productId, out var stock) && stock >= quantity;

    private async Task<(State State, string ETag)> LoadAsync()
    {
        var (state, etag) = await dapr.GetStateAndETagAsync<State>(StoreName, Key);
        return (state ?? new(Catalog.ToDictionary(p => p.Key, p => p.Value.Stock), []), etag ?? "");
    }

    // Optimistic concurrency: re-read and re-apply when another writer changed the document in between.
    private async Task<bool> UpdateAsync(Func<State, (bool Result, bool Changed)> apply)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var (state, etag) = await LoadAsync();
            var (result, changed) = apply(state);
            if (!changed || await dapr.TrySaveStateAsync(StoreName, Key, state, etag, FirstWrite)) return result;
        }
        throw new InvalidOperationException($"Inventory update conflicted {MaxAttempts} times");
    }
}
