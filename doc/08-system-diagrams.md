# Sơ đồ thiết kế hệ thống (UML & ERD)

Tài liệu này tập hợp đầy đủ bộ sơ đồ phân tích và thiết kế hệ thống bám sát [01-business-requirements.md](01-business-requirements.md), [02-technical-design.md](02-technical-design.md) và [07-project-structure.md](07-project-structure.md). Tất cả sơ đồ được viết bằng Mermaid để xem trực tiếp trên GitHub, VS Code hoặc export sang báo cáo đồ án.

---

## 1. Sơ đồ Use Case (Use Case Diagram)

```mermaid
flowchart LR
    Student["Sinh viên (Student)"]
    Coord["Cán bộ điều phối (Coordinator)"]
    Admin["Quản trị hệ thống (Admin)"]
    Sup["Người hướng dẫn (GĐ 2)"]

    subgraph System["Hệ thống Quản lý Thực tập Sinh viên (Web API)"]
        UC01["UC-01: Đăng nhập / Refresh / Đăng xuất"]
        UC01b["UC-01b: Tạo, khóa, mở khóa tài khoản"]
        UC02["UC-02: Quản lý Kỳ thực tập (Draft/Open/Closed/Archived)"]
        UC03["UC-03: Quản lý & Tìm kiếm Vị trí thực tập"]
        UC04["UC-04: Tạo nháp, Nộp & Rút Hồ sơ ứng tuyển"]
        UC05["UC-05: Xét duyệt hồ sơ & Khởi tạo Đợt thực tập"]
        UC06["UC-06: Xác nhận / Từ chối Đợt thực tập"]
        UC07["UC-07: Ghi nhận & Phản hồi Nhật ký tiến độ"]
        UC08["UC-08: Đánh giá cuối kỳ & Chốt hoàn tất"]
        UC09["UC-09: Tra cứu Nhật ký nghiệp vụ (Audit Log)"]
    end

    Student --> UC01
    Student --> UC03
    Student --> UC04
    Student --> UC06
    Student --> UC07
    Student -. "Xem kết quả sau Completed" .-> UC08

    Coord --> UC01
    Coord --> UC02
    Coord --> UC03
    Coord --> UC05
    Coord --> UC06
    Coord --> UC07
    Coord --> UC08
    Coord --> UC09

    Admin --> UC01
    Admin --> UC01b
    Admin --> UC09

    Sup -. "GĐ 2" .-> UC01
    Sup -. "GĐ 2" .-> UC07
    Sup -. "GĐ 2" .-> UC08
```

---

## 2. Sơ đồ trạng thái (State Diagrams)

### 2.1. Vòng đời Kỳ thực tập (`InternshipPeriodStatus`)

```mermaid
stateDiagram-v2
    [*] --> Draft : Tạo kỳ mới
    Draft --> Open : Mở đăng ký (StartDate < EndDate)
    Open --> Open : Gia hạn ApplicationDeadline (ghi AuditLog)
    Open --> Closed : Đóng nhận hồ sơ (tự đóng Opportunity đang Published)
    Closed --> Archived : Lưu trữ (khi mọi Application & Placement đã kết thúc)
    Archived --> [*]
```

### 2.2. Vòng đời Vị trí thực tập (`InternshipOpportunityStatus`)

```mermaid
stateDiagram-v2
    [*] --> Draft : Tạo vị trí (Quota > 0)
    Draft --> Published : Công bố (Kỳ Open & chưa quá hạn)
    Published --> Closed : Cán bộ đóng / Kỳ đóng / AcceptedCount == Quota
    Closed --> Published : Mở lại (Kỳ Open, chưa quá hạn, AcceptedCount < Quota)
```

### 2.3. Vòng đời Hồ sơ ứng tuyển (`ApplicationStatus`)

```mermaid
stateDiagram-v2
    [*] --> Draft : Sinh viên tạo nháp
    Draft --> Draft : Chỉnh sửa nháp
    Draft --> Submitted : Nộp hồ sơ (kiểm tra hạn & giới hạn)
    Draft --> Withdrawn : Sinh viên rút / Tự động rút
    Submitted --> UnderReview : Cán bộ tiếp nhận xét duyệt
    Submitted --> Accepted : Duyệt nhận (tạo Placement PendingConfirmation)
    Submitted --> Rejected : Từ chối (bắt buộc lý do)
    Submitted --> Withdrawn : Sinh viên rút / Tự động rút
    UnderReview --> Accepted : Duyệt nhận (tạo Placement PendingConfirmation)
    UnderReview --> Rejected : Từ chối (bắt buộc lý do)
    UnderReview --> Withdrawn : Sinh viên rút / Tự động rút
    Accepted --> [*]
    Rejected --> [*]
    Withdrawn --> [*]
```

