# Cấu trúc project và trách nhiệm từng phần

Đây là cấu trúc đích đề xuất cho mô hình **WPF client + ASP.NET Core API + PostgreSQL**, tổ chức bằng **Clean Architecture + DDD**. Cây hiện tại chỉ có API mẫu và WPF mẫu; các file bên dưới chưa có trong source.

## 1. Cây thư mục đề xuất

```text
Student Internship Management System/
├── StudentInternship.sln
├── GLOSSARY.md
├── src/
│   ├── StudentSystem.Domain/
│   │   ├── InternshipPeriods/
│   │   │   ├── InternshipPeriod.cs
│   │   │   ├── InternshipPeriodStatus.cs
│   │   │   └── PeriodDateRange.cs
│   │   ├── Opportunities/
│   │   │   ├── InternshipOpportunity.cs
│   │   │   └── OpportunityRequirements.cs
│   │   ├── Applications/
│   │   │   ├── Application.cs
│   │   │   ├── ApplicationStatus.cs
│   │   │   └── ApplicationReview.cs
│   │   ├── Placements/
│   │   │   ├── Placement.cs
│   │   │   └── PlacementStatus.cs
│   │   ├── Progress/
│   │   │   └── ProgressEntry.cs
│   │   └── Evaluations/
│   │       ├── Evaluation.cs
│   │       └── EvaluationCriterion.cs
│   ├── StudentSystem.Application/
│   │   ├── Abstractions/
│   │   │   ├── Persistence/
│   │   │   │   ├── IApplicationRepository.cs
│   │   │   │   ├── IOpportunityRepository.cs
│   │   │   │   └── IUnitOfWork.cs
│   │   │   ├── Identity/ICurrentUser.cs
│   │   │   ├── Storage/IFileStorage.cs
│   │   │   └── Time/IClock.cs
│   │   ├── Applications/
│   │   │   ├── SubmitApplication/
│   │   │   │   ├── SubmitApplicationCommand.cs
│   │   │   │   ├── SubmitApplicationHandler.cs
│   │   │   │   ├── SubmitApplicationResult.cs
│   │   │   │   └── SubmitApplicationValidator.cs
│   │   │   ├── ReviewApplication/
│   │   │   └── GetApplicationDetails/
│   │   ├── InternshipPeriods/
│   │   ├── Opportunities/
│   │   ├── Progress/
│   │   └── Evaluations/
│   ├── StudentSystem.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── StudentSystemDbContext.cs
│   │   │   ├── Configurations/
│   │   │   ├── Repositories/
│   │   │   └── Migrations/
│   │   ├── Identity/
│   │   │   └── CurrentUser.cs
│   │   ├── Storage/
│   │   │   └── AzureBlobFileStorage.cs
│   │   ├── Time/SystemClock.cs
│   │   └── DependencyInjection.cs
│   ├── StudentSystem.Api/
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   ├── ApplicationsController.cs
│   │   │   ├── InternshipPeriodsController.cs
│   │   │   ├── OpportunitiesController.cs
│   │   │   └── PlacementsController.cs
│   │   ├── Contracts/
│   │   │   ├── Auth/
│   │   │   │   ├── LoginRequest.cs
│   │   │   │   ├── RefreshTokenRequest.cs
│   │   │   │   └── AuthTokenResponse.cs
│   │   │   ├── Common/
│   │   │   │   ├── PagedResponse.cs
│   │   │   │   └── ApiErrorResponse.cs
│   │   │   ├── Applications/
│   │   │   │   ├── SubmitApplicationRequest.cs
│   │   │   │   ├── ReviewApplicationRequest.cs
│   │   │   │   ├── ApplicationListItemResponse.cs
│   │   │   │   └── ApplicationDetailResponse.cs
│   │   │   └── Opportunities/
│   │   │       ├── SearchOpportunitiesRequest.cs
│   │   │       └── OpportunityListItemResponse.cs
│   │   ├── Mapping/
│   │   ├── Authorization/
│   │   ├── Middleware/ExceptionHandlingMiddleware.cs
│   │   ├── Program.cs
│   │   └── appsettings*.json
│   └── StudentSystem.Wpf/
│       ├── Views/
│       │   ├── LoginView.xaml
│       │   ├── StudentDashboardView.xaml
│       │   └── ApplicationsView.xaml
│       ├── ViewModels/
│       │   ├── LoginViewModel.cs
│       │   ├── StudentDashboardViewModel.cs
│       │   └── ApplicationsViewModel.cs
│       ├── Services/
│       │   ├── IApplicationsApiClient.cs
│       │   └── ApplicationsApiClient.cs
│       ├── Configuration/ApiOptions.cs
│       ├── Generated/ApiClient/       # nếu sinh client/DTO từ OpenAPI
│       ├── Resources/
│       ├── App.xaml
│       └── StudentSystem.Wpf.csproj
├── tests/
│   ├── StudentSystem.Domain.Tests/
│   ├── StudentSystem.Application.Tests/
│   ├── StudentSystem.Infrastructure.IntegrationTests/
│   ├── StudentSystem.Api.IntegrationTests/
│   └── StudentSystem.Wpf.Tests/
├── doc/
│   └── adr/
├── deploy/
│   ├── docker/
│   └── README.md
└── .github/workflows/ci.yml
```

