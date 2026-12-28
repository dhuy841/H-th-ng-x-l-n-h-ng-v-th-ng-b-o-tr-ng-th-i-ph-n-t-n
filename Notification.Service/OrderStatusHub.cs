using Microsoft.AspNetCore.SignalR;

namespace Notification.Service;

public sealed class OrderStatusHub : Hub
{
    private readonly ILogger<OrderStatusHub> _logger;

    public OrderStatusHub(ILogger<OrderStatusHub> logger)
    {
        _logger = logger;
    }

    public override Task OnConnectedAsync()
    {
        _logger.LogInformation(
            "Client SignalR {ConnectionId} đã kết nối lúc {ConnectedAt:O}.",
            Context.ConnectionId,
            DateTimeOffset.UtcNow);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception is null)
        {
            _logger.LogInformation(
                "Client SignalR {ConnectionId} đã ngắt kết nối lúc {DisconnectedAt:O}.",
                Context.ConnectionId,
                DateTimeOffset.UtcNow);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Client SignalR {ConnectionId} ngắt kết nối do lỗi lúc {DisconnectedAt:O}.",
                Context.ConnectionId,
                DateTimeOffset.UtcNow);
        }

        return base.OnDisconnectedAsync(exception);
    }
}