### 2.4. Vòng đời Đợt thực tập (`PlacementStatus`)

```mermaid
stateDiagram-v2
    [*] --> PendingConfirmation : Khởi tạo tự động khi Application = Accepted
    PendingConfirmation --> InProgress : Sinh viên xác nhận (tự rút hồ sơ & hủy offer khác)
    PendingConfirmation --> Cancelled : Sinh viên từ chối / Cán bộ hủy (bắt buộc lý do, hoàn Quota - 1)
    InProgress --> AwaitingEvaluation : Cán bộ chuyển giai đoạn đánh giá
    InProgress --> Cancelled : Hủy giữa chừng (bắt buộc lý do, không hoàn Quota)
    AwaitingEvaluation --> Completed : Đã có Evaluation & Cán bộ chốt hoàn tất
    AwaitingEvaluation --> Cancelled : Hủy ngoại lệ (bắt buộc lý do, không hoàn Quota)
    Completed --> [*]
    Cancelled --> [*]
```

---

## 3. Sơ đồ hoạt động (Activity Diagrams)

### 3.1. Luồng Ứng tuyển 2 bước (Sinh viên)

```mermaid
flowchart TD
    Start(["Bắt đầu"]) --> Browse["Xem danh sách Vị trí đang Published"]
    Browse --> CreateDraft["Gửi POST /applications tạo nháp"]
    CreateDraft --> Check1{"Kỳ Open, chưa quá hạn,<br/>chưa trùng & chưa vượt MaxApps?"}
    Check1 -- "Không" --> Err1["Trả 409 Conflict / 400 Bad Request"] --> End1(["Kết thúc"])
    Check1 -- "Có" --> SavedDraft["Lưu Application (Draft)"]
    SavedDraft --> EditChoice{"Cần chỉnh sửa nháp?"}
    EditChoice -- "Có" --> UpdateDraft["PUT /applications/{id}"] --> EditChoice
    EditChoice -- "Không" --> Submit["POST /applications/{id}/submit"]
    Submit --> Check2{"Kiểm tra lại hạn nộp,<br/>vị trí Published & chưa có Placement hoạt động?"}
    Check2 -- "Không" --> Err2["Trả 409 Conflict"] --> End2(["Kết thúc"])
    Check2 -- "Có" --> Submitted["Chuyển Submitted + Ghi AuditLog"] --> Done(["Chờ Cán bộ xét duyệt"])
```

### 3.2. Luồng Duyệt hồ sơ & Xác nhận Đợt thực tập

```mermaid
flowchart TD
    Start(["Cán bộ mở hồ sơ Submitted/UnderReview"]) --> Decision{"Quyết định duyệt?"}
    Decision -- "Từ chối" --> HasReason{"Có lý do?"}
    HasReason -- "Không" --> Err400["Trả 400 Bad Request"]
    HasReason -- "Có" --> Reject["Chuyển Rejected + AuditLog"] --> End1(["Kết thúc"])

    Decision -- "Chấp nhận" --> TxBegin["Bắt đầu Transaction"]
    TxBegin --> CheckActive{"SV đã có Placement<br/>hoạt động trong kỳ?"}
    CheckActive -- "Có" --> Rollback1["Rollback -> 409 Conflict"]
    CheckActive -- "Không" --> CheckQuota{"AcceptedCount < Quota?"}
    CheckQuota -- "Không" --> Rollback2["Rollback -> 409 Conflict"]
    CheckQuota -- "Có" --> UpdateAccept["Application=Accepted,<br/>AcceptedCount+1 (check xmin),<br/>Tạo Placement (PendingConfirmation),<br/>Ghi AuditLog"]
    UpdateAccept --> Commit{"Commit thành công<br/>(không lỗi xmin)?"}
    Commit -- "Xung đột đồng thời" --> Rollback3["Rollback -> 409 Conflict"]
    Commit -- "Thành công" --> StudentAct{"Sinh viên xác nhận<br/>hay từ chối Placement?"}

    StudentAct -- "Từ chối + lý do" --> CancelOffer["Placement=Cancelled,<br/>Hoàn AcceptedCount-1,<br/>Ghi AuditLog"] --> End2(["Kết thúc"])
    StudentAct -- "Xác nhận" --> ConfirmOffer["Placement=InProgress,<br/>Tự rút Application chờ khác,<br/>Hủy Placement chờ khác + hoàn Quota,<br/>Ghi AuditLog"] --> End3(["Bắt đầu thực tập"])
```

