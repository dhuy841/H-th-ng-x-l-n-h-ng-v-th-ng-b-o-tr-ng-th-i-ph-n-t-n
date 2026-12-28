namespace Shared.Contracts;

public enum OrderStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

public static class OrderStatusTransitions
{
    public static bool IsValid(OrderStatus current, OrderStatus next) => current switch
    {
        OrderStatus.Pending => next == OrderStatus.Processing,
        OrderStatus.Processing => next is OrderStatus.Completed or OrderStatus.Failed,
        _ => false
    };
}

public record OrderItemDto(string ProductName, int Quantity, decimal UnitPrice);

public record OrderCreatedEvent(Guid OrderId, string CustomerName, List<OrderItemDto> Items);

public record OrderStatusChangedEvent(
    Guid OrderId,
    OrderStatus OldStatus,
    OrderStatus NewStatus,
    DateTime ChangedAt,
    string? Reason = null,
    string CustomerName = "");