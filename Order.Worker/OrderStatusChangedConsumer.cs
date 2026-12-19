using MassTransit;
using Shared.Contracts;

namespace Order.Worker;

public class OrderStatusChangedConsumer(
    ILogger<OrderStatusChangedConsumer> logger) : IConsumer<OrderStatusChangedEvent>
{
    public Task Consume(ConsumeContext<OrderStatusChangedEvent> context)
    {
        var message = context.Message;
        logger.LogInformation(
            "[Event Received] Đơn {OrderId} đổi trạng thái: {OldStatus} -> {NewStatus} lúc {ChangedAt} | Lý do: {Reason}",
            message.OrderId,
            message.OldStatus,
            message.NewStatus,
            message.ChangedAt,
            message.Reason ?? "Không có");
        return Task.CompletedTask;
    }
}