### 3.3. Luồng Theo dõi Nhật ký, Đánh giá & Chốt kết quả

```mermaid
flowchart TD
    Start(["Placement ở InProgress"]) --> LogLoop["Sinh viên tạo/sửa ProgressEntry"]
    LogLoop --> Feedback["Cán bộ xem & gửi Feedback (khóa sửa entry đó)"]
    Feedback --> MoreLog{"Còn trong thời gian thực tập?"}
    MoreLog -- "Có" --> LogLoop
    MoreLog -- "Không" --> StartEval["Cán bộ gọi start-evaluation -> AwaitingEvaluation"]
    StartEval --> InputScore["Cán bộ gửi 3 điểm tiêu chí (0-10) + Comments"]
    InputScore --> Calc["Server tính TotalScore & Outcome (Pass/Fail)"]
    Calc --> SaveEval["Lưu Evaluation + AuditLog"]
    SaveEval --> Complete["Cán bộ gọi complete -> Completed"]
    Complete --> Lock["Khóa chỉ đọc ProgressEntry & Evaluation;<br/>Sinh viên xem kết quả cuối kỳ"] --> End(["Hoàn tất đợt thực tập"])
```

---

## 4. Sơ đồ tuần tự (Sequence Diagrams)

### 4.1. Đăng nhập & Tự động Refresh Token (Web Frontend ↔ API)

```mermaid
sequenceDiagram
    actor User as Người dùng (Web)
    participant FE as Frontend (Vercel)
    participant API as AuthController
    participant AuthSvc as IAuthService
    participant DB as Neon PostgreSQL

    User->>FE: Nhập Email & Password
    FE->>API: POST /api/v1/auth/login
    API->>AuthSvc: LoginAsync(email, password)
    AuthSvc->>DB: Tìm User theo Email
    DB-->>AuthSvc: User (PasswordHash, Role, IsActive)
    alt Sai mật khẩu hoặc IsActive == false
        AuthSvc-->>API: Unauthorized / AccountDisabled
        API-->>FE: 401 / 403 ProblemDetails
    else Hợp lệ
        AuthSvc->>AuthSvc: Tạo JWT AccessToken (15-30p) & RefreshToken (7d)
        AuthSvc->>DB: Lưu Hash(RefreshToken) vào RefreshTokens
        AuthSvc-->>API: AuthTokenResult
        API-->>FE: 200 OK (AccessToken + RefreshToken / HttpOnly Cookie)
    end

    Note over FE,DB: Khi AccessToken hết hạn (API trả 401)
    FE->>API: POST /api/v1/auth/refresh
    API->>AuthSvc: RefreshAsync(refreshToken)
    AuthSvc->>DB: Kiểm tra TokenHash chưa Revoked, chưa hết hạn & User.IsActive
    AuthSvc->>DB: Revoke token cũ + Insert token mới (Rotation)
    AuthSvc-->>API: Cặp token mới
    API-->>FE: 200 OK
```

### 4.2. Duyệt hồ sơ đồng thời (Kiểm soát tranh chấp chỉ tiêu với `xmin`)

```mermaid
sequenceDiagram
    actor Coord as Cán bộ điều phối
    participant API as ApplicationsController
    participant Handler as ReviewApplicationHandler
    participant App as Application (Domain)
    participant Opp as InternshipOpportunity (Domain)
    participant UoW as IUnitOfWork (EF Core)
    participant DB as Neon PostgreSQL

    Coord->>API: POST /api/v1/applications/{id}/review (Accept)
    API->>Handler: HandleAsync(ReviewApplicationCommand)
    Handler->>UoW: Load Application, Opportunity (kèm xmin), kiểm tra Placement hoạt động
    Handler->>Opp: ReserveSlot() [kiểm tra AcceptedCount < Quota, tăng +1, đóng nếu đủ]
    Handler->>App: Accept(coordinatorId, utcNow)
    Handler->>Handler: Placement.CreatePendingConfirmation(app, periodId)
    Handler->>UoW: Add(placement) + Add(auditLog)
    Handler->>UoW: SaveChangesAsync()
    UoW->>DB: UPDATE Opportunities SET AcceptedCount=... WHERE Id=... AND xmin=...
    alt Có người khác vừa duyệt xong (0 rows affected)
        DB-->>UoW: Concurrency mismatch
        UoW-->>Handler: DbUpdateConcurrencyException
        Handler-->>API: ConflictResult("opportunity_quota_exceeded")
        API-->>Coord: 409 Conflict
    else Thành công
        DB-->>UoW: Commit OK
        UoW-->>Handler: Saved
        Handler-->>API: ReviewApplicationResult (PlacementId)
        API-->>Coord: 200 OK
    end
```

