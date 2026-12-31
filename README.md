# 🎟️ HỆ THỐNG ĐẶT VÉ SỰ KIỆN PHÂN TÁN (DatVePhanTan)

## 1. Giới thiệu

**DatVePhanTan** là dự án xây dựng hệ thống đặt vé sự kiện theo kiến trúc ứng dụng phân tán, phục vụ học tập môn **Phát triển ứng dụng phân tán**.

Hệ thống cho phép người dùng xem danh sách sự kiện, gửi yêu cầu đặt vé và theo dõi trạng thái đặt vé. Các dịch vụ giao tiếp với nhau thông qua REST API, gRPC, GraphQL, SignalR và RabbitMQ.

Mục tiêu của dự án là thực hành các công nghệ và mô hình giao tiếp thường gặp trong hệ thống phân tán.

**Thực hiện**  
- Sinh viên: Tạ Thị Thúy Quỳnh
- Mã SV: DTC245280022
- Lớp: CNTT K23A
## 2. Công nghệ sử dụng

| Công nghệ | Vai trò |
|---|---|
| C# / .NET 10 | Xây dựng các dịch vụ |
| ASP.NET Core Web API | Xây dựng REST API |
| gRPC | Giao tiếp giữa các dịch vụ |
| GraphQL – Hot Chocolate | Truy vấn dữ liệu linh hoạt |
| SignalR | Cập nhật trạng thái theo thời gian thực |
| RabbitMQ | Truyền và xử lý thông điệp bất đồng bộ |
| Docker | Đóng gói ứng dụng |
| Docker Compose | Triển khai nhiều dịch vụ |
| Git / GitHub | Quản lý mã nguồn |

## 3. Kiến trúc hệ thống

Hệ thống được chia thành nhiều dịch vụ độc lập, giao tiếp thông qua API và RabbitMQ.

```text
                    NGƯỜI DÙNG
                         |
                         v
                  +--------------+
                  |   TicketApi  |
                  |              |
                  | REST API     |
                  | GraphQL      |
                  | gRPC         |
                  | SignalR      |
                  +--------------+
                         |
                         v
                  +--------------+
                  |   RabbitMQ   |
                  +--------------+
                         |
                  booking-requests
                         |
                         v
                  +--------------+
                  | BookingWorker|
                  +--------------+
                         |
                         v
                  +--------------+
                  |   RabbitMQ   |
                  | Fanout Exchange
                  | booking-events
                  +--------------+
                     /         \
                    /           \
                   v             v
          +---------------+ +-------------+
          | Notification  | | Audit       |
          | Service       | | Service     |
          +---------------+ +-------------+
```

### Mô tả luồng xử lý

1. Người dùng gửi yêu cầu đặt vé đến TicketApi.
2. TicketApi tiếp nhận yêu cầu và gửi thông điệp vào RabbitMQ.
3. BookingWorker nhận yêu cầu từ hàng đợi `booking-requests` và xử lý đặt vé.
4. Sau khi xử lý, BookingWorker gửi kết quả đặt vé và phát sự kiện lên RabbitMQ.
5. Notification.Service nhận sự kiện để xử lý thông báo.
6. Audit.Service nhận sự kiện để ghi nhận lịch sử hoạt động.
7. TicketApi hỗ trợ cập nhật trạng thái đặt vé thông qua SignalR.

## 4. Các thành phần chính

### 4.1. TicketApi

Đóng vai trò là dịch vụ API chính của hệ thống.

Chức năng:
- Cung cấp REST API để xem sự kiện và đặt vé.
- Cung cấp GraphQL để truy vấn dữ liệu.
- Cung cấp gRPC để giao tiếp giữa các dịch vụ.
- Sử dụng SignalR để cập nhật trạng thái đặt vé theo thời gian thực.
- Tiếp nhận yêu cầu đặt vé và gửi thông điệp đến RabbitMQ.

### 4.2. BookingWorker

Là dịch vụ xử lý đặt vé bất đồng bộ.

Chức năng:
- Nhận yêu cầu từ hàng đợi `booking-requests`.
- Xử lý yêu cầu đặt vé.
- Kiểm tra điều kiện đặt vé.
- Gửi kết quả xử lý qua RabbitMQ.

