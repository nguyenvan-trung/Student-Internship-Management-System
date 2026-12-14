# Kiến trúc & Cấu trúc Backend ASP.NET Core (Clean Architecture + DDD)

Tài liệu này là **bản thiết kế chi tiết cho phần Backend ASP.NET Core Web API** — chia rõ từng tầng, từng vùng trách nhiệm, cây thư mục, hệ thống kế thừa (`Entity`/`AggregateRoot`/`Exception`), toàn bộ **Interface → Implementation**, **Service**, **Repository**, **DTO**, **Validator**, **Middleware**, **Dependency Injection** và **Test**. Phần Frontend Web được tách độc lập (giao tiếp qua RESTful API + OpenAPI/Swagger).

---

## 1. Cây thư mục Solution Backend

```text
Student-Internship-Management-System/
├── StudentInternship.sln
├── Dockerfile                         # Multi-stage Docker build để deploy Render/Azure/VPS
├── .dockerignore
├── GLOSSARY.md
├── doc/
├── src/
│   ├── StudentSystem.Domain/          # TẦNG 1: Nghiệp vụ thuần túy (0 phụ thuộc thư viện ngoài)
│   │   ├── Common/
│   │   │   ├── Entity.cs              # Base class chứa Guid Id & Equals
│   │   │   ├── AggregateRoot.cs       # Kế thừa Entity, đánh dấu gốc aggregate
│   │   │   └── Exceptions/
│   │   │       ├── DomainException.cs
│   │   │       ├── BusinessRuleException.cs
│   │   │       ├── InvalidStateTransitionException.cs
│   │   │       ├── NotFoundException.cs
│   │   │       ├── ForbiddenException.cs
│   │   │       └── ConflictException.cs
│   │   ├── Users/
│   │   │   ├── User.cs
│   │   │   ├── UserRole.cs            # Student, InternshipCoordinator, SystemAdministrator, CompanySupervisor
│   │   │   └── RefreshToken.cs
│   │   ├── InternshipPeriods/
│   │   │   ├── InternshipPeriod.cs
│   │   │   ├── InternshipPeriodStatus.cs  # Draft, Open, Closed, Archived
│   │   │   └── PeriodDateRange.cs         # Value Object kiểm tra StartDate < EndDate
│   │   ├── Opportunities/
│   │   │   ├── InternshipOpportunity.cs
│   │   │   └── InternshipOpportunityStatus.cs # Draft, Published, Closed
│   │   ├── Applications/
│   │   │   ├── Application.cs
│   │   │   └── ApplicationStatus.cs       # Draft, Submitted, UnderReview, Accepted, Rejected, Withdrawn
│   │   ├── Placements/
│   │   │   ├── Placement.cs
│   │   │   └── PlacementStatus.cs         # PendingConfirmation, InProgress, AwaitingEvaluation, Completed, Cancelled
│   │   ├── Progress/
│   │   │   └── ProgressEntry.cs
│   │   ├── Evaluations/
│   │   │   ├── Evaluation.cs
│   │   │   ├── EvaluationOutcome.cs       # Pass, Fail
│   │   │   └── EvaluationScores.cs        # Value Object tính TotalScore & Outcome
│   │   └── Audit/
│   │       └── AuditLog.cs
│   │
│   ├── StudentSystem.Application/     # TẦNG 2: Điều phối Use Case, Interfaces (Ports) & Services
│   │   ├── DependencyInjection.cs     # services.AddApplication()
│   │   ├── Abstractions/              # Các Interface (Port) do Infrastructure triển khai
│   │   │   ├── Persistence/
│   │   │   │   ├── IUnitOfWork.cs
│   │   │   │   ├── IUserRepository.cs
│   │   │   │   ├── IRefreshTokenRepository.cs
│   │   │   │   ├── IInternshipPeriodRepository.cs
│   │   │   │   ├── IOpportunityRepository.cs
│   │   │   │   ├── IApplicationRepository.cs
│   │   │   │   ├── IPlacementRepository.cs
│   │   │   │   ├── IProgressEntryRepository.cs
│   │   │   │   ├── IEvaluationRepository.cs
│   │   │   │   └── IAuditLogRepository.cs
│   │   │   ├── Security/
│   │   │   │   ├── ICurrentUser.cs
│   │   │   │   ├── IPasswordHasher.cs
│   │   │   │   └── IJwtTokenGenerator.cs
│   │   │   ├── Time/
│   │   │   │   └── IClock.cs
│   │   │   └── Storage/
│   │   │       └── IFileStorage.cs    # Cho Giai đoạn 2 (Cloudflare R2 / Azure Blob)
│   │   ├── Common/
│   │   │   ├── PagedResult.cs
│   │   │   └── AuditHelper.cs         # Helper tạo bản ghi AuditLog chuẩn
│   │   ├── Services/                  # Application Services (Interface + Implementation)
│   │   │   ├── Auth/
│   │   │   │   ├── IAuthService.cs
│   │   │   │   ├── AuthService.cs
│   │   │   │   └── Models/            # LoginCommand, AuthResult, ...
│   │   │   ├── Users/
│   │   │   │   ├── IUserService.cs
│   │   │   │   └── UserService.cs
│   │   │   ├── InternshipPeriods/
│   │   │   │   ├── IInternshipPeriodService.cs
│   │   │   │   └── InternshipPeriodService.cs
│   │   │   ├── Opportunities/
│   │   │   │   ├── IOpportunityService.cs
│   │   │   │   └── OpportunityService.cs
│   │   │   ├── Applications/
│   │   │   │   ├── IApplicationService.cs
│   │   │   │   └── ApplicationService.cs
│   │   │   ├── Placements/
│   │   │   │   ├── IPlacementService.cs
│   │   │   │   └── PlacementService.cs
│   │   │   ├── Progress/
│   │   │   │   ├── IProgressEntryService.cs
│   │   │   │   └── ProgressEntryService.cs
│   │   │   ├── Evaluations/
│   │   │   │   ├── IEvaluationService.cs
│   │   │   │   └── EvaluationService.cs
│   │   │   └── Audit/
│   │   │       ├── IAuditLogService.cs
│   │   │       └── AuditLogService.cs
│   │   └── Validators/                # FluentValidation cho từng Command/Input
│   │       ├── CreatePeriodCommandValidator.cs
│   │       ├── CreateOpportunityCommandValidator.cs
│   │       ├── CreateApplicationCommandValidator.cs
│   │       ├── ReviewApplicationCommandValidator.cs
│   │       └── UpsertEvaluationCommandValidator.cs
│   │
│   ├── StudentSystem.Infrastructure/  # TẦNG 3: Triển khai (EF Core, Neon Postgres, JWT, Seed)
│   │   ├── DependencyInjection.cs     # services.AddInfrastructure(configuration)
│   │   ├── Persistence/
│   │   │   ├── StudentSystemDbContext.cs   # Implement IUnitOfWork
│   │   │   ├── DbInitializer.cs            # Seed tài khoản demo MVP (Admin, Coordinator, Student)
│   │   │   ├── Configurations/             # IEntityTypeConfiguration<T> cho từng bảng
│   │   │   │   ├── UserConfiguration.cs
│   │   │   │   ├── RefreshTokenConfiguration.cs
│   │   │   │   ├── InternshipPeriodConfiguration.cs
│   │   │   │   ├── InternshipOpportunityConfiguration.cs  # Cấu hình xmin + check constraint
│   │   │   │   ├── ApplicationConfiguration.cs            # Partial unique index chống nộp trùng
│   │   │   │   ├── PlacementConfiguration.cs              # Partial unique index 1 Placement/kỳ
│   │   │   │   ├── ProgressEntryConfiguration.cs
│   │   │   │   ├── EvaluationConfiguration.cs             # Unique index theo PlacementId
│   │   │   │   └── AuditLogConfiguration.cs
│   │   │   ├── Repositories/               # Implement các I*Repository của Application
│   │   │   │   ├── UserRepository.cs
│   │   │   │   ├── RefreshTokenRepository.cs
│   │   │   │   ├── InternshipPeriodRepository.cs
│   │   │   │   ├── OpportunityRepository.cs
│   │   │   │   ├── ApplicationRepository.cs
│   │   │   │   ├── PlacementRepository.cs
│   │   │   │   ├── ProgressEntryRepository.cs
│   │   │   │   ├── EvaluationRepository.cs
│   │   │   │   └── AuditLogRepository.cs
│   │   │   └── Migrations/
│   │   ├── Security/
│   │   │   ├── JwtOptions.cs
│   │   │   ├── JwtTokenGenerator.cs        # Implement IJwtTokenGenerator
│   │   │   ├── AspNetPasswordHasher.cs     # Implement IPasswordHasher
│   │   │   └── CurrentUser.cs              # Implement ICurrentUser (đọc Claims từ HttpContext)
│   │   └── Time/
│   │       └── SystemClock.cs              # Implement IClock
│   │
│   └── StudentSystem.Api/             # TẦNG 4: HTTP Presentation & Composition Root
│       ├── Program.cs                 # Cấu hình DI, Auth JWT, CORS, Swagger/Scalar, HealthCheck
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Authorization/
│       │   └── AuthorizationPolicies.cs    # RequireStudent, RequireCoordinator, RequireAdmin
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs # Map DomainException -> 400/403/404/409/500
│       ├── Mapping/                   # Static extension methods map DTO <-> Application Model
│       │   ├── ApplicationMappings.cs
│       │   ├── PlacementMappings.cs
│       │   └── EvaluationMappings.cs
│       ├── Contracts/                 # Toàn bộ Request/Response DTO ở ranh giới HTTP
│       │   ├── Common/
│       │   │   ├── PagedResponse.cs
│       │   │   └── ApiErrorResponse.cs
│       │   ├── Auth/
│       │   ├── Users/
│       │   ├── InternshipPeriods/
│       │   ├── Opportunities/
│       │   ├── Applications/
│       │   ├── Placements/
│       │   ├── ProgressEntries/
│       │   ├── Evaluations/
│       │   └── AuditLogs/
│       └── Controllers/
│           ├── AuthController.cs
│           ├── UsersController.cs
│           ├── InternshipPeriodsController.cs
│           ├── OpportunitiesController.cs
│           ├── ApplicationsController.cs
│           ├── PlacementsController.cs
│           ├── ProgressEntriesController.cs
│           ├── EvaluationsController.cs
│           └── AuditLogsController.cs
│
└── tests/
    ├── StudentSystem.Domain.Tests/                # Unit test các Aggregate & 4 State Machines
    ├── StudentSystem.Application.Tests/           # Unit test Services với Mock/Fake Repositories & FakeClock
    ├── StudentSystem.Infrastructure.IntegrationTests/ # Test PostgreSQL thật (constraints, xmin concurrency)
    └── StudentSystem.Api.IntegrationTests/        # WebApplicationFactory test full HTTP, Auth, CORS, IDOR
```

