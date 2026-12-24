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

## Tiến độ thực hiện (Cập nhật ngày: 29/12/2026)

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
- Hoàn thành Week 5 với các API truy vấn Job và lấy kết quả xử lý tệp.
- Hoàn thành Week 6: Docker hóa hệ thống và chạy thành công bằng Docker Compose.

### Hoàn thành Week 5

- Xây dựng `GET /jobs`: lấy danh sách công việc, sắp xếp theo thời gian tạo mới nhất.
- Xây dựng `GET /jobs/{id}`: xem trạng thái và thông tin chi tiết của Job.
- Xây dựng `GET /files/{id}/result`: lấy kết quả xử lý tệp.
- Xử lý các trường hợp phản hồi HTTP `400`, `404`, `202`, `200`.
- Hỗ trợ kiểm tra và trả về trạng thái `Pending`, `Processing`, `Completed`, `Failed`.
- Kiểm thử kết quả xử lý thành công và trường hợp xử lý thất bại.
- Build toàn bộ Solution thành công, không có cảnh báo và lỗi trong lần build kiểm tra bằng thư mục đầu ra riêng.
- Commit Week 5 đã được đẩy lên GitHub.

### Hoàn thành Week 6

- Tạo `.dockerignore` để loại trừ mã nguồn Git, thư mục build, dữ liệu cục bộ và tệp bí mật khỏi build context.
- Tạo Dockerfile cho FileApi và ProcessingWorker (build multi-stage, chạy bằng user không phải root).
- Tạo `docker-compose.yml` gồm ba service: RabbitMQ, FileApi và Worker, có healthcheck cho RabbitMQ và volume dùng chung.
- Build thành công hai Docker image: `fileprocessingsystem-fileapi` và `fileprocessingsystem-worker`.
- Khởi chạy thành công ba service `rabbitmq`, `fileapi`, `worker`; RabbitMQ đạt trạng thái healthy.
- Kiểm tra `GET /health` thành công (HTTP `200 OK`, trạng thái `Healthy`).
- Kiểm tra upload file thành công (`POST /files`, HTTP `201 Created`).
- Kiểm tra tạo Job, RabbitMQ nhận message, Worker xử lý và Job chuyển sang trạng thái `Completed`.
- Kiểm tra API lấy kết quả xử lý thành công (`GET /files/{id}/result`, trả về SHA-256 và kích thước tệp).

### Đang thực hiện / Chưa thực hiện

- Kiểm thử và hoàn thiện toàn bộ hệ thống.
- Hoàn thiện tài liệu, báo cáo và chuẩn bị demo.

## 🎯 Mục tiêu

Hoàn thiện hệ thống xử lý tệp bất đồng bộ, đảm bảo tải lên tệp, tạo Job, xử lý thông tin qua RabbitMQ và Worker, lưu trữ cũng như trả kết quả cho người dùng.

**GitHub:** https://github.com/dtc245030023-glitch/FileProcessingSystem