### 4.3. Notification.Service

Là dịch vụ xử lý thông báo.

Chức năng:
- Nhận sự kiện đặt vé từ RabbitMQ.
- Xử lý thông tin đặt vé thành công.
- Ghi nhận thông báo trong quá trình chạy dịch vụ.

### 4.4. Audit.Service

Là dịch vụ ghi nhận hoạt động của hệ thống.

Chức năng:
- Nhận sự kiện từ RabbitMQ.
- Ghi nhận các hoạt động liên quan đến đặt vé.
- Hỗ trợ theo dõi quá trình xử lý yêu cầu.

### 4.5. Booking.Contracts

Chứa các thành phần dùng chung giữa những dịch vụ, giúp thống nhất cấu trúc dữ liệu và thông điệp trao đổi.

## 5. Cơ chế giao tiếp và hàng đợi RabbitMQ

Hệ thống sử dụng RabbitMQ để hỗ trợ giao tiếp bất đồng bộ giữa các dịch vụ.

| Tên | Loại | Chức năng |
|---|---|---|
| `booking-requests` | Queue | Tiếp nhận yêu cầu đặt vé |
| `booking-results` | Queue | Trả kết quả xử lý đặt vé |
| `booking-events` | Fanout Exchange | Phát sự kiện đặt vé đến nhiều dịch vụ |
| `notification-queue` | Queue | Tiếp nhận sự kiện thông báo |
| `audit-queue` | Queue | Tiếp nhận sự kiện ghi nhật ký |

Hệ thống sử dụng hai mô hình truyền thông điệp:

- **Point-to-Point:** Yêu cầu đặt vé được gửi vào hàng đợi để BookingWorker tiếp nhận và xử lý.
- **Publish/Subscribe:** Sự kiện đặt vé được phát qua Fanout Exchange để Notification.Service và Audit.Service cùng nhận và xử lý độc lập.

## 6. Cấu trúc thư mục dự án

```text
DatVePhanTan/
│
├── src/
│   ├── TicketApi/
│   │   ├── Dockerfile
│   │   └── ...
│   │
│   ├── BookingWorker/
│   │   ├── Dockerfile
│   │   └── ...
│   │
│   ├── Notification.Service/
│   │   ├── Dockerfile
│   │   └── ...
│   │
│   └── Audit.Service/
│       ├── Dockerfile
│       └── ...
│
├── compose.yaml
├── global.json
├── DatVePhanTan.slnx
└── README.md
```

## 7. Chức năng hệ thống

- Hiển thị danh sách sự kiện.
- Xem thông tin chi tiết sự kiện.
- Gửi yêu cầu đặt vé.
- Xử lý đặt vé bất đồng bộ thông qua RabbitMQ.
- Theo dõi trạng thái đặt vé.
- Cập nhật trạng thái thông qua SignalR.
- Truy vấn dữ liệu thông qua REST API và GraphQL.
- Giao tiếp dịch vụ thông qua gRPC.
- Phát sự kiện đến nhiều dịch vụ bằng mô hình Publish/Subscribe.
- Triển khai các dịch vụ bằng Docker Compose.

## 8. Yêu cầu môi trường

Để chạy dự án, cần chuẩn bị:

- Windows 10/11.
- .NET SDK 10.0.403.
- Docker Desktop.
- Docker Compose.
- Git.

Kiểm tra phiên bản .NET:

```powershell
dotnet --version
```

Kiểm tra Docker:

```powershell
docker --version
docker compose version
```

## 9. Hướng dẫn chạy dự án bằng Docker

### Bước 1. Clone repository

```powershell
git clone https://github.com/tathuyquynh392-jpg/datvephantan.git
```

Di chuyển vào thư mục dự án:

```powershell
cd datvephantan
```

### Bước 2. Build các Docker image

```powershell
docker build -f src/TicketApi/Dockerfile -t datve-ticketapi:week8 .
docker build -f src/BookingWorker/Dockerfile -t datve-bookingworker:week8 .
docker build -f src/Notification.Service/Dockerfile -t datve-notification:week8 .
docker build -f src/Audit.Service/Dockerfile -t datve-audit:week8 .
```

