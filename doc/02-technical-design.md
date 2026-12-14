# Kiến trúc và công nghệ (Web App — Backend ASP.NET Core)

**Trạng thái:** Bản chốt kiến trúc cho hệ thống Web tách biệt Frontend/Backend. Phạm vi triển khai hiện tại tập trung hoàn thiện **Backend ASP.NET Core Web API** và **Cơ sở dữ liệu PostgreSQL (Neon)**; phần **Frontend Web** được tách riêng để tích hợp qua REST API + OpenAPI/Swagger.

## 1. Hiện trạng repository

| Thành phần | Bằng chứng hiện có | Kế hoạch chuyển đổi |
|---|---|---|
| Backend API | `StudentSystem.api`, ASP.NET Core Web API, .NET 9; Controllers và OpenAPI mẫu | Nâng lên **.NET 10 LTS** (hoặc giữ .NET 9 nếu máy/CI chưa cài .NET 10), tách thành 4 project Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`). |
| Client cũ trong repo | Thư mục `Web` hiện là template WPF mẫu chưa có nghiệp vụ | **Không sử dụng WPF**; chuyển hẳn sang kiến trúc **Web Frontend** tách rời (React/Next.js/Vue deploy trên Vercel/Cloudflare Pages) gọi API qua HTTPS + CORS. |
| Dữ liệu | Chưa cấu hình database/migration | Gắn **PostgreSQL** qua EF Core + Npgsql; chạy Docker local khi phát triển và **Neon PostgreSQL (Free Tier)** khi deploy online. |
| Kiểm thử/CI | Chưa có project test hoặc GitHub Actions | Tạo 4 project test (Domain, Application, Infrastructure Integration, API Integration) và pipeline GitHub Actions. |

> **Lưu ý vòng đời .NET:** .NET 9 hết hỗ trợ vào **09-11-2026**; khuyến nghị nâng lên **.NET 10 LTS** (hỗ trợ đến 13-11-2028) khi bắt đầu dựng solution mới.

## 2. Công nghệ đích tối ưu chi phí ($0/tháng cho đồ án)

| Lớp | Công nghệ lựa chọn | Lý do / Ghi chú |
|---|---|---|
| **Backend API** | **ASP.NET Core Web API (.NET 10 LTS)** | Hiệu năng cao, mạnh về Clean Architecture, DI, EF Core, OpenAPI, JWT Auth và kiểm thử tích hợp (`WebApplicationFactory`). |
| **ORM** | **Entity Framework Core + Npgsql** | Hỗ trợ đầy đủ PostgreSQL (`timestamptz`, partial unique index, `xmin` optimistic concurrency, migrations). |
| **Database** | **Neon PostgreSQL (Serverless)** *(hoặc Docker Postgres local)* | Free Tier miễn phí (0.5 GB storage, tự động SSL, hỗ trợ **Database Branching** cực tiện để tách nhánh `main` và `dev`/`test`). |
| **Hosting Backend** | **Render (Free Web Service với Docker)** *hoặc* **Azure App Service (Azure for Students)** | Render chạy thẳng multi-stage `Dockerfile` với giá **$0/tháng**; Azure for Students tặng **$100 credit miễn phí** cho sinh viên (không cold-start trên gói B1). |
| **Hosting Frontend** *(phần tách riêng)* | **Vercel (Free Hobby)** *hoặc* **Cloudflare Pages (Free)** | Deploy SPA/Next.js tự động từ GitHub, HTTPS miễn phí, CDN toàn cầu. |
| **File Storage** *(Giai đoạn 2)* | **Cloudflare R2 (Free 10 GB/tháng, 0 phí egress)** | Tương thích S3 API, không tốn phí băng thông tải xuống CV/minh chứng. |
| **CI/CD** | **GitHub Actions** | Miễn phí cho public repo (2.000 phút/tháng cho private repo): build, chạy test, kiểm tra migration, deploy tự động. |

Chi tiết bảng so sánh chi phí các nền tảng (Neon, Supabase, Render, Azure, Railway, Vercel, AWS) và hướng dẫn deploy từng bước xem tại [09-deployment-and-cloud-guide.md](09-deployment-and-cloud-guide.md).

## 3. Sơ đồ kiến trúc triển khai Web App

```text
Người dùng (Trình duyệt Web trên máy tính / điện thoại)
   │
   ▼ HTTPS
