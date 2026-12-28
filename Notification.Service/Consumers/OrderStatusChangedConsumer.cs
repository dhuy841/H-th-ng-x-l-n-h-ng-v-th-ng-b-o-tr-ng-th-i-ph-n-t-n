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
        var message = context.Message;
        var statusText = GetStatusText(message.NewStatus);
        var notification = new OrderStatusNotification(
            message.OrderId,
            message.CustomerName,
            message.NewStatus,
            statusText,
            message.OldStatus == message.NewStatus
                ? $"Đơn hàng {message.OrderId} được tạo với trạng thái {statusText}."
                : $"Đơn hàng {message.OrderId} đã chuyển từ {GetStatusText(message.OldStatus)} sang {statusText}.",
            message.ChangedAt);

        logger.LogInformation(
            "Đã nhận sự kiện {EventName} từ RabbitMQ cho đơn hàng {OrderId}: {OldStatus} -> {NewStatus} ({StatusText}) lúc {UpdatedAt:O}.",
            nameof(OrderStatusChangedEvent),
            message.OrderId,
            message.OldStatus,
            message.NewStatus,
            statusText,
            message.ChangedAt);

        await hub.Clients.All.SendAsync("OrderStatusChanged", notification, context.CancellationToken);

        logger.LogInformation(
            "Đã gửi SignalR thành công cho đơn hàng {OrderId}, trạng thái {StatusText}, lúc {SentAt:O}.",
            message.OrderId,
            statusText,
            DateTimeOffset.UtcNow);
    }

    private static string GetStatusText(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xử lý",
        OrderStatus.Processing => "Đang xử lý",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Failed => "Thất bại",
        _ => "Không xác định"
    };

    private sealed record OrderStatusNotification(
        Guid OrderId,
        string CustomerName,
        OrderStatus Status,
        string StatusText,
        string Message,
        DateTime UpdatedAt);
}
