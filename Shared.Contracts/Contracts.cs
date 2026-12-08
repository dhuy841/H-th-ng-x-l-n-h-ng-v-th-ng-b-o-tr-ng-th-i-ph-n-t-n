namespace Shared.Contracts;

public enum OrderStatus { Pending, Processing, Completed, Failed }

public record OrderItemDto(string ProductName, int Quantity, decimal UnitPrice);

public record OrderCreatedEvent(Guid OrderId, string CustomerName, List<OrderItemDto> Items);

public record OrderStatusChangedEvent(Guid OrderId, string CustomerName, OrderStatus Status);