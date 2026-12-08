# Bộ tài liệu Student Internship Management System

Bộ tài liệu này mô tả định hướng xây dựng hệ thống quản lý thực tập, giao diện, API và kiểm thử. Đây là tài liệu đề xuất; nội dung nghiệp vụ bên dưới chưa đồng nghĩa tính năng đã được triển khai.

## Hiện trạng quan sát từ repository

- `StudentSystem.api`: ASP.NET Core Web API, .NET 9, có cấu hình Controllers và OpenAPI trong môi trường Development.
- `Web`: ứng dụng giao diện desktop WPF trên .NET 9 Windows; đây là client chính theo quyết định của nhóm.
- Project `src/StudentSystem.Infrastructure` dùng .NET 10 và chứa mô hình lưu trữ EF Core, provider Npgsql và migration PostgreSQL. Hướng dẫn chạy ở [ERD và migration](09-database-erd.md#chạy-migration).
- API hiện có dùng endpoint mẫu. Tích hợp CSDL, xác thực và nghiệp vụ qua API thuộc phần triển khai backend.

## Công nghệ đích đề xuất

- Client: WPF trên Windows; API: ASP.NET Core Web API trên .NET 10 LTS.
- Database: PostgreSQL qua EF Core/Npgsql.
- Hosting tham khảo: Azure App Service cho API + Azure Database for PostgreSQL; Cloudflare DNS/proxy tùy chọn. WPF được build thành gói cài/chạy trên Windows, không host như website.
- .NET 9 trong repo hết hỗ trợ ngày 09-11-2026; cần nâng trước khi public. Kiến trúc chi tiết ở [02-technical-design.md](02-technical-design.md).

## Đọc tài liệu

1. [Nghiệp vụ và yêu cầu](01-business-requirements.md): đối tượng sử dụng, quy trình, phạm vi và tiêu chí chấp nhận.
2. [Kiến trúc và công nghệ](02-technical-design.md): hiện trạng, kiến trúc đích đề xuất, API, dữ liệu và bảo mật.
3. [Đặc tả thiết kế UX/UI](03-ui-ux-design.md): cấu trúc màn hình desktop WPF, trạng thái giao diện và khả năng truy cập.
4. [Chiến lược kiểm thử và CI/CD](04-testing-and-delivery.md): ma trận kiểm thử, pipeline và các mức phát hành.
5. [Hướng dẫn người dùng và phát triển](05-user-and-developer-guide.md): hướng dẫn chạy, sử dụng và quy ước cập nhật tài liệu.
6. [Định hướng hợp đồng API](06-api-contract.md): DTO cần có, quy tắc endpoint, dữ liệu, lỗi và ví dụ hợp đồng.
7. [Cấu trúc project và trách nhiệm từng phần](07-project-structure.md): cây file, roles, layer, interfaces, services, DTO và test.
8. [ADR-0001: Clean Architecture và DDD](adr/0001-clean-architecture-ddd.md): quyết định kiến trúc và lý do.
9. [Backlog và phân công nhóm](08-team-backlog.md) theo bốn vai trò, phụ thuộc và tiêu chí nghiệm thu.
10. [ERD và migration cơ sở dữ liệu](09-database-erd.md) cho PostgreSQL, gồm quan hệ, khóa và hướng dẫn áp dụng migration.

Từ vựng nghiệp vụ dùng chung nằm tại [GLOSSARY.md](../GLOSSARY.md).

## Cách hiểu các mức độ

- **Hiện trạng**: đọc thấy trong mã nguồn/cấu hình hiện tại.
- **Đề xuất**: hướng thiết kế để nhóm xem xét và thống nhất trước khi triển khai.
- **Cần xác nhận**: phụ thuộc quy định của trường, yêu cầu giảng viên, hoặc hạ tầng thật.

Các tài liệu này không khẳng định hệ thống đã có đủ chức năng hay đã được triển khai công khai. Cập nhật chúng khi có quyết định hoặc thay đổi thực tế.
