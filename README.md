# CUSTOMER SUPPORT SYSTEM

## Đề tài 07 – Hệ thống hỗ trợ yêu cầu khách hàng

## 1. Giới thiệu

Xây dựng hệ thống hỗ trợ tiếp nhận và xử lý các yêu cầu của khách hàng. Hệ thống cho phép khách hàng tạo yêu cầu hỗ trợ, theo dõi trạng thái và nhận thông báo khi có thay đổi.

Các yêu cầu mới được gửi đến Assignment Worker để phân loại và phân công nhóm hoặc nhân viên xử lý.

## 2. Công nghệ sử dụng

- Ngôn ngữ: C#
- Nền tảng: .NET 10
- Backend: ASP.NET Core Minimal API
- Message Broker: RabbitMQ
- Realtime: SignalR
- Cơ sở dữ liệu: SQL Server
- ORM: Entity Framework Core
- Container: Docker
- Quản lý mã nguồn: Git và GitHub

## 3. Cấu trúc dự án

- AssignmentWorker: Tiếp nhận và phân loại, phân công yêu cầu.
- NotificationService: Gửi thông báo thời gian thực thông qua SignalR.
- SupportAPI: Tiếp nhận và quản lý yêu cầu hỗ trợ.
- SupportClient: Ứng dụng giao tiếp với hệ thống.
- docker-compose.yml: Cấu hình triển khai các dịch vụ bằng Docker.

## 4. Các chức năng chính

- Tạo yêu cầu hỗ trợ mới.
- Xem danh sách yêu cầu.
- Xem chi tiết yêu cầu.
- Phân loại và phân công yêu cầu.
- Cập nhật trạng thái yêu cầu.
- Gửi thông báo realtime.
- Lưu lịch sử thay đổi yêu cầu.

## 5. Tiến độ thực hiện

- **Tuần 1:** Khởi tạo bộ khung hệ thống và các project .NET 10.
- **Tuần 2:** Cấu hình SQL Server, Entity Framework Core và tạo bảng bằng Migration.
- **Tuần 3:** Xây dựng API quản lý yêu cầu hỗ trợ, triển khai chức năng tạo yêu cầu và lưu dữ liệu vào SQL Server.
- **Tuần 4:** Tích hợp RabbitMQ với AssignmentWorker và NotificationService. Xây dựng quy trình xử lý yêu cầu hỗ trợ theo kiến trúc bất đồng bộ. AssignmentWorker tiếp nhận yêu cầu từ RabbitMQ, phân loại và phân công nhân viên xử lý, sau đó cập nhật trạng thái yêu cầu trong SQL Server. NotificationService nhận thông tin từ RabbitMQ và gửi thông báo realtime thông qua SignalR đến SupportClient. Kiểm thử quy trình tạo yêu cầu, phân công nhân viên và nhận thông báo realtime.

## 6. Hướng dẫn chạy dự án

### Build dự án

```bash
dotnet build
```

### Chạy SupportAPI

```bash
dotnet run --project SupportAPI --urls http://localhost:5001
```

### Kiểm tra API

```text
http://localhost:5001
http://localhost:5001/test-db
```

### Chạy Docker Compose

```bash
docker compose up -d --build
```

### Kiểm tra container

```bash
docker compose ps
```

### Truy cập RabbitMQ Management

Mở trình duyệt và truy cập:

```text
http://localhost:15672/
```

Đăng nhập bằng tài khoản RabbitMQ đã cấu hình trong Docker Compose.

Tại giao diện RabbitMQ Management, kiểm tra trạng thái RabbitMQ, các hàng đợi và quá trình gửi, nhận message giữa SupportAPI, AssignmentWorker và NotificationService.

## 7. Repository

GitHub: CustomerSupportSystem