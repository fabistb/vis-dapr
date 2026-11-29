using Workflow.Models;

namespace Workflow.Services;

public interface IInventory
{
    Task<bool> IsAvailableAsync(string productId, int quantity);
    decimal? GetUnitPrice(string productId);
    Task<bool> TryReserveAsync(string orderId, IEnumerable<OrderItem> items);
    Task ReleaseAsync(string orderId);
}