### 4.3. Sinh viên xác nhận Đợt thực tập (Auto-withdraw & Hoàn chỉ tiêu)

```mermaid
sequenceDiagram
    actor Student as Sinh viên
    participant API as PlacementsController
    participant Handler as ConfirmPlacementHandler
    participant Placement as Placement (Domain)
    participant UoW as IUnitOfWork (EF Core)
    participant DB as Neon PostgreSQL

    Student->>API: POST /api/v1/placements/{id}/confirm
    API->>Handler: HandleAsync(ConfirmPlacementCommand)
    Handler->>UoW: Load Placement theo id (kiểm tra StudentId == CurrentUser.UserId)
    Handler->>Placement: Confirm(utcNow) [PendingConfirmation -> InProgress]
    Handler->>UoW: Tìm các Application khác cùng kỳ ở Draft/Submitted/UnderReview
    loop Mỗi Application chờ khác
        Handler->>Handler: otherApp.Withdraw("Đã xác nhận đợt thực tập khác")
    end
    Handler->>UoW: Tìm các Placement khác cùng kỳ ở PendingConfirmation
    loop Mỗi Placement chờ khác
        Handler->>Handler: otherPlacement.Cancel("Đã xác nhận đợt thực tập khác")
        Handler->>Handler: otherOpportunity.ReleaseSlot() [AcceptedCount - 1]
    end
    Handler->>UoW: Add(auditLog) + SaveChangesAsync()
    UoW->>DB: COMMIT Transaction
    DB-->>UoW: OK
    API-->>Student: 200 OK (Status = InProgress)
```

### 4.4. Đánh giá cuối kỳ & Chốt hoàn tất

```mermaid
sequenceDiagram
    actor Coord as Cán bộ điều phối
    participant API as PlacementsController
    participant EvalHandler as UpsertEvaluationHandler
    participant CompHandler as CompletePlacementHandler
    participant Domain as Evaluation / Placement
    participant DB as Neon PostgreSQL

    Coord->>API: PUT /api/v1/placements/{id}/evaluation (3 điểm + comments)
    API->>EvalHandler: HandleAsync(UpsertEvaluationCommand)
    EvalHandler->>DB: Load Placement (kiểm tra Status == AwaitingEvaluation)
    EvalHandler->>Domain: Evaluation.CreateOrUpdate(attitude, technical, reporting, comments)
    Note over Domain: Server tính TotalScore & Outcome (Pass/Fail)
    EvalHandler->>DB: Upsert Evaluation + Insert AuditLog
    API-->>Coord: 200 OK (EvaluationResponse)

    Coord->>API: POST /api/v1/placements/{id}/complete
    API->>CompHandler: HandleAsync(CompletePlacementCommand)
    CompHandler->>DB: Load Placement + kiểm tra tồn tại Evaluation
    CompHandler->>Domain: placement.Complete(utcNow) [AwaitingEvaluation -> Completed]
    CompHandler->>DB: Save Placement + Insert AuditLog
    API-->>Coord: 200 OK (Status = Completed)
```

---

## 5. Sơ đồ thực thể liên kết (ERD — PostgreSQL)

