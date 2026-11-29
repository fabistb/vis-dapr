using Dapr.Workflow;
using Workflow.Models;
using Workflow.Services;

namespace Workflow.Activities;

internal sealed class ReserveStockActivity(IInventory inventory) : WorkflowActivity<OrderRequest, bool>
{
    public override Task<bool> RunAsync(WorkflowActivityContext context, OrderRequest input) =>
        inventory.TryReserveAsync(input.OrderId, input.Items);
}
