using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Shared.Contracts;

namespace Order.Worker;

public class OrderCreatedConsumer(
    OrderDbContext db,
    ILogger<OrderCreatedConsumer> logger) : IConsumer<OrderCreatedEvent>
{
    public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
    {
        var order = await db.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == context.Message.OrderId, context.CancellationToken);

        if (order is null)
        {
            logger.LogWarning("Không tìm thấy đơn hàng {OrderId}; bỏ qua sự kiện.", context.Message.OrderId);
            return;
        }

        if (!await TryTransitionAsync(order, OrderStatus.Processing, context))
        {
            return;
        }

        logger.LogInformation("Đơn hàng {OrderId} đang được xử lý.", order.Id);

        await Task.Delay(TimeSpan.FromSeconds(5), context.CancellationToken);

        var finalStatus = order.Items.Any(item => item.Quantity > 10)
            ? OrderStatus.Failed
            : OrderStatus.Completed;

        if (!await TryTransitionAsync(order, finalStatus, context))
        {
            return;
        }

        logger.LogInformation(
            "Đơn hàng {OrderId} kết thúc với trạng thái {Status}.",
            order.Id,
            GetStatusLabel(order.Status));
    }

    private async Task<bool> TryTransitionAsync(
        OrderEntity order,
        OrderStatus nextStatus,
        ConsumeContext<OrderCreatedEvent> context)
    {
        if (!OrderStatusTransitions.IsValid(order.Status, nextStatus))
        {
            logger.LogWarning(
                "Từ chối chuyển trạng thái đơn hàng {OrderId} từ {CurrentStatus} sang {NextStatus}; chuyển trạng thái không hợp lệ hoặc message bị trùng.",
                order.Id,
                GetStatusLabel(order.Status),
                GetStatusLabel(nextStatus));
            return false;
        }

        var currentStatus = order.Status;
        order.Status = nextStatus;
        try
        {
            await db.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning(
                "Bỏ qua cập nhật đơn hàng {OrderId} từ {CurrentStatus} sang {NextStatus}; trạng thái đã được cập nhật bởi một message khác.",
                order.Id,
                GetStatusLabel(currentStatus),
                GetStatusLabel(nextStatus));
            return false;
        }

        var reason = nextStatus switch
        {
            OrderStatus.Completed => "Order processed successfully",
            OrderStatus.Failed => "Quantity exceeds limit (> 10)",
            _ => null
        };
        var statusChangedEvent = new OrderStatusChangedEvent(
            order.Id,
            currentStatus,
            nextStatus,
            DateTime.UtcNow,
            reason,
            order.CustomerName);

        await context.Publish(statusChangedEvent, context.CancellationToken);
        Console.WriteLine(
            $"[Event Published] OrderStatusChangedEvent: {order.Id} | {currentStatus} -> {nextStatus}");
        return true;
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