---

## 2. Quy tắc phụ thuộc (Dependency Rule) & Luồng xử lý Request

### Chiều phụ thuộc lúc biên dịch

```text
Web Frontend (Vercel / localhost)
       │  HTTPS + JSON + Bearer JWT (CORS)
       ▼
StudentSystem.Api  ──────────────────► StudentSystem.Infrastructure
       │                                          │
       ▼                                          ▼
StudentSystem.Application ◄───────────────────────┘
       │
       ▼
StudentSystem.Domain  (0 dependency ngoài)
```

### Luồng đi của một HTTP Request (Ví dụ: Duyệt hồ sơ `Accept`)

```text
1. Client gửi POST /api/v1/applications/{id}/review kèm Authorization: Bearer <JWT>
2. Middleware: CORS -> ExceptionHandlingMiddleware -> Authentication -> Authorization (Policy: RequireCoordinator)
3. ApplicationsController nhận ReviewApplicationRequest (DTO) -> map sang ReviewApplicationCommand
4. IApplicationService (ApplicationService) chạy:
   a. Validate input (FluentValidation)
   b. Lấy CurrentUser.UserId từ ICurrentUser và thời gian từ IClock
   c. Gọi IApplicationRepository, IOpportunityRepository, IPlacementRepository
   d. Gọi hành vi Domain: opportunity.ReserveSlot(), application.Accept(...), Placement.CreatePendingConfirmation(...)
   e. Ghi AuditLog và gọi IUnitOfWork.SaveChangesAsync() (EF Core kiểm tra xmin)
5. Nếu có lỗi nghiệp vụ/xung đột -> ném ConflictException -> ExceptionHandlingMiddleware trả 409 Conflict chuẩn JSON
6. Nếu thành công -> map Result sang ApplicationDetailResponse (DTO) -> trả 200 OK
```

