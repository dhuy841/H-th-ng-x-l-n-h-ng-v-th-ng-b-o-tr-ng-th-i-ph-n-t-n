using MassTransit;
using Microsoft.EntityFrameworkCore;
using Notification.Service;
using Notification.Service.Consumers;
using Order.API.Data;

var builder = WebApplication.CreateBuilder(args);

var dbPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "orders.db"));
builder.Services.AddDbContext<OrderDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));
builder.Services.AddSignalR();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:5001")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderStatusChangedConsumer>();
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost");
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.EnsureCreated();
}

app.UseCors();
app.MapHub<OrderStatusHub>("/orderHub");
app.MapGet("/", () => "Dịch vụ thông báo đang hoạt động.");
app.Run("http://localhost:5007");