Tên file là ví dụ để thể hiện vị trí/trách nhiệm; chỉ tạo file khi use case tương ứng được triển khai. `StudentSystem.Wpf` là project giao diện hiện có `Web` nếu nhóm đổi tên; đổi tên cần cập nhật solution/project references.

## 2. Dependency và luồng chạy

### Dependency lúc biên dịch

```text
StudentSystem.Api ──> StudentSystem.Application ──> StudentSystem.Domain
       └────────────> StudentSystem.Infrastructure ──> Application + Domain

StudentSystem.Wpf ──HTTPS/JSON──> StudentSystem.Api  (runtime; không phải project reference)
```

- Application tham chiếu Domain.
- Infrastructure tham chiếu Application và Domain để implement các port.
- API tham chiếu Application và Infrastructure; `Program.cs` là composition root để đăng ký implementation.
- WPF không tham chiếu project server. Nó gọi API qua HTTPS bằng HTTP client/typed client.
- Không có project nào trong Domain tham chiếu ngược Application, Infrastructure, API hoặc WPF.

### Luồng một thao tác

Ví dụ sinh viên nộp hồ sơ:

```text
WPF View -> ViewModel -> IApplicationsApiClient
  -> HTTPS SubmitApplicationRequest
  -> ApplicationsController
  -> SubmitApplicationCommand/Handler
  -> IApplicationRepository + IUnitOfWork
  -> Application aggregate kiểm tra invariant
  -> Infrastructure repository/EF Core -> PostgreSQL
  -> SubmitApplicationResult -> ApplicationReceiptResponse -> WPF
```

## 3. Ranh giới Domain / DDD

Bounded context khởi đầu là **Quản lý thực tập**; thuật ngữ thống nhất trong [GLOSSARY.md](../GLOSSARY.md).

| Thành phần miền | Đặt ở đâu | Quy tắc/trách nhiệm |
|---|---|---|
| Aggregate root `InternshipPeriod` | `Domain/InternshipPeriods` | Quản lý thời gian/điều kiện và invariant mở/đóng kỳ |
| Aggregate root `InternshipOpportunity` | `Domain/Opportunities` | Quản lý yêu cầu, chỉ tiêu và trạng thái công bố |
| Aggregate root `Application` | `Domain/Applications` | Quản lý nộp, duyệt, từ chối/rút và chuyển trạng thái hợp lệ |
| Aggregate root `Placement` | `Domain/Placements` | Quản lý đợt thực tập sau khi hồ sơ được chấp nhận |
| `ProgressEntry`, `Evaluation` | `Domain/Progress`, `Domain/Evaluations` | Theo dõi tiến độ và đánh giá; tách aggregate nếu có vòng đời độc lập |
| Value object | Cùng thư mục aggregate sở hữu nó | Giá trị bất biến như khoảng ngày hoặc tiêu chí đánh giá |
| Domain service | `Domain/{feature}` hoặc `Domain/Services` khi thực sự cần | Quy tắc miền phối hợp nhiều đối tượng mà không thuộc tự nhiên một aggregate |

Aggregate tham chiếu aggregate khác bằng ID, không giữ object graph lớn. Invariant nội bộ một aggregate được kiểm tra trong hành vi aggregate. Ràng buộc liên aggregate được điều phối qua use case và database constraint/transaction khi cần chống race condition.

## 4. Chỗ nào đặt Interface, Service và Repository?