---

## 3. Bảng tổng hợp Kế thừa & Triển khai Interface (Interfaces → Implementations)

Đây là xương sống của kiến trúc tách tầng giúp dễ bảo trì và dễ viết Unit Test/Mock:

### 3.1. Kế thừa trong Domain (Base Classes & Exceptions)

| Lớp cha (`abstract`) | Lớp con kế thừa | Vai trò |
|---|---|---|
| `Entity` | `ProgressEntry`, `RefreshToken`, `AuditLog`, `AggregateRoot` | Cung cấp `Guid Id` và so sánh định danh (`Equals`/`GetHashCode`). |
| `AggregateRoot` | `User`, `InternshipPeriod`, `InternshipOpportunity`, `Application`, `Placement`, `Evaluation` | Đánh dấu đối tượng gốc có repository riêng và tự bảo vệ invariant nội bộ. |
| `DomainException` | `BusinessRuleException` (`400`), `ForbiddenException` (`403`), `NotFoundException` (`404`), `InvalidStateTransitionException` (`409`), `ConflictException` (`409`) | Chuẩn hóa ngoại lệ nghiệp vụ để `ExceptionHandlingMiddleware` tự động map sang HTTP status code chính xác mà controller không cần `try/catch` rải rác. |

### 3.2. Interface (Port) ở Application → Triển khai ở Infrastructure

