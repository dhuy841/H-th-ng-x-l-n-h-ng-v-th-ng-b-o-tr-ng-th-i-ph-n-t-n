using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Shared.Contracts;

namespace Order.Worker;

public class OrderCreatedConsumer(
    OrderDbContext db,
    IPublishEndpoint publishEndpoint,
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

        order.Status = OrderStatus.Processing;
        await db.SaveChangesAsync(context.CancellationToken);
        await PublishStatusChanged(order);
        logger.LogInformation("Đơn hàng {OrderId} đang được xử lý.", order.Id);

        await Task.Delay(TimeSpan.FromSeconds(5), context.CancellationToken);

        order.Status = order.Items.Any(item => item.Quantity > 10)
            ? OrderStatus.Failed
            : OrderStatus.Completed;

        await db.SaveChangesAsync(context.CancellationToken);
        await PublishStatusChanged(order);
        logger.LogInformation(
            "Đơn hàng {OrderId} kết thúc với trạng thái {Status}.",
            order.Id,
            GetStatusLabel(order.Status));
    }

    private Task PublishStatusChanged(OrderEntity order)
        => publishEndpoint.Publish(
            new OrderStatusChangedEvent(order.Id, order.CustomerName, order.Status));

    private static string GetStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xử lý",
        OrderStatus.Processing => "Đang xử lý",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Failed => "Thất bại",
        _ => "Không xác định"
    };
}
