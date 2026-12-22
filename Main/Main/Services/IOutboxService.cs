using Main.Models;

namespace Main.Services;

public interface IOutboxService
{
    Task SaveOrder(OutboxOrderDto order);
    Task SaveOrderWithProjection(OutboxOrderDto order);
    Task SaveOrderWithCloudEventOverrides(OutboxOrderDto order);
    Task<OutboxOrderDto?> GetOrder(string id);
}
