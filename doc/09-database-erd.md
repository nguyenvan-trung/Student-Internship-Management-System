# ERD và migration cơ sở dữ liệu

Thiết kế PostgreSQL cho demo MVP theo [quy định T-001](01-business-requirements.md#8-quy-định-demo-mvp-t-001) và [backlog CSDL](08-team-backlog.md#a--chuẩn-bị-và-thống-nhất-phạm-vi). Sơ đồ thể hiện các bảng nghiệp vụ. EF Core tạo các bảng Identity quản lý vai trò, quyền và liên kết tài khoản cùng bảng _Users_.

~~~mermaid
erDiagram
    Departments ||--o{ Users : "quản lý tài khoản"
    Departments ||--o{ InternshipPeriods : "quản lý kỳ"
    Users ||--o{ RefreshTokens : "có phiên"
    InternshipPeriods ||--o{ InternshipOpportunities : "có vị trí"
    HostOrganizations ||--o{ InternshipOpportunities : "tiếp nhận"
    Users ||--o{ Applications : "nộp"
    Users |o--o{ Applications : "xét duyệt"
    InternshipOpportunities ||--o{ Applications : "nhận hồ sơ"
    Applications ||--o| Placements : "tạo đợt"
    Placements ||--o{ ProgressEntries : "có nhật ký"
    ProgressEntries ||--o{ ProgressFeedback : "có phản hồi"
    Users ||--o{ ProgressFeedback : "phản hồi"
    Placements ||--o| Evaluations : "có phiếu"
    Users ||--o{ Evaluations : "đánh giá"
    Users |o--o{ Evaluations : "chốt điểm"
    Users ||--o{ AuditLogs : "thực hiện"

    Departments {
        uuid Id PK
        string Code UK
        string Name
    }
    Users {
        uuid Id PK
        uuid DepartmentId FK
        string FullName
        string Email
        bool IsActive
    }
    RefreshTokens {
        uuid Id PK
        uuid UserId FK
        string TokenHash UK
        timestamptz ExpiresAtUtc
        timestamptz RevokedAtUtc
    }
    InternshipPeriods {
        uuid Id PK
        uuid DepartmentId FK
        string Name
        timestamptz StartAtUtc
        timestamptz EndAtUtc
        timestamptz ApplicationDeadlineUtc
        string ParticipationConditions
        string Status
    }
    HostOrganizations {
        uuid Id PK
        string Name
    }
    InternshipOpportunities {
        uuid Id PK
        uuid PeriodId FK
        uuid OrganizationId FK
        string Title
        string Description
        string Requirements
        string Location
        string Field
        int Quota
        int AcceptedCount
        string Status
        xid xmin "kiểm soát cập nhật đồng thời"
    }
    Applications {
        uuid Id PK
        uuid StudentId FK
        uuid OpportunityId FK
        uuid PeriodId FK
        string CoverLetter
        string Status
        int SubmissionSlot
        timestamptz CreatedAtUtc
        timestamptz UpdatedAtUtc
        timestamptz SubmittedAtUtc
        uuid ReviewedById FK
        timestamptz ReviewedAtUtc
        string DecisionReason
        xid xmin "kiểm soát cập nhật đồng thời"
    }
    Placements {
        uuid Id PK
        uuid ApplicationId FK, UK
        string SupervisorName
        string SupervisorEmail
        timestamptz ConfirmedAtUtc
        string Status
    }
    ProgressEntries {
        uuid Id PK
        uuid PlacementId FK
        date WorkDate
        string WorkContent
        string Result
        string Difficulty
        string NextPlan
        timestamptz CreatedAtUtc
        timestamptz UpdatedAtUtc
    }
    ProgressFeedback {
        uuid Id PK
        uuid ProgressEntryId FK
        uuid AuthorId FK
        string Content
        bool RequestsChanges
        timestamptz CreatedAtUtc
    }
    Evaluations {
        uuid Id PK
        uuid PlacementId FK, UK
        uuid EvaluatorId FK
        int WorkCompletionScore
        int ResultQualityScore
        int ProfessionalismScore
        int CollaborationScore
        int TotalScore "CSDL cộng bốn tiêu chí"
        string Summary
        uuid FinalizedById FK
        timestamptz FinalizedAtUtc
    }
    AuditLogs {
        uuid Id PK
        uuid ActorId FK
        string EntityType
        uuid EntityId
        string Action
        string PreviousStatus
        string NewStatus
        string Reason
        timestamptz CreatedAtUtc
    }
~~~

## Quy tắc đã thể hiện trong CSDL

| Quy tắc | Cách áp dụng |
|---|---|
| Phạm vi khoa | Mỗi tài khoản và mỗi kỳ thuộc một khoa trong MVP. Vị trí thuộc khoa của kỳ. API dùng các quan hệ này để kiểm tra vai trò, khoa và quyền sở hữu. |
| Một hồ sơ hiệu lực cho mỗi vị trí | Chỉ mục duy nhất trên cặp sinh viên–vị trí tính các trạng thái _Submitted_, _UnderReview_ và _Accepted_. _Draft_, _Rejected_ và _Withdrawn_ có thể tồn tại trong lịch sử. |
| Hai hồ sơ hiệu lực cho mỗi kỳ | Mỗi hồ sơ hiệu lực giữ một trong hai số lượt 1 hoặc 2 trong phạm vi sinh viên–kỳ. Chỉ mục duy nhất chặn hai hồ sơ giữ cùng số lượt. Khóa ngoại ghép _(OpportunityId, PeriodId)_ giữ kỳ của hồ sơ khớp kỳ của vị trí. |
| Chỉ tiêu, quyết định và đợt thực tập | Chỉ tiêu dương và số được nhận nằm từ 0 đến chỉ tiêu. _xmin_ trên _InternshipOpportunities_ và _Applications_ phát hiện cập nhật đồng thời trên vị trí hoặc cùng một hồ sơ (ví dụ duyệt nhận và từ chối chạy song song). Khóa duy nhất trên _Placements.ApplicationId_ giới hạn một đợt trên mỗi hồ sơ. Đợt suy ra sinh viên và vị trí từ hồ sơ. |
| Lý do từ chối, tiến độ và điểm | Hồ sơ bị từ chối cần thông tin người xét, thời điểm xét và lý do để hiển thị. Nhật ký có nhiều phản hồi, mỗi phản hồi có tác giả. Mỗi đợt có tối đa một phiếu với điểm nguyên theo bốn khoảng của T-001 và tổng cộng tự động. |
| Lịch sử | Ghi người thực hiện, đối tượng, hành động và thời điểm. Lưu trạng thái trước và sau khi có chuyển trạng thái. Cặp _(EntityType, EntityId)_ dùng để truy vết nhiều loại đối tượng. |

## Ghi dữ liệu từ API

- Khi nộp, lấy _PeriodId_ từ vị trí và chọn lượt còn trống trong hai lượt. Lưu trạng thái, lượt và lịch sử trong cùng giao dịch. Khi hồ sơ hết hiệu lực, đặt _SubmissionSlot_ về _null_ trong cùng lần ghi. Nếu hai lượt nộp tranh cùng số lượt, đọc lại sau khi giao dịch lỗi đã rollback và thử lượt còn trống nếu còn đủ điều kiện. Trùng vị trí hoặc hết lượt trả xung đột cho người nộp.
- Khi duyệt hoặc từ chối, kiểm tra người duyệt, trạng thái và chỉ tiêu (nếu duyệt nhận). Cập nhật trạng thái hồ sơ, tăng _AcceptedCount_, tạo đợt (khi duyệt nhận) và ghi lịch sử trong cùng giao dịch. Nếu _xmin_ trên _Applications_ hoặc _InternshipOpportunities_ báo xung đột, hoặc tạo đợt lỗi, rollback toàn bộ thao tác và trả xung đột.
- API còn cần kiểm tra giờ khóa nộp, quyền rút, quyền xem theo khoa, điều kiện chuyển trạng thái, xác nhận đợt và khóa chỉnh sửa đánh giá sau khi công bố. Dùng UTC trong CSDL và hiển thị theo _Asia/Ho_Chi_Minh_.

## Chạy migration

Từ thư mục gốc, với .NET 10 SDK và PostgreSQL local đang chạy, thay thông tin mẫu trong `ConnectionStrings__StudentSystem` bằng thông tin kết nối của bạn. Dùng database riêng cho local và test, ví dụ `sims_dev` và `sims_test`, với tài khoản có quyền thay đổi schema trên database đích.

~~~powershell
$dbProject = 'src/StudentSystem.Infrastructure/StudentSystem.Infrastructure.csproj'
$env:ConnectionStrings__StudentSystem = 'Host=localhost;Database=sims_dev;Username=<user>;Password=<password>'
dotnet tool restore
dotnet restore $dbProject
dotnet ef database update --project $dbProject --startup-project $dbProject
~~~

Chạy lại _database update_ trên cùng database để kiểm tra migration đã được ghi nhận. Dùng lệnh sau để kiểm tra model và snapshot còn đồng bộ.

~~~powershell
dotnet ef migrations has-pending-model-changes --project $dbProject --startup-project $dbProject
~~~

## Kiểm tra trên PostgreSQL

Đã áp dụng migration lần đầu trên hai CSDL riêng và chạy lại trên CSDL test. Lần chạy lại không áp dụng thêm thay đổi. Model EF Core khớp snapshot.

Các ca thử đã đạt gồm nộp trùng vị trí, hai hồ sơ tranh lượt nộp cuối, nộp lại sau từ chối, hai người duyệt tranh suất cuối, rollback khi ghi lịch sử lỗi, đợt trùng hồ sơ và tính tổng điểm đánh giá.