| Interface (đặt tại `Application/Abstractions`) | Lớp triển khai (đặt tại `Infrastructure`) | Trách nhiệm |
|---|---|---|
| `IUnitOfWork` | `StudentSystemDbContext` | Quản lý transaction biên (`SaveChangesAsync`, `BeginTransactionAsync`), bắt `DbUpdateConcurrencyException` chuyển thành `ConflictException`. |
| `IUserRepository` | `UserRepository` | Truy vấn/lưu `User`, kiểm tra trùng `Email`. |
| `IRefreshTokenRepository` | `RefreshTokenRepository` | Lưu hash refresh token, tìm theo hash, thu hồi hàng loạt khi khóa tài khoản. |
| `IInternshipPeriodRepository` | `InternshipPeriodRepository` | CRUD kỳ thực tập, kiểm tra điều kiện lưu trữ (`Archived`). |
| `IOpportunityRepository` | `OpportunityRepository` | Tìm kiếm, lọc, phân trang (`AsNoTracking`), tải kèm `xmin` khi duyệt/hủy. |
| `IApplicationRepository` | `ApplicationRepository` | Tải hồ sơ, đếm hồ sơ đang hiệu lực theo sinh viên & kỳ, tải danh sách chờ để auto-withdraw. |
| `IPlacementRepository` | `PlacementRepository` | Tải đợt thực tập, kiểm tra đã có `Placement` hoạt động trong kỳ, tải các offer `PendingConfirmation` khác để auto-cancel. |
| `IProgressEntryRepository` | `ProgressEntryRepository` | Danh sách và chi tiết nhật ký tiến độ theo `PlacementId`. |
| `IEvaluationRepository` | `EvaluationRepository` | Lấy/lưu phiếu đánh giá duy nhất theo `PlacementId`. |
| `IAuditLogRepository` | `AuditLogRepository` | Chỉ có `AddAsync` và `SearchAsync` (không có Update/Delete). |
| `ICurrentUser` | `CurrentUser` | Đọc `UserId`, `Email`, `Role` từ `IHttpContextAccessor` (JWT Claims). |
| `IPasswordHasher` | `AspNetPasswordHasher` | Hash & verify mật khẩu bằng `Microsoft.AspNetCore.Identity.PasswordHasher<User>`. |
| `IJwtTokenGenerator` | `JwtTokenGenerator` | Sinh JWT Access Token ký HMAC-SHA256 và Refresh Token ngẫu nhiên an toàn (`RandomNumberGenerator`). |
| `IClock` | `SystemClock` | Trả `DateTimeOffset.UtcNow` (trong Unit/Integration Test thay bằng `FakeClock` để test quá hạn tức thì). |

### 3.3. Application Services (Interface → Implementation trong `Application/Services`)