| Loại | Vị trí | Ví dụ | Không làm |
|---|---|---|---|
| Repository interface/port | `Application/Abstractions/Persistence` | `IApplicationRepository`, `IOpportunityRepository` | Không khai báo method truy vấn tùy tiện cho mọi bảng; repository làm việc với aggregate root |
| Unit of Work/transaction port | `Application/Abstractions/Persistence` | `IUnitOfWork.SaveChangesAsync()` | Không để handler phụ thuộc `StudentSystemDbContext` |
| Identity/current-user port | `Application/Abstractions/Identity` | `ICurrentUser.UserId`, `ICurrentUser.Roles` | Không tham chiếu `HttpContext` từ Domain/Application |
| File storage port | `Application/Abstractions/Storage` | `IFileStorage.SaveAsync()` | Không để domain phụ thuộc Azure Blob SDK |
| Clock port | `Application/Abstractions/Time` | `IClock.UtcNow` | Không gọi thời gian hệ thống rải rác trong business rule cần kiểm thử |
| Port implementation | `Infrastructure` | `EfApplicationRepository`, `AzureBlobFileStorage`, `CurrentUser` | Không đặt implementation trong Domain |
| Application use case | `Application/{Feature}/{UseCase}` | `SubmitApplicationHandler` | Không gọi HTTP/EF trực tiếp; điều phối port và domain behavior |
| Application service | Application layer, chỉ khi use case cần điều phối nhiều bước | `ReviewApplicationHandler` | Tránh lớp `GenericService` gom mọi chức năng |
| Domain service | Domain layer | `ApplicationEligibilityPolicy` nếu quy tắc thật sự không thuộc một aggregate | Không chứa query SQL, HTTP hoặc gửi email |
| API service/client adapter | API hoặc WPF tùy phía | controller API; `ApplicationsApiClient` ở WPF | Không đặt nghiệp vụ cốt lõi trong service HTTP client |
| WPF ViewModel | `Wpf/ViewModels` | `ApplicationsViewModel` | Không gọi EF Core/database hoặc tự tạo `HttpClient` mỗi thao tác |

**Quyết định vị trí interface:** port được đặt ở layer tiêu thụ nó (`Application`); Infrastructure implement port đó. Interface chỉ tạo khi là boundary cần thay thế/test hoặc abstraction có ý nghĩa, không tạo `I` cho mọi class một cách máy móc.

## 5. DTO và model nào không phải DTO?

| Loại dữ liệu | Vị trí | Ví dụ | Dùng cho |
|---|---|---|---|
| API request DTO | `Api/Contracts/{Feature}` | `SubmitApplicationRequest` | JSON gửi từ WPF lên API; chỉ chứa field client được phép gửi |
| API response DTO | `Api/Contracts/{Feature}` | `ApplicationDetailResponse` | Dữ liệu API trả về; chỉ gồm field người gọi được xem |
| Query/filter DTO | `Api/Contracts/{Feature}` | `SearchOpportunitiesRequest` | Từ khóa, bộ lọc, sort và paging |
| Common API DTO | `Api/Contracts/Common` | `PagedResponse<T>`, `ApiErrorResponse` | Paging và lỗi thống nhất |
| Application command/query | `Application/{Feature}/{UseCase}` | `SubmitApplicationCommand`, `GetApplicationDetailsQuery` | Input nội bộ của use case; không phải HTTP contract |
| Application result | Cùng use case | `SubmitApplicationResult` | Kết quả use case để API map sang response DTO |
| Domain entity/aggregate | `Domain/{Feature}` | `Application`, `Placement` | Trạng thái và hành vi nghiệp vụ; không serialize thẳng ra API |
| EF mapping | `Infrastructure/Persistence` | `ApplicationConfiguration` | Ánh xạ domain model sang PostgreSQL; không phải DTO |
| WPF ViewModel | `Wpf/ViewModels` | `ApplicationsViewModel` | Trạng thái hiển thị, validation UI và command của màn hình |
| WPF API DTO/client | `Wpf/Generated/ApiClient` hoặc client contract | `SubmitApplicationRequest`, `ApplicationDetailResponse` | Hợp đồng HTTP dùng ở client; tốt nhất sinh từ OpenAPI hoặc đồng bộ với API |

Request DTO được API map sang command/query; Application handler dùng repository port và domain aggregate; kết quả map thành response DTO. Không nhận `StudentId`, role, trạng thái/điểm do server quyết định từ request thông thường. Không tạo một DTO cho mỗi entity nếu không có endpoint/use case cần nó.

## 6. Phân quyền vai trò