### Bước 3. Khởi chạy hệ thống

```powershell
docker compose up -d
```

### Bước 4. Kiểm tra các container

```powershell
docker compose ps
```

### Bước 5. Kiểm tra log các dịch vụ

```powershell
docker compose logs --tail=50 ticketapi
docker compose logs --tail=50 bookingworker
docker compose logs --tail=50 notification
docker compose logs --tail=50 audit
```

## 10. Địa chỉ truy cập

Sau khi khởi chạy thành công, có thể truy cập:

| Thành phần | Địa chỉ |
|---|---|
| TicketApi | http://localhost:5284 |
| REST API – Danh sách sự kiện | http://localhost:5284/api/events |
| GraphQL | http://localhost:5284/graphql |
| gRPC | http://localhost:5285 |
| RabbitMQ Management | http://localhost:15673 |

Thông tin đăng nhập RabbitMQ trong môi trường demo:

```text
Username: datveuser
Password: datvepass123
```

**Lưu ý:** Tài khoản trên chỉ phục vụ môi trường thực hành, không sử dụng cho hệ thống triển khai thực tế.

## 11. Một số API kiểm tra

### Lấy danh sách sự kiện

```http
GET http://localhost:5284/api/events
```

### Xem thông tin một sự kiện

```http
GET http://localhost:5284/api/events/{id}
```

### Gửi yêu cầu đặt vé

```http
POST http://localhost:5284/api/bookings
Content-Type: application/json
```

Ví dụ dữ liệu:

```json
{
  "eventId": "EVENT_ID",
  "userId": "user01",
  "quantity": 2
}
```

### Xem thông tin đặt vé

```http
GET http://localhost:5284/api/bookings/{id}
```

*Lưu ý: Thay các giá trị EVENT_ID và id bằng mã thực tế được API trả về.*

## 12. Dừng hệ thống

Dừng các container:

```powershell
docker compose down
```

Nếu muốn xóa cả volume được khai báo trong Compose:

```powershell
docker compose down -v
```

## 13. Kết quả triển khai

Qua quá trình xây dựng và kiểm thử, hệ thống đã thực hiện được:

- Build và chạy các dịch vụ bằng Docker.
- Khởi chạy RabbitMQ và các dịch vụ liên quan.
- Gửi yêu cầu đặt vé thông qua TicketApi.
- BookingWorker tiếp nhận và xử lý yêu cầu bất đồng bộ.
- Trạng thái đặt vé được cập nhật từ Pending sang Confirmed khi xử lý thành công.
- Notification.Service nhận sự kiện đặt vé.
- Audit.Service nhận sự kiện và ghi nhận hoạt động.
- Các dịch vụ trao đổi thông điệp thông qua RabbitMQ.

## 14. Hạn chế và hướng phát triển

### Hạn chế

- Dữ liệu sự kiện và đặt vé hiện được lưu trong bộ nhớ, chưa sử dụng cơ sở dữ liệu bền vững.
- Khi TicketApi khởi động lại, dữ liệu nghiệp vụ trong bộ nhớ có thể bị mất.
- Dịch vụ thông báo hiện tập trung vào xử lý và ghi nhận thông tin, chưa tích hợp gửi email hoặc SMS thực tế.
- Chưa triển khai đầy đủ cơ chế xác thực và phân quyền người dùng.

### Hướng phát triển

- Tích hợp SQL Server hoặc PostgreSQL để lưu trữ dữ liệu.
- Bổ sung xác thực và phân quyền.
- Bổ sung cơ chế retry và Dead Letter Queue cho RabbitMQ.
- Tích hợp dịch vụ gửi email hoặc SMS.
- Bổ sung giám sát và ghi log tập trung.
- Nâng cao khả năng mở rộng và chịu lỗi của hệ thống.

## 15. Repository

GitHub: https://github.com/tathuyquynh392-jpg/datvephantan

---

**Đề tài:** Hệ thống đặt vé sự kiện phân tán  
**Môn học:** Phát triển ứng dụng phân tán  
**Nền tảng:** C# / .NET 10  
