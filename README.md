# Hệ thống xử lý đơn hàng phân tán

Giải pháp sử dụng .NET 10, gồm Order API, Order Worker, Notification Service và Shared.Contracts. RabbitMQ được dùng để trao đổi sự kiện; Order API và Order Worker cùng đọc file SQLite `orders.db` ở thư mục gốc. Notification Service nhận sự kiện trạng thái đơn hàng từ RabbitMQ và đẩy cập nhật đến trình duyệt bằng SignalR.

## Kiến trúc

```text
Client → Order API → RabbitMQ → Order Worker
   ↑                     └──→ Notification Service
   └──────── SignalR ←────────────┘
             Order API / Order Worker ↔ orders.db
```

1. Client tạo đơn qua `POST /orders`. API lưu đơn ở trạng thái `Chờ xử lý (0)` vào `orders.db`, sau đó publish `OrderCreatedEvent`.
2. Worker nhận sự kiện từ queue MassTransit, lưu trạng thái `Đang xử lý (1)`, rồi publish `OrderStatusChangedEvent` với trạng thái cũ/mới và thời điểm thay đổi.
3. Worker chờ 5 giây. Nếu có sản phẩm với số lượng lớn hơn 10, đơn chuyển thành `Thất bại (3)`; nếu không, đơn chuyển thành `Hoàn thành (2)`. Sau khi lưu thành công, Worker tiếp tục publish `OrderStatusChangedEvent`; event kết thúc có lý do tương ứng.
4. `OrderStatusChangedConsumer` trong Worker nhận event và ghi nội dung trạng thái cùng lý do ra console. Notification Service cũng nhận từng `OrderStatusChangedEvent`, gửi payload trạng thái qua SignalR tới các client đang kết nối và ghi kết quả ra console.
5. Giao diện web kết nối tới `http://localhost:5007/orderHub`. Khi nhận push SignalR, giao diện cập nhật ngay dòng đơn hàng, hiện toast và thêm thông báo vào lịch sử thời gian thực. Tải lại danh sách mỗi 2 giây chỉ là cơ chế dự phòng.

Các chuyển trạng thái được kiểm tra tập trung: `Pending → Processing → Completed/Failed`. Cập nhật trùng hoặc không đúng luồng bị bỏ qua và ghi cảnh báo; trạng thái được bảo vệ khi cập nhật đồng thời. Worker chỉ phát `OrderStatusChangedEvent` sau khi lưu thành công một lần chuyển trạng thái.

| Giá trị | Trạng thái |
| ---: | --- |
| 0 | Chờ xử lý |
| 1 | Đang xử lý |
| 2 | Hoàn thành |
| 3 | Thất bại |

## Yêu cầu

- .NET SDK 10.
- RabbitMQ đang chạy trên máy local (`localhost:5672`); tài khoản mặc định `guest` / `guest`.

Các dịch vụ kết nối RabbitMQ tại `localhost`. File SQLite `orders.db` được tạo tự động khi khởi động dịch vụ.

## Chạy hệ thống

Khởi động RabbitMQ trước, sau đó mở ba terminal tại thư mục gốc solution. Có thể dùng terminal bổ sung để chạy build hoặc gọi API.

**Terminal 1 — Order API:**

```powershell
dotnet run --project .\Order.API
```

**Terminal 2 — Order Worker:**

```powershell
dotnet run --project .\Order.Worker
```

**Terminal 3 — Notification Service (log nhận RabbitMQ và gửi SignalR):**

```powershell
dotnet run --project .\Notification.Service
```

Mở [http://localhost:5001](http://localhost:5001) để dùng giao diện tiếng Việt. API cũng có Swagger tại [http://localhost:5001/swagger](http://localhost:5001/swagger).

## Kiểm tra

- Tạo đơn trên giao diện hoặc gọi `POST /orders`.
- Xem danh sách và trạng thái tại giao diện hoặc gọi `GET /orders`.
- Sản phẩm số lượng 10 trở xuống sẽ hoàn thành sau khoảng 5 giây; số lượng lớn hơn 10 khiến đơn thất bại.
- Quan sát console của Order Worker: mỗi lần chuyển trạng thái đã lưu sẽ có dòng `[Event Published] OrderStatusChangedEvent`; consumer cũng ghi `[Event Received]` cùng trạng thái cũ/mới, thời điểm và lý do. Lý do khi hoàn thành là `Order processed successfully`; khi thất bại là `Quantity exceeds limit (> 10)`.
- Quan sát Terminal 3 để thấy Notification Service nhận sự kiện, trạng thái đơn hàng và log gửi SignalR. Trên trang, trạng thái kết nối hiển thị cạnh danh sách; mỗi push được đánh dấu `SignalR` trong lịch sử thông báo và cũng hiện dưới dạng toast. Nếu dịch vụ thông báo tạm ngắt, danh sách vẫn được tải lại dự phòng mỗi 2 giây.

Ví dụ nội dung tạo đơn:

```json
{
  "customerName": "Nguyen Van A",
  "items": [
    {
      "productName": "Ban phim",
      "quantity": 2,
      "unitPrice": 850000
    }
  ]
}
```

## Build

Từ thư mục gốc solution, chạy:

```powershell
dotnet build .\OrderSystem.slnx
```
