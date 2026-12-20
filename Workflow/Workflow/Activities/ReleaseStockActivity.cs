using Dapr.Workflow;
using Workflow.Models;
using Workflow.Services;

namespace Workflow.Activities;

internal sealed class ReleaseStockActivity(IInventory inventory) : WorkflowActivity<OrderRequest, bool>
{
    public override async Task<bool> RunAsync(WorkflowActivityContext context, OrderRequest input)
    {
        await inventory.ReleaseAsync(input.OrderId);
        return true;
    }
}