Frontend Web App (Vercel / Cloudflare Pages — phần tách riêng)
   │  HTTPS + JSON + Authorization: Bearer <JWT> (CORS)
   ▼
Backend ASP.NET Core Web API (Render Docker / Azure App Service)
   ├── Middleware: CORS -> ExceptionHandling -> Auth JWT -> Authorization
   ├── Controllers (Contracts/DTOs)
   ├── Application Layer (Services, Validators, Interfaces/Ports)
   ├── Domain Layer (Aggregates, 4 State Machines, Business Rules)
   └── Infrastructure Layer (EF Core Npgsql, Repositories, JWT, Seed)
          │  TLS/SSL (sslmode=require)
          ▼
Neon PostgreSQL (Serverless Cloud Database)
          │
          ▼ (Giai đoạn 2)
Cloudflare R2 / Azure Blob Storage (Lưu CV & minh chứng)
```

## 4. Cơ chế xác thực, phiên làm việc & CORS (Web Frontend ↔ API)

- **Cơ chế xác thực:** **JWT Bearer (Access Token ngắn hạn 15–30 phút)** + **Refresh Token (7 ngày)** có lưu hash (SHA-256) trong bảng `RefreshTokens` ở PostgreSQL để hỗ trợ **token rotation** và **thu hồi ngay lập tức** khi đăng xuất hoặc khi Admin khóa tài khoản (`IsActive = false`).
- **Tích hợp với Web Frontend:**
  - Access Token giữ trong bộ nhớ ứng dụng Web (`in-memory`); Refresh Token có thể gửi qua JSON body (đơn giản cho MVP/Swagger test) hoặc khuyến nghị nâng cấp sang `HttpOnly; Secure; SameSite=None` cookie khi deploy production để chống XSS.
  - Khi API trả `401 Unauthorized`, Frontend interceptor gọi `POST /api/v1/auth/refresh` một lần (dùng hàng đợi tránh gọi song song); nếu thất bại thì xóa phiên và chuyển về trang `/login`.
- **Cấu hình CORS (Bắt buộc cho Web):**
  - Không dùng `AllowAnyOrigin()` kết hợp `AllowCredentials()`.
  - Đọc whitelist từ cấu hình `Cors:AllowedOrigins` (ví dụ `http://localhost:5173`, `http://localhost:3000`, `https://your-app.vercel.app`).
- **Mật khẩu:** Hash phía server bằng `ASP.NET Core Identity` (`PasswordHasher<User>` — PBKDF2); không bao giờ tự viết thuật toán hash.

## 5. Thiết kế dữ liệu cốt lõi và ràng buộc đồng thời (PostgreSQL)

Mô hình dữ liệu tối thiểu tương ứng với các aggregate trong Domain (khớp 100% với đặc tả MVP trong [01-business-requirements.md](01-business-requirements.md) và ERD trong [08-system-diagrams.md](08-system-diagrams.md); cột `DepartmentId` thuộc Giai đoạn 2 nên chưa thêm ở MVP):

```text
Users (Id, Email, FullName, PasswordHash, Role, IsActive, CreatedAtUtc)
  │
  ├──< Applications (Id, PeriodId, StudentId, OpportunityId, Status, CoverLetter,
  │                  ReviewReason, SubmittedAtUtc, ReviewedAtUtc, ReviewedById)
  │       │ (1-0..1 khi Accepted)
  │       └── Placements (Id, ApplicationId, PeriodId, StudentId, OpportunityId,
  │                       SupervisorId, SupervisorName, SupervisorContact,
  │                       Status, CancelReason, ConfirmedAtUtc, CompletedAtUtc)
  │               ├──< ProgressEntries (Id, PlacementId, EntryDate, WorkSummary,
  │               │                     HoursSpent, Feedback, FeedbackById, FeedbackAtUtc)
  │               └──  Evaluations (Id, PlacementId, EvaluatorId, AttitudeScore,
  │                                 TechnicalScore, ReportingScore, TotalScore,
  │                                 Outcome, Comments, EvaluatedAtUtc)  [1-0..1 ở MVP]
  │
InternshipPeriods (Id, Name, StartDateUtc, EndDateUtc, ApplicationDeadlineUtc,
                   MaxApplicationsPerStudent, Status, CreatedAtUtc)
  └──< InternshipOpportunities (Id, PeriodId, Title, Organization, Location, Field,
                                Description, Requirements, Quota, AcceptedCount,
                                Status, RowVersion/xmin)

AuditLogs (Id, ActorId, EntityType, EntityId, Action, Reason, CreatedAtUtc)
RefreshTokens (Id, UserId, TokenHash, ExpiresAtUtc, RevokedAtUtc, ReplacedByTokenHash)
```