```mermaid
erDiagram
    Users {
        uuid Id PK
        varchar Email UK
        varchar FullName
        text PasswordHash
        varchar Role
        boolean IsActive
        timestamptz CreatedAtUtc
    }

    RefreshTokens {
        uuid Id PK
        uuid UserId FK
        text TokenHash UK
        timestamptz ExpiresAtUtc
        timestamptz RevokedAtUtc
        text ReplacedByTokenHash
        timestamptz CreatedAtUtc
    }

    InternshipPeriods {
        uuid Id PK
        varchar Name
        timestamptz StartDateUtc
        timestamptz EndDateUtc
        timestamptz ApplicationDeadlineUtc
        int MaxApplicationsPerStudent
        varchar Status
        timestamptz CreatedAtUtc
    }

    InternshipOpportunities {
        uuid Id PK
        uuid PeriodId FK
        varchar Title
        varchar Organization
        varchar Location
        varchar Field
        text Description
        text Requirements
        int Quota
        int AcceptedCount
        varchar Status
        xid xmin "Optimistic Concurrency"
    }

    Applications {
        uuid Id PK
        uuid PeriodId FK
        uuid StudentId FK
        uuid OpportunityId FK
        varchar Status
        text CoverLetter
        text ReviewReason
        timestamptz SubmittedAtUtc
        timestamptz ReviewedAtUtc
        uuid ReviewedById FK
    }

    Placements {
        uuid Id PK
        uuid ApplicationId FK, UK
        uuid PeriodId FK
        uuid StudentId FK
        uuid OpportunityId FK
        uuid SupervisorId FK
        varchar SupervisorName
        varchar SupervisorContact
        varchar Status
        text CancelReason
        timestamptz ConfirmedAtUtc
        timestamptz CompletedAtUtc
    }

    ProgressEntries {
        uuid Id PK
        uuid PlacementId FK
        date EntryDate
        text WorkSummary
        numeric HoursSpent
        text Feedback
        uuid FeedbackById FK
        timestamptz FeedbackAtUtc
    }

    Evaluations {
        uuid Id PK
        uuid PlacementId FK, UK
        uuid EvaluatorId FK
        numeric AttitudeScore
        numeric TechnicalScore
        numeric ReportingScore
        numeric TotalScore
        varchar Outcome
        text Comments
        timestamptz EvaluatedAtUtc
    }

    AuditLogs {
        uuid Id PK
        uuid ActorId FK
        varchar EntityType
        uuid EntityId
        varchar Action
        text Reason
        timestamptz CreatedAtUtc
    }

    Users ||--o{ RefreshTokens : "has"
    Users ||--o{ Applications : "submits (StudentId)"
    Users ||--o{ Applications : "reviews (ReviewedById)"
    Users ||--o{ Placements : "participates (StudentId)"
    Users ||--o{ Placements : "supervises (SupervisorId)"
    Users ||--o{ Evaluations : "evaluates (EvaluatorId)"
    Users ||--o{ AuditLogs : "performs (ActorId)"

    InternshipPeriods ||--o{ InternshipOpportunities : "contains"
    InternshipPeriods ||--o{ Applications : "scopes"
    InternshipPeriods ||--o{ Placements : "scopes"

    InternshipOpportunities ||--o{ Applications : "receives"
    InternshipOpportunities ||--o{ Placements : "hosts"

    Applications ||--o| Placements : "creates when Accepted"
    Placements ||--o{ ProgressEntries : "tracks"
    Placements ||--o| Evaluations : "scored by (1-0..1 MVP)"
```

---

## 6. Sơ đồ lớp kiến trúc Backend (Class Diagram — Clean Architecture + DDD)

Sơ đồ dưới đây minh họa rõ quan hệ **kế thừa (`<|--`)**, **triển khai interface (`<|..`)** và **phụ thuộc (`-->`)** giữa 4 tầng của Backend ASP.NET Core:

