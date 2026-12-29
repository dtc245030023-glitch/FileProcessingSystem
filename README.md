# Hệ Thống Xử Lý Tệp Bất Đồng Bộ (FileProcessingSystem)

Dự án bài tập môn **Phát triển ứng dụng phân tán**. Xây dựng hệ thống xử lý tệp bất đồng bộ bằng C# (.NET 10).

## Kiến trúc hệ thống (Mục tiêu)

Máy khách → FileApi → RabbitMQ → ProcessingWorker → Cơ sở dữ liệu / Lưu trữ tệp → Máy khách

## Công nghệ sử dụng

- Ngôn ngữ: C# (.NET 10).
- API: ASP.NET Core Minimal API.
- Hệ thống trung gian truyền tin: RabbitMQ.
- Xử lý nền: .NET Worker Service.
- Cơ sở dữ liệu: SQLite (Entity Framework Core).
- Kiểm thử API: Postman.
- Quản lý mã nguồn: Git & GitHub.
- Hạ tầng: Docker & Docker Compose.

## Tiến độ thực hiện (Cập nhật ngày: 24/12/2026)

### Đã hoàn thành

- Cài đặt và cấu hình môi trường .NET 10.
- Khởi tạo Solution và các dự án: FileApi, ProcessingWorker, FileProcessing.Shared.
- Xây dựng API kiểm tra trạng thái `GET /health`.
- Xây dựng API tải lên tập tin `POST /files`.
- Lưu file upload vào thư mục Storage.
- Tạo mô hình `FileJob.cs`.
- Tích hợp RabbitMQ để xử lý bất đồng bộ.
- Xây dựng ProcessingWorker nhận và xử lý tệp.
- Tích hợp SQLite và Entity Framework Core để lưu thông tin Job.
- Cập nhật trạng thái Job trong quá trình xử lý.
- Kiểm thử quy trình tải tệp và xử lý tệp.
- Xây dựng các API truy vấn Job và lấy kết quả xử lý tệp.
- Docker hóa các dịch vụ bằng Dockerfile.
- Xây dựng Docker Compose để chạy toàn bộ hệ thống.
- Kiểm thử hệ thống chạy bằng Docker Compose thành công.

### Đang thực hiện / Chưa thực hiện

- Kiểm thử và hoàn thiện toàn bộ hệ thống.
- Hoàn thiện tài liệu, báo cáo và chuẩn bị demo.

## 🎯 Mục tiêu

Hoàn thiện hệ thống xử lý tệp bất đồng bộ, đảm bảo tải lên tệp, tạo Job, xử lý thông tin qua RabbitMQ và Worker, lưu trữ cũng như trả kết quả cho người dùng.

**GitHub:** https://github.com/dtc245030023-glitch/FileProcessingSystem