| Interface | Implementation | Các nghiệp vụ đảm nhiệm |
|---|---|---|
| `IAuthService` | `AuthService` | `LoginAsync`, `RefreshAsync` (token rotation), `LogoutAsync`. |
| `IUserService` | `UserService` | `GetMeAsync`, `GetAllAsync`, `CreateUserAsync`, `UpdateStatusAsync` (khóa/mở khóa + revoke token + audit). |
| `IInternshipPeriodService` | `InternshipPeriodService` | `GetAllAsync`, `CreateAsync`, `UpdateAsync`, `OpenAsync`, `ExtendDeadlineAsync`, `CloseAsync`, `ArchiveAsync`. |
| `IOpportunityService` | `OpportunityService` | `SearchAsync`, `GetByIdAsync`, `CreateAsync`, `UpdateAsync`, `PublishAsync`, `CloseAsync`. |
| `IApplicationService` | `ApplicationService` | `GetListAsync`, `GetByIdAsync`, `CreateDraftAsync`, `UpdateDraftAsync`, `SubmitAsync`, `WithdrawAsync`, `StartReviewAsync`, `ReviewAsync`. |
| `IPlacementService` | `PlacementService` | `GetListAsync`, `GetByIdAsync`, `ConfirmAsync` (auto-withdraw & hoàn chỉ tiêu), `CancelAsync`, `AssignSupervisorAsync`, `StartEvaluationAsync`, `CompleteAsync`. |
| `IProgressEntryService` | `ProgressEntryService` | `GetByPlacementAsync`, `CreateAsync`, `UpdateAsync`, `AddFeedbackAsync`. |
| `IEvaluationService` | `EvaluationService` | `GetByPlacementAsync`, `UpsertAsync` (server tính `TotalScore` & `Outcome`). |
| `IAuditLogService` | `AuditLogService` | `SearchAsync` (phân trang, lọc theo entity/actor/thời gian). |

---

## 4. Danh mục DTO (Contracts) tại tầng API

Mọi DTO đặt tại `StudentSystem.Api/Contracts/{Module}`, dùng `record` bất biến của C# để gọn nhẹ và rõ ràng:

| Module | Request / Query DTO (Client gửi lên) | Response DTO (Server trả về) |
|---|---|---|
| **Common** | `PaginationQuery(Page, PageSize, SortBy, SortDir)` | `PagedResponse<T>(Items, Page, PageSize, TotalCount, TotalPages)`, `ApiErrorResponse(Code, Message, TraceId, Errors)` |
| **Auth** | `LoginRequest`, `RefreshTokenRequest`, `LogoutRequest` | `AuthTokenResponse(AccessToken, RefreshToken, ExpiresAtUtc, User)` |
| **Users** | `CreateUserRequest`, `UpdateUserStatusRequest(IsActive, Reason)` | `UserProfileResponse`, `UserListItemResponse` |
| **InternshipPeriods** | `CreatePeriodRequest`, `UpdatePeriodRequest`, `ExtendDeadlineRequest(NewDeadlineUtc, Reason)` | `PeriodSummaryResponse`, `PeriodDetailResponse` |
| **Opportunities** | `SearchOpportunitiesQuery`, `CreateOpportunityRequest`, `UpdateOpportunityRequest` | `OpportunityListItemResponse`, `OpportunityDetailResponse` (gồm `RemainingSlots = Quota - AcceptedCount`) |
| **Applications** | `CreateApplicationRequest`, `UpdateApplicationRequest`, `WithdrawApplicationRequest`, `ReviewApplicationRequest(Decision, Reason)` | `ApplicationListItemResponse`, `ApplicationDetailResponse`, `ApplicationReceiptResponse` |
| **Placements** | `CancelPlacementRequest(Reason)`, `AssignSupervisorRequest(SupervisorName, SupervisorContact)` | `PlacementListItemResponse`, `PlacementDetailResponse` |
| **ProgressEntries** | `CreateProgressEntryRequest`, `UpdateProgressEntryRequest`, `AddProgressFeedbackRequest(Feedback)` | `ProgressEntryResponse` |
| **Evaluations** | `UpsertEvaluationRequest(AttitudeScore, TechnicalScore, ReportingScore, Comments)` | `EvaluationResponse` (gồm `TotalScore`, `Outcome`) |
| **AuditLogs** | `SearchAuditLogsQuery(EntityType, EntityId, ActorId, FromUtc, ToUtc)` | `AuditLogItemResponse` |

