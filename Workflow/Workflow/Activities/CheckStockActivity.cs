using Dapr.Workflow;
using Workflow.Models;
using Workflow.Services;

namespace Workflow.Activities;

internal sealed class CheckStockActivity(IInventory inventory) : WorkflowActivity<OrderItem, StockCheckResult>
{
    public override async Task<StockCheckResult> RunAsync(WorkflowActivityContext context, OrderItem input) =>
        new(input.ProductId, await inventory.IsAvailableAsync(input.ProductId, input.Quantity));
}
