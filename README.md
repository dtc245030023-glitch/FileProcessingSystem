# Hệ Thống Xử Lý Tệp Bất Đồng Bộ (FileProcessingSystem)

Dự án bài tập môn **Phát triển ứng dụng phân tán**. Xây dựng hệ thống xử lý tệp bất đồng bộ sử dụng C# (.NET 10).

## 🏗️ Kiến trúc hệ thống (Mục tiêu)

Client → FileApi → RabbitMQ → ProcessingWorker → Database / File Storage → Client

## 🛠️ Công nghệ sử dụng

- Ngôn ngữ: C# (.NET 10).
- API: ASP.NET Core Minimal API.
- Message Broker: RabbitMQ.
- Background Processing: .NET Worker Service.
- Cơ sở dữ liệu: PostgreSQL.
- Kiểm thử API: Postman.
- Quản lý mã nguồn: Git & GitHub.
- Hạ tầng: Docker & Docker Compose.

## 📈 Tiến độ thực hiện (Cập nhật ngày: 08/12/2026)

### ✅ Đã hoàn thành

- Cài đặt và cấu hình môi trường .NET 10.
- Khởi tạo Solution và các project: FileApi, ProcessingWorker, FileProcessing.Shared.
- Xây dựng API kiểm tra hệ thống `/health`.
- Xây dựng API upload file `POST /files`.
- Lưu file upload vào thư mục Storage.
- Tạo model `FileJob.cs`.
- Kiểm thử upload file thành công bằng Postman.
- Tạo GitHub Repository và push mã nguồn.

### ⏳ Đang thực hiện / Chưa làm

- Xây dựng API tạo và quản lý Job.
- Tích hợp RabbitMQ để xử lý bất đồng bộ.
- Xây dựng Worker nhận và xử lý file.
- Tích hợp PostgreSQL để lưu thông tin Job.
- Xây dựng API trả kết quả xử lý.
- Docker hóa các service bằng Dockerfile và Docker Compose.
- Kiểm thử, hoàn thiện tài liệu và báo cáo.

## 🎯 Mục tiêu

Hoàn thiện hệ thống xử lý tệp bất đồng bộ, đảm bảo upload file, tạo Job, xử lý thông qua RabbitMQ và Worker, lưu trữ cũng như trả kết quả cho người dùng.

**GitHub:** https://github.com/dtc245030023-glitch/FileProcessingSystem
