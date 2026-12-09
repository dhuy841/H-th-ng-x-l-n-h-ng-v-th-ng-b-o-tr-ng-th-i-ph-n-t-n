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
        var order = await db.Orders
            .AsNoTracking()
            .Where(order => order.Id == context.Message.OrderId)
            .Select(order => new { order.Status })
            .FirstOrDefaultAsync(context.CancellationToken);

        if (order is null)
        {
            logger.LogWarning("Không tìm thấy đơn hàng {OrderId} trong cơ sở dữ liệu.", context.Message.OrderId);
            return;
        }

        if (order.Status != context.Message.Status)
        {
            logger.LogWarning(
                "Bỏ qua thông báo trạng thái cũ hoặc không khớp của đơn hàng {OrderId}: sự kiện {EventStatus}, cơ sở dữ liệu {DatabaseStatus}.",
                context.Message.OrderId,
                GetStatusLabel(context.Message.Status),
                GetStatusLabel(order.Status));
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
