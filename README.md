# Hệ thống xử lý đơn hàng phân tán

Giải pháp gồm ba dịch vụ .NET 10: Order API, Order Worker và Notification Service. Các dịch vụ dùng RabbitMQ để trao đổi sự kiện; Order API và Order Worker cùng đọc file SQLite `orders.db` ở thư mục gốc.

## Kiến trúc

```text
Client → Order API → RabbitMQ → Order Worker → RabbitMQ → Notification Service → Client
            │                         │
            └──────────── orders.db (SQLite) ────────────┘
```

1. Client tạo đơn qua `POST /orders`. API lưu đơn ở trạng thái `Chờ xử lý (0)` vào `orders.db`, sau đó publish `OrderCreatedEvent`.
2. Worker nhận sự kiện từ queue MassTransit, lưu trạng thái `Đang xử lý (1)` và publish sự kiện cập nhật trạng thái.
3. Worker chờ 5 giây. Nếu có sản phẩm với số lượng lớn hơn 10, đơn chuyển thành `Thất bại (3)`; nếu không, đơn chuyển thành `Hoàn thành (2)`. Worker lưu trạng thái cuối cùng và publish sự kiện cập nhật.
4. Notification Service nhận từng sự kiện trạng thái từ RabbitMQ và gửi qua SignalR tới các Client đang kết nối.
5. Giao diện web nghe SignalR để cập nhật tức thời và tự tải lại danh sách mỗi 2 giây để dự phòng.

Các chuyển trạng thái được kiểm tra tập trung: `Pending → Processing → Completed/Failed`. Cập nhật trùng hoặc không đúng luồng bị bỏ qua và ghi cảnh báo; trạng thái được bảo vệ khi cập nhật đồng thời. API phát sự kiện trạng thái `Pending` sau khi lưu đơn; Worker phát sự kiện sau mỗi lần chuyển trạng thái thành công. Notification Service chuyển tiếp từng sự kiện, không đối chiếu với trạng thái mới nhất trong DB để tránh làm mất các cập nhật trung gian.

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

Khởi động RabbitMQ trước, sau đó mở ba terminal tại thư mục gốc solution.

**Terminal 1 — Order API:**

```powershell
dotnet run --project .\Order.API
```

**Terminal 2 — Order Worker:**

```powershell
dotnet run --project .\Order.Worker
```

**Terminal 3 — Notification Service:**

```powershell
dotnet run --project .\Notification.Service
```

Mở [http://localhost:5001](http://localhost:5001) để dùng giao diện tiếng Việt. API cũng có Swagger tại [http://localhost:5001/swagger](http://localhost:5001/swagger). Notification Service phục vụ SignalR Hub tại `http://localhost:5007/orderHub`.

## Kiểm tra

- Tạo đơn trên giao diện hoặc gọi `POST /orders`.
- Xem danh sách và trạng thái tại giao diện hoặc gọi `GET /orders`.
- Sản phẩm số lượng 10 trở xuống sẽ hoàn thành sau khoảng 5 giây; số lượng lớn hơn 10 khiến đơn thất bại.
- Mỗi trạng thái được phát qua RabbitMQ và chuyển tiếp tới Client qua SignalR.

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