> **Nguyên tắc vàng về DTO:** Không bao giờ nhận `StudentId`, `Role`, `AcceptedCount`, `Status`, `TotalScore`, `Outcome` từ Request DTO của client; các trường này luôn do server tự xác định từ `ICurrentUser` hoặc tính toán trong Domain.

---

## 5. Đăng ký Dependency Injection (Composition Root)

Chia sạch thành 2 extension methods để `Program.cs` luôn ngắn gọn:

- `StudentSystem.Application/DependencyInjection.cs`: đăng ký toàn bộ `I*Service` (Scoped) và `FluentValidation` validators.
- `StudentSystem.Infrastructure/DependencyInjection.cs`:
  - Đăng ký `StudentSystemDbContext` với `UseNpgsql(connectionString)` (hỗ trợ SSL cho Neon PostgreSQL).
  - Đăng ký `IUnitOfWork` trỏ về `StudentSystemDbContext`.
  - Đăng ký toàn bộ `I*Repository` (Scoped), `IJwtTokenGenerator`, `IPasswordHasher`, `ICurrentUser`, `IClock` (Singleton).
- `StudentSystem.Api/Program.cs`:
  - Gọi `AddApplication()` và `AddInfrastructure(builder.Configuration)`.
  - Cấu hình `AddAuthentication(JwtBearerDefaults.AuthenticationScheme)` + `AddAuthorization` với 3 policy (`RequireStudent`, `RequireCoordinator`, `RequireAdmin`).
  - Cấu hình `AddCors` đọc danh sách origin được phép từ `Cors:AllowedOrigins` (hỗ trợ cả `http://localhost:5173`/`3000` khi dev và domain `https://*.vercel.app` khi deploy).
  - Đăng ký `ExceptionHandlingMiddleware`, `MapHealthChecks("/health")` và `MapOpenApi()` + Scalar/Swagger UI để Frontend tra cứu và test API trực tiếp.

---

## 6. Phân quyền (Authorization Policies)

| Vai trò (`UserRole`) | Policy API | Kiểm tra bổ sung ở Application Service |
|---|---|---|
| `Student` | `RequireStudent` | Bắt buộc kiểm tra `entity.StudentId == _currentUser.UserId` (chống IDOR). |
| `InternshipCoordinator` | `RequireCoordinator` | Quản lý toàn bộ nghiệp vụ thực tập trong MVP (phân quyền theo khoa bổ sung ở Giai đoạn 2). |
| `SystemAdministrator` | `RequireAdmin` | Quản trị tài khoản và tra cứu toàn bộ `AuditLog`; không có quyền gọi endpoint duyệt hồ sơ/chấm điểm. |
| `CompanySupervisor` *(GĐ 2)* | `RequireSupervisor` | Kiểm tra `placement.SupervisorId == _currentUser.UserId`. |

---

## 7. Cấu trúc 4 Project Kiểm thử

- **`StudentSystem.Domain.Tests`:** Unit test thuần túy (xUnit) kiểm tra 4 state machines, invariant `Quota`, `EvaluationScores` tính điểm & `Pass`/`Fail`. Chạy trong vài trăm mili-giây, không cần DB.
- **`StudentSystem.Application.Tests`:** Unit test các `Service` bằng mock/fake repository và `FakeClock` để test các kịch bản quá hạn, vượt `MaxApplicationsPerStudent`, auto-withdraw và IDOR.
- **`StudentSystem.Infrastructure.IntegrationTests`:** Chạy với PostgreSQL thật (Docker hoặc Testcontainers / Neon branch test) để xác minh migrations, partial unique indexes và **test duyệt đồng thời 2 request vào vị trí còn 1 chỉ tiêu** (`xmin` concurrency).
- **`StudentSystem.Api.IntegrationTests`:** Dùng `WebApplicationFactory<Program>` kiểm thử end-to-end HTTP status (`200/201/400/401/403/404/409`), JWT auth, khóa tài khoản thu hồi refresh token, CORS headers và format lỗi `ApiErrorResponse`.
