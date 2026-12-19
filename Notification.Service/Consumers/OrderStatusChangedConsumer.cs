using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Notification.Service;
using Shared.Contracts;

namespace Notification.Service.Consumers;

public sealed class OrderStatusChangedConsumer(
    IHubContext<OrderStatusHub> hub,
    ILogger<OrderStatusChangedConsumer> logger) : IConsumer<OrderStatusChangedEvent>
{
    public async Task Consume(ConsumeContext<OrderStatusChangedEvent> context)
    {
        await hub.Clients.All.SendAsync("OrderStatusChanged", context.Message, context.CancellationToken);
        logger.LogInformation(
            "Đã gửi thông báo đơn hàng {OrderId}: {OldStatus} -> {NewStatus}.",
            context.Message.OrderId,
            context.Message.OldStatus,
            context.Message.NewStatus);
    }
}
