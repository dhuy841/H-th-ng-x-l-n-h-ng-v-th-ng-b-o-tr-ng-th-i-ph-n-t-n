using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Notification.Service;
using Order.API.Data;
using Shared.Contracts;

namespace Notification.Service.Consumers;

public sealed class OrderStatusChangedConsumer(
    OrderDbContext db,
    IHubContext<OrderStatusHub> hub,
    ILogger<OrderStatusChangedConsumer> logger) : IConsumer<OrderStatusChangedEvent>
{
    public async Task Consume(ConsumeContext<OrderStatusChangedEvent> context)
    {
        var exists = await db.Orders
            .AsNoTracking()
            .AnyAsync(order => order.Id == context.Message.OrderId, context.CancellationToken);

        if (!exists)
        {
            logger.LogWarning("Không tìm thấy đơn hàng {OrderId} trong cơ sở dữ liệu.", context.Message.OrderId);
            return;
        }

        await hub.Clients.All.SendAsync("OrderStatusChanged", context.Message, context.CancellationToken);
        logger.LogInformation(
            "Đã gửi thông báo đơn hàng {OrderId}: {Status}.",
            context.Message.OrderId,
            GetStatusLabel(context.Message.Status));
    }

    private static string GetStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xử lý",
        OrderStatus.Processing => "Đang xử lý",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Failed => "Thất bại",
        _ => "Không xác định"
    };
}
