using MassTransit;
using Notification.Service;
using Notification.Service.Consumers;

var builder = WebApplication.CreateBuilder(args);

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

app.UseCors();
app.MapHub<OrderStatusHub>("/orderHub");
app.MapGet("/", () => "Dịch vụ thông báo đang hoạt động.");
app.Run("http://localhost:5007");