| Vai trò | Use case chính | Kiểm tra quyền ở đâu |
|---|---|---|
| `Student` (Sinh viên) | Xem vị trí thực tập, nộp/rút hồ sơ của mình, gửi tiến độ | API authorization + kiểm tra ownership trong use case; WPF chỉ ẩn/hiện thao tác để hỗ trợ UX |
| `InternshipCoordinator` (Cán bộ điều phối) | Quản lý kỳ/vị trí thực tập, duyệt hồ sơ, theo dõi và chốt kết quả | Policy của API và kiểm tra phạm vi khoa/kỳ trong use case |
| `CompanySupervisor` (Người hướng dẫn) | Xem sinh viên được phân công, phản hồi tiến độ, đánh giá | API policy + kiểm tra assignment/ownership server-side |
| `SystemAdministrator` (Quản trị kỹ thuật) | Quản lý tài khoản/cấu hình kỹ thuật | API policy riêng; không mặc định có quyền sửa kết quả nghiệp vụ |

Danh tính/role được lưu và xác thực qua hạ tầng Identity; API biến claim thành `ICurrentUser` cho Application. Domain không phụ thuộc ASP.NET role/claim. WPF không phải nơi thực thi bảo mật: ẩn nút không thay thế kiểm tra quyền trên API. Chi tiết vai trò nghiệp vụ cần theo [yêu cầu nghiệp vụ](01-business-requirements.md).

## 7. DTO/API contract tối thiểu

Một luồng gửi hồ sơ có thể gồm:

```text
API:  SubmitApplicationRequest -> SubmitApplicationCommand -> SubmitApplicationResult
      -> ApplicationReceiptResponse
WPF:  generated/typed request + response -> ApplicationsApiClient -> ViewModel
```

- Request: `opportunityId`, cover letter và thông tin được nghiệp vụ cho phép.
- Server lấy sinh viên từ danh tính xác thực, kiểm tra kỳ/vị trí và hạn nộp.
- Response (`ApplicationReceiptResponse`): `id`, `status`, `submittedAt`; không trả dữ liệu nội bộ.
- Lỗi validation dùng `ProblemDetails` hoặc error contract đã thống nhất, có `traceId` và lỗi theo field.
- Danh sách lớn dùng filter/paging DTO; upload dùng multipart/form-data, response chỉ trả metadata/ID.
- API contract được mô tả bằng OpenAPI; WPF có thể dùng generated client để giảm lệch DTO.

Ví dụ và quy tắc đầy đủ ở [06-api-contract.md](06-api-contract.md).

## 8. Test đặt ở đâu?

- `Domain.Tests`: invariant aggregate, chuyển trạng thái, value object; không cần database.
- `Application.Tests`: handler với fake/mock các port, quyền và orchestration.
- `Infrastructure.IntegrationTests`: repository, EF mapping, migration với PostgreSQL test.
- `Api.IntegrationTests`: HTTP status, validation, auth policy và endpoint xuyên qua application/infrastructure.
- `Wpf.Tests`: ViewModel command, loading/error state và mapping client result; không cần khởi động server thật nếu dùng fake `IApplicationsApiClient`.

## 9. Cấu hình và deploy

- `appsettings.json`: giá trị không nhạy cảm; connection string production không lưu trong repo.
- `Properties/launchSettings.json`: profile local.
- Secrets: user secrets/biến môi trường local, secret store của CI, Azure Key Vault/App Service settings trên cloud.
- GitHub Actions build/test API và WPF trên Windows runner; publish API lên staging, lưu WPF Windows artifact để cài trên máy test.
- PostgreSQL migrations được review/triển khai có kế hoạch; database không public cổng ra Internet.

## 10. Chuyển đổi từ repo hiện tại

1. Đăng ký các `.csproj` hiện có vào solution; chọn tên solution/project nhất quán.
2. Giữ WPF hiện tại ở `Web` hoặc đổi tên thành `StudentSystem.Wpf` khi cập nhật references.
3. Tạo Domain/Application/Infrastructure và chuyển dần rule khỏi controller mẫu vào use case/aggregate.
4. Thêm endpoint theo feature cùng request/response DTO và cập nhật OpenAPI.
5. Kết nối WPF bằng typed API client; không thêm database package/connection string vào WPF.
6. Thêm test theo layer và CI trước khi triển khai staging.

Quyết định kiến trúc được ghi tại [ADR-0001](adr/0001-clean-architecture-ddd.md). Không cần tạo toàn bộ file rỗng trước khi có use case.