```mermaid
classDiagram
    %% ===== DOMAIN LAYER =====
    class Entity {
        <<abstract>>
        +Guid Id
    }
    class AggregateRoot {
        <<abstract>>
    }
    Entity <|-- AggregateRoot

    class InternshipPeriod {
        +string Name
        +DateTimeOffset StartDateUtc
        +DateTimeOffset EndDateUtc
        +DateTimeOffset ApplicationDeadlineUtc
        +int MaxApplicationsPerStudent
        +InternshipPeriodStatus Status
        +Open()
        +ExtendDeadline(newDeadline, reason)
        +Close()
        +Archive()
    }
    class InternshipOpportunity {
        +Guid PeriodId
        +string Title
        +int Quota
        +int AcceptedCount
        +InternshipOpportunityStatus Status
        +Publish()
        +Close()
        +ReserveSlot()
        +ReleaseSlot()
    }
    class Application {
        +Guid PeriodId
        +Guid StudentId
        +Guid OpportunityId
        +ApplicationStatus Status
        +string CoverLetter
        +Submit(utcNow)
        +StartReview()
        +Accept(reviewerId, utcNow)
        +Reject(reviewerId, reason, utcNow)
        +Withdraw(reason)
    }
    class Placement {
        +Guid ApplicationId
        +Guid PeriodId
        +Guid StudentId
        +PlacementStatus Status
        +Confirm(utcNow)
        +Cancel(reason, utcNow)
        +StartEvaluation()
        +Complete(utcNow)
    }
    class Evaluation {
        +Guid PlacementId
        +decimal AttitudeScore
        +decimal TechnicalScore
        +decimal ReportingScore
        +decimal TotalScore
        +EvaluationOutcome Outcome
        +string Comments
        +CalculateTotalScore()
    }

    AggregateRoot <|-- InternshipPeriod
    AggregateRoot <|-- InternshipOpportunity
    AggregateRoot <|-- Application
    AggregateRoot <|-- Placement
    AggregateRoot <|-- Evaluation

    %% ===== APPLICATION LAYER (INTERFACES & SERVICES) =====
    class IApplicationRepository {
        <<interface>>
        +GetByIdAsync(id, ct)
        +CountActiveByStudentInPeriodAsync(studentId, periodId, ct)
        +AddAsync(application, ct)
    }
    class IOpportunityRepository {
        <<interface>>
        +GetByIdAsync(id, ct)
        +SearchAsync(filter, ct)
        +AddAsync(opportunity, ct)
    }
    class IUnitOfWork {
        <<interface>>
        +SaveChangesAsync(ct)
    }
    class ICurrentUser {
        <<interface>>
        +Guid UserId
        +string Role
        +bool IsAuthenticated
    }
    class IClock {
        <<interface>>
        +DateTimeOffset UtcNow
    }
    class IApplicationService {
        <<interface>>
        +CreateDraftAsync(cmd, ct)
        +SubmitAsync(id, ct)
        +ReviewAsync(cmd, ct)
        +WithdrawAsync(id, reason, ct)
    }
    class ApplicationService {
        -IApplicationRepository _appRepo
        -IOpportunityRepository _oppRepo
        -IUnitOfWork _uow
        -ICurrentUser _currentUser
        -IClock _clock
        +CreateDraftAsync(cmd, ct)
        +SubmitAsync(id, ct)
        +ReviewAsync(cmd, ct)
        +WithdrawAsync(id, reason, ct)
    }

    IApplicationService <|.. ApplicationService
    ApplicationService --> IApplicationRepository
    ApplicationService --> IOpportunityRepository
    ApplicationService --> IUnitOfWork
    ApplicationService --> ICurrentUser
    ApplicationService --> IClock
    ApplicationService --> Application
    ApplicationService --> InternshipOpportunity

    %% ===== INFRASTRUCTURE LAYER (IMPLEMENTATIONS) =====
    class StudentSystemDbContext {
        +DbSet~InternshipPeriod~ InternshipPeriods
        +DbSet~InternshipOpportunity~ InternshipOpportunities
        +DbSet~Application~ Applications
        +DbSet~Placement~ Placements
        +DbSet~Evaluation~ Evaluations
        +SaveChangesAsync(ct)
    }
    class EfApplicationRepository {
        -StudentSystemDbContext _db
        +GetByIdAsync(id, ct)
        +CountActiveByStudentInPeriodAsync(studentId, periodId, ct)
        +AddAsync(application, ct)
    }
    class EfOpportunityRepository {
        -StudentSystemDbContext _db
        +GetByIdAsync(id, ct)
        +SearchAsync(filter, ct)
        +AddAsync(opportunity, ct)
    }
    class CurrentUser {
        -IHttpContextAccessor _accessor
        +Guid UserId
        +string Role
    }
    class SystemClock {
        +DateTimeOffset UtcNow
    }

    IUnitOfWork <|.. StudentSystemDbContext
    IApplicationRepository <|.. EfApplicationRepository
    IOpportunityRepository <|.. EfOpportunityRepository
    ICurrentUser <|.. CurrentUser
    IClock <|.. SystemClock
    EfApplicationRepository --> StudentSystemDbContext
    EfOpportunityRepository --> StudentSystemDbContext

    %% ===== API LAYER (CONTROLLERS & DTOS) =====
    class ApplicationsController {
        -IApplicationService _service
        +CreateDraft(CreateApplicationRequest)
        +Submit(Guid id)
        +Review(Guid id, ReviewApplicationRequest)
        +Withdraw(Guid id, WithdrawApplicationRequest)
    }
    class CreateApplicationRequest {
        +Guid OpportunityId
        +string CoverLetter
    }
    class ApplicationDetailResponse {
        +Guid Id
        +string Status
        +DateTimeOffset SubmittedAtUtc
    }

    ApplicationsController --> IApplicationService
    ApplicationsController ..> CreateApplicationRequest : receives
    ApplicationsController ..> ApplicationDetailResponse : returns
```
