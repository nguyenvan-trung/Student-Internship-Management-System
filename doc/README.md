# Bộ tài liệu Student Internship Management System (Web App)

Bộ tài liệu này bao phủ trọn vẹn quy trình xây dựng một ứng dụng **Web Quản lý Thực tập Sinh viên** từ đầu đến cuối — từ **SRS & Use Case**, **Sơ đồ UML/ERD**, **Kiến trúc Backend ASP.NET Core (Clean Architecture + DDD)**, **Hợp đồng API**, **Chiến lược kiểm thử** cho đến **gắn Database Neon PostgreSQL & Deploy Public chi phí tối ưu ($0/tháng)**.

## Phân công phạm vi

- **Backend (Trọng tâm triển khai):** ASP.NET Core Web API (.NET 10 LTS / Clean Architecture + DDD) + PostgreSQL (Neon) + Swagger/OpenAPI + Unit/Integration Tests + Docker Deploy (Render / Azure for Students).
- **Frontend (Tách riêng để tích hợp sau):** Web Application (React/Next.js/Vue deploy trên Vercel/Cloudflare Pages) gọi Backend qua HTTPS + JWT + CORS theo đúng hợp đồng API tại [06-api-contract.md](06-api-contract.md).

## Mục lục tài liệu (Đọc theo đúng trình tự từ đầu đến cuối)

1. **[GLOSSARY.md](../GLOSSARY.md)** — Từ vựng nghiệp vụ dùng chung xuyên suốt tài liệu, API và mã nguồn.
2. **[01-business-requirements.md](01-business-requirements.md)** — **SRS & Đặc tả Use Case**: tổng quan, phân quyền, 4 máy trạng thái, yêu cầu chức năng (FR-01..FR-10), công thức chấm điểm, 9 quy tắc nghiệp vụ (BR-01..BR-09) và đặc tả chi tiết UC-01..UC-09.
3. **[08-system-diagrams.md](08-system-diagrams.md)** — **Trọn bộ Sơ đồ hệ thống (Mermaid)**: Use Case Diagram, 4 State Diagrams, Activity Diagrams, Sequence Diagrams, ERD (PostgreSQL) và Class Diagram (Clean Architecture).
4. **[02-technical-design.md](02-technical-design.md)** — **Kiến trúc & Công nghệ Web**: stack tối ưu chi phí, kiến trúc Web + API + Neon, xác thực JWT + Refresh Token + CORS, thiết kế DB và ràng buộc đồng thời (`xmin`, partial unique indexes).
5. **[07-project-structure.md](07-project-structure.md)** — **Thiết kế chi tiết Backend ASP.NET Core**: cây thư mục 4 tầng, hệ thống kế thừa (`Entity`/`AggregateRoot`/`DomainException`), bảng đầy đủ **Interface → Implementation**, **Services**, **Repositories**, **DTOs**, **Validators**, **DI** và **Test Projects**.
6. **[06-api-contract.md](06-api-contract.md)** — **Hợp đồng API bàn giao cho Frontend**: toàn bộ danh mục endpoint, quyền truy cập, DTO, CORS và ví dụ request/response JSON.
7. **[03-ui-ux-design.md](03-ui-ux-design.md)** — **Đặc tả UX/UI Web Responsive**: cấu trúc màn hình và trạng thái giao diện làm đầu vào cho phía Frontend.
8. **[04-testing-and-delivery.md](04-testing-and-delivery.md)** — **Chiến lược kiểm thử & CI/CD**: ma trận kiểm thử 4 tầng (Domain, Application, PostgreSQL Integration, API Integration), truy vết FR ↔ Test và pipeline GitHub Actions.
9. **[05-user-and-developer-guide.md](05-user-and-developer-guide.md)** — **Hướng dẫn người dùng & lập trình viên Backend**: cách chạy local, user-secrets, migration và test API.
10. **[09-deployment-and-cloud-guide.md](09-deployment-and-cloud-guide.md)** — **Hướng dẫn gắn Neon DB & Deploy Public ($0/tháng)**: so sánh chi phí nền tảng (Neon, Render, Azure for Students, Vercel, Cloudflare R2), multi-stage `Dockerfile`, biến môi trường, CORS và checklist bàn giao.
11. **[adr/0001-clean-architecture-ddd.md](adr/0001-clean-architecture-ddd.md)** — **ADR-0001**: lý do chọn Clean Architecture + DDD cho Backend ASP.NET Core Web API.
