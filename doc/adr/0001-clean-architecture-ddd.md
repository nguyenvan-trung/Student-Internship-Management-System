# ADR-0001: Clean Architecture và DDD cho Backend ASP.NET Core Web API

- **Trạng thái:** Đã chốt
- **Ngày:** 2026-12-14

## Bối cảnh

Hệ thống Quản lý Thực tập Sinh viên là một ứng dụng **Web** tách biệt Frontend và Backend. Hệ thống có nhiều quy tắc phức tạp về kỳ thực tập, vị trí, hồ sơ, 4 máy trạng thái, chỉ tiêu đồng thời (`Quota`), xác nhận đợt thực tập, nhật ký tiến độ và tính điểm đánh giá. Nếu đặt toàn bộ quy tắc trong controller hoặc truy vấn database sẽ rất khó kiểm thử đơn vị/tích hợp và dễ sinh trạng thái dữ liệu sai.

## Quyết định

Dùng **Clean Architecture** để hướng toàn bộ dependency vào tầng `Domain`, kết hợp **Domain-Driven Design (DDD)** để mô hình hóa nghiệp vụ trong Backend **ASP.NET Core Web API**. Phần **Frontend Web** (React/Next.js/Vue deploy trên Vercel) tách độc lập và giao tiếp với Backend qua HTTPS/JSON + CORS + JWT Bearer.

Các aggregate root cốt lõi:
- `InternshipPeriod`: thời gian, hạn nộp, `MaxApplicationsPerStudent` và vòng đời `Draft`/`Open`/`Closed`/`Archived`.
- `InternshipOpportunity`: yêu cầu, `Quota`, `AcceptedCount` (`xmin` concurrency) và vòng đời `Draft`/`Published`/`Closed`.
- `Application`: hồ sơ của sinh viên cho một vị trí; bảo vệ vòng đời `Draft`/`Submitted`/`UnderReview`/`Accepted`/`Rejected`/`Withdrawn`.
- `Placement`: đợt thực tập hình thành khi hồ sơ `Accepted`; bảo vệ vòng đời `PendingConfirmation`/`InProgress`/`AwaitingEvaluation`/`Completed`/`Cancelled`.
- `ProgressEntry` và `Evaluation`: tách thành aggregate độc lập tham chiếu `PlacementId`; `Evaluation` tự tính `TotalScore` và `Outcome`.

## Quy tắc dependency

```text
Web Frontend (Vercel / localhost) --HTTPS/JSON + CORS--> StudentSystem.Api
                                                               │
                                                               ▼
                           StudentSystem.Application ◄── StudentSystem.Infrastructure
                                       │
                                       ▼
                              StudentSystem.Domain
```

- `Domain` không tham chiếu ASP.NET Core, EF Core, Npgsql hay bất kỳ thư viện hạ tầng nào.
- `Application` tham chiếu `Domain`; định nghĩa các **Interface (Port)** (`I*Repository`, `IUnitOfWork`, `ICurrentUser`, `IClock`, `IJwtTokenGenerator`, `IPasswordHasher`), **Application Services** (`I*Service` / `*Service`) và **Validators**.
- `Infrastructure` tham chiếu `Application` và `Domain`; triển khai (implement) toàn bộ Interface bằng EF Core + Npgsql (Neon PostgreSQL), ASP.NET Core Identity PasswordHasher và JWT.
- `Api` là composition root: nhận HTTP Request DTO, xác thực/phân quyền (JWT + Policies + CORS), gọi `Application Service` và trả Response DTO / `ApiErrorResponse`.

## Lựa chọn khác đã cân nhắc

- **CRUD nhiều tầng đơn giản (Controller gọi thẳng DbContext):** nhanh lúc đầu nhưng khó mock/unit test và quy tắc chuyển trạng thái dễ bị lặp/vỡ khi nghiệp vụ tăng.
- **Microservices:** tốn chi phí hạ tầng, vận hành và phức tạp không cần thiết cho quy mô đồ án.
- **Desktop WPF client:** khó phân phối cho nhiều người dùng cùng truy cập online; chuyển sang Web App giúp deploy public miễn phí (Vercel + Render/Azure + Neon).

## Hệ quả

- Cấu trúc rõ ràng, chuẩn mực cho Backend ASP.NET Core (tách bạch DTO, Interface, Service, Repository, Domain, Infrastructure).
- Domain và Application có thể viết Unit Test chạy tức thì không cần DB; Infrastructure và API kiểm thử tích hợp với PostgreSQL thật.
- Tách rời hoàn toàn Frontend và Backend thông qua hợp đồng OpenAPI/Swagger, dễ phân công công việc trong nhóm.
