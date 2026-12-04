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
            logger.LogWarning("Order {OrderId} was not found; the event will be ignored.", context.Message.OrderId);
            return;
        }

        order.Status = OrderStatus.Processing;
        await db.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation("Order {OrderId} is processing.", order.Id);

        await Task.Delay(TimeSpan.FromSeconds(5), context.CancellationToken);

        order.Status = order.Items.Any(item => item.Quantity > 10)
            ? OrderStatus.Failed
            : OrderStatus.Completed;

        await db.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation("Order {OrderId} finished with status {Status}.", order.Id, order.Status);
    }
}