**Các ràng buộc bảo vệ tính toàn vẹn ở mức database:**
- **Chống nộp trùng vị trí:** Partial unique index trên `Applications(StudentId, OpportunityId)` với điều kiện `Status IN ('Draft', 'Submitted', 'UnderReview', 'Accepted')`. Hồ sơ đã `Withdrawn` hoặc `Rejected` không nằm trong index nên sinh viên được phép tạo/nộp lại khi kỳ còn mở.
- **Chống tạo trùng đợt thực tập theo hồ sơ:** Unique index trên `Placements(ApplicationId)`.
- **Bảo đảm tối đa 1 đợt thực tập hoạt động mỗi kỳ cho 1 sinh viên:** Partial unique index trên `Placements(StudentId, PeriodId)` với điều kiện `Status IN ('InProgress', 'AwaitingEvaluation', 'Completed')`.
- **Bảo đảm duy nhất 1 phiếu đánh giá mỗi đợt thực tập (MVP):** Unique index trên `Evaluations(PlacementId)`.
- **Bảo toàn chỉ tiêu & chống vượt chỉ tiêu khi duyệt/hủy đồng thời:**
  - Check constraint `AcceptedCount >= 0 AND AcceptedCount <= Quota` và `Quota > 0` trên `InternshipOpportunities`.
  - Dùng optimistic concurrency của PostgreSQL (`xmin` system column cấu hình qua EF Core `IsRowVersion()`) trên `InternshipOpportunities` trong cùng transaction khi duyệt `Accepted` (`AcceptedCount + 1`, tự đóng nếu đạt `Quota`) hoặc hủy `Placement` từ `PendingConfirmation` (`AcceptedCount - 1`); trả `409 Conflict` nếu xảy ra xung đột đồng thời.
- **Bất biến nhật ký nghiệp vụ:** `AuditLogs` chỉ cho phép `INSERT` và `SELECT` ở tầng ứng dụng.
- **Thời gian:** Mọi cột thời gian lưu `timestamptz` (UTC); API trả về định dạng ISO 8601 (`Z`).

## 6. Bảo mật và vận hành Backend

- Bắt buộc HTTPS trên môi trường cloud; kết nối Neon PostgreSQL luôn bật `SSL Mode=Require`.
- Secrets (`ConnectionStrings__DefaultConnection`, `Jwt__SecretKey`) cấu hình bằng `dotnet user-secrets` ở local và Environment Variables ở Render/Azure; **tuyệt đối không commit vào git**.
- Kiểm tra quyền sở hữu dữ liệu (chống IDOR) trong mọi `ApplicationService` trước khi trả dữ liệu hoặc cập nhật.
- Validate dữ liệu bằng `FluentValidation`; chặn over-posting nhờ tách biệt Request DTO và Domain Entity.
- Endpoint `/health` kiểm tra sống của API và kết nối DB để nền tảng deploy theo dõi trạng thái.
- Log cấu trúc (Structured Logging) có `TraceId`; không ghi mật khẩu, JWT hay connection string vào log.

## 7. Cấu hình môi trường

| Môi trường | Database | Mục đích |
|---|---|---|
| **Local** | Docker PostgreSQL hoặc Neon branch `dev` | Phát triển cá nhân & chạy thử Swagger/Scalar |
| **CI (GitHub Actions)** | PostgreSQL service container trong CI | Tự động build, chạy Unit Test & Integration Test trên mỗi PR |
| **Staging / Demo Public** | **Neon PostgreSQL (`main` branch)** | Deploy Backend lên Render/Azure, nối Frontend trên Vercel cho giảng viên & mọi người dùng thử |
