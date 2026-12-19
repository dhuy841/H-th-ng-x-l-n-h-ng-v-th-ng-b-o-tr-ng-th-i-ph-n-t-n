using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;
using Order.Worker;
using Shared.Contracts;

var builder = Host.CreateApplicationBuilder(args);

var dbPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "orders.db"));
builder.Services.AddDbContext<OrderDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderCreatedConsumer>();
    x.AddConsumer<OrderStatusChangedConsumer>();
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost");
        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.EnsureCreated();
}

host.Run();
