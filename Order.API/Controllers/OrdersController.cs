using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Shared.Contracts;

namespace Order.API.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController : ControllerBase
{
    private readonly OrderDbContext _db;
    private readonly IPublishEndpoint _bus;

    public OrdersController(OrderDbContext db, IPublishEndpoint bus)
    {
        _db = db;
        _bus = bus;
    }

    public record CreateOrderReq(string CustomerName, List<OrderItemDto> Items);

    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderReq req)
    {
        var order = new OrderEntity
        {
            Id = Guid.NewGuid(),
            CustomerName = req.CustomerName,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Items = req.Items.Select(x => new OrderItemEntity
            {
                ProductName = x.ProductName,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice
            }).ToList()
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        await _bus.Publish(new OrderCreatedEvent(order.Id, order.CustomerName, req.Items));

        return Ok(order);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Orders.Include(x => x.Items).ToListAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var order = await _db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        return order == null ? NotFound() : Ok(order);
    }
}