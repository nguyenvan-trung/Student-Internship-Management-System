# Kiến trúc và công nghệ

**Trạng thái:** Hiện trạng được ghi riêng; công nghệ đích dưới đây là đề xuất cụ thể cho đồ án, chưa phải cấu hình đã triển khai. Dịch vụ cloud có thể phát sinh chi phí; kiểm tra giá, quota và khu vực lưu dữ liệu trước khi tạo tài nguyên.

## 1. Hiện trạng repository

| Thành phần | Bằng chứng hiện có | Giới hạn hiện tại |
|---|---|---|
| API | `StudentSystem.api`, ASP.NET Core Web API, .NET 9; Controllers và OpenAPI được đăng ký | Controller mẫu WeatherForecast; OpenAPI chỉ ánh xạ trong Development; chưa thấy nghiệp vụ, xác thực hoặc database |
| Client | `Web`, WPF, .NET 9 Windows | Ứng dụng giao diện desktop chính theo quyết định của nhóm |
| Dữ liệu | Chưa thấy cấu hình database/provider trong project được kiểm tra | Chưa xác định schema, migration hay backup |
| Kiểm thử/phát hành | Chưa thấy project test hoặc workflow CI | Chưa có bằng chứng pipeline hoặc môi trường production |

### Lưu ý vòng đời .NET

Repository đang target .NET 9. Microsoft ghi ngày hết hỗ trợ của .NET 9 là **09-11-2026**. Vì tài liệu này được cập nhật sau mốc đó, đề xuất nâng API và client .NET lên **.NET 10 LTS** trước khi phát hành công khai; .NET 10 được hỗ trợ đến 13-11-2028. Nguồn: [chính sách hỗ trợ .NET](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support).

## 2. Công nghệ đích đề xuất

| Lớp | Lựa chọn | Lý do/ghi chú |
|---|---|---|
| Desktop UI | WPF + MVVM, .NET 10 LTS, Windows | Ứng dụng giao diện người dùng chính; View/ViewModel gọi API bằng HTTPS qua service/client |
| API | ASP.NET Core Web API, .NET 10 LTS | Nâng từ .NET 9 trước khi public; cung cấp JSON/OpenAPI |
| ORM | EF Core phiên bản tương thích .NET 10 | Mapping và migrations cho database quan hệ |
| Database | PostgreSQL (Docker local cho dev/CI; Azure Database for PostgreSQL Flexible Server khi deploy cloud) | Quan hệ rõ ràng giữa sinh viên, kỳ, vị trí thực tập, hồ sơ, đợt thực tập và đánh giá; dịch vụ managed giảm việc tự vận hành database |
| File, nếu cần | Azure Blob Storage | Lưu CV/minh chứng tách khỏi database, có quyền truy cập riêng |
| Hosting API | Azure App Service (Linux) | Host ASP.NET Core Web API; WPF không chạy trên App Service |
| Domain/proxy | Cloudflare DNS/proxy, tùy chọn | Quản lý domain và đưa proxy trước API, ví dụ `api.example.edu` |
| CI/CD | GitHub Actions nếu mã nguồn ở GitHub | Build/test theo pull request, deploy staging sau khi CI đạt |
| Secrets | Azure Key Vault hoặc App Service settings được bảo vệ | Không commit connection string, khóa hay token |

Đề xuất database chính là **PostgreSQL + EF Core/Npgsql**. Nếu môn học hoặc nhóm đã quen SQL Server, có thể thay bằng SQL Server và provider EF Core phù hợp; cần chốt một engine trước khi viết schema/migration. WPF chỉ gọi API; không đưa connection string database vào client và không kết nối database trực tiếp từ ứng dụng desktop.

## 3. Kiến trúc WPF client và đường đi dữ liệu

WPF là ứng dụng giao diện chạy trên Windows. ASP.NET Core Web API chạy trên server và xử lý nghiệp vụ; PostgreSQL chỉ được API truy cập. Người dùng cài/chạy ứng dụng WPF trên máy Windows, ứng dụng gọi API qua HTTPS.

Phần server được tổ chức theo **Clean Architecture + DDD**: Domain giữ mô hình và quy tắc thực tập; Application điều phối use case; Infrastructure nối PostgreSQL, xác thực và lưu trữ; API là điểm vào HTTP. WPF là client ngoài, gọi API và không tham chiếu trực tiếp Domain/Application server. Dependency hướng vào trong, chi tiết ở [ADR-0001](adr/0001-clean-architecture-ddd.md).

```text
Ứng dụng WPF trên Windows
  -> HTTPS https://api.example.edu
  -> Cloudflare DNS/proxy (tùy chọn)
  -> Azure App Service: ASP.NET Core Web API
  -> Application -> Domain
  -> Infrastructure -> Azure Database for PostgreSQL
  -> Azure Blob Storage (tệp, nếu cần)

GitHub Actions: build/test API + build WPF Windows artifact -> deploy API staging
```

WPF được publish thành artifact/gói phân phối cho Windows; API mới là thành phần public trên server. API base URL được cấu hình theo môi trường; không nhúng secrets vào WPF vì binary được phát cho người dùng có thể bị kiểm tra. Microsoft có hướng dẫn cho [ASP.NET Core trên Azure App Service](https://learn.microsoft.com/en-us/azure/app-service/configure-language-dotnetcore) và [Azure Database for PostgreSQL Flexible Server](https://learn.microsoft.com/en-us/azure/postgresql/flexible-server/overview).

### Mô hình miền và tên gọi

Bounded context ban đầu là **Quản lý thực tập**. Mô hình đề xuất dùng các aggregate `InternshipPeriod`, `InternshipOpportunity`, `Application`, `Placement`; `ProgressEntry`/`Evaluation` tách riêng khi có vòng đời độc lập. Các aggregate tham chiếu nhau bằng ID để giữ transaction boundary nhỏ. Luật chuyển trạng thái hồ sơ nằm trong `Application`, không nằm ở controller hay UI. Thuật ngữ tiếng Việt chuẩn hóa trong [GLOSSARY.md](../GLOSSARY.md).

- API public dùng hostname như `api.example.edu`.
- WPF dùng base URL theo môi trường, ví dụ local/staging/production; không cần browser CORS vì đây là ứng dụng desktop native.

## 4. Cơ chế xác thực và quản lý phiên (WPF ↔ API)

- **Cơ chế đề xuất:** **JWT Bearer (Access Token ngắn hạn, ví dụ 15–30 phút) + Refresh Token** có lưu hash ở PostgreSQL để hỗ trợ thu hồi (revoke) khi đăng xuất hoặc khóa tài khoản, kèm rotation khi làm mới token.
- **Lưu trữ ở WPF:** Access Token chỉ giữ trong bộ nhớ (`in-memory`). Nếu có tính năng "Ghi nhớ đăng nhập", Refresh Token phải được mã hóa bằng **Windows DPAPI** (`ProtectedData` với `DataProtectionScope.CurrentUser`), tuyệt đối không lưu plaintext trong file cấu hình hay registry.
- **Luồng hết phiên:** Khi API trả `401 Unauthorized`, HTTP client ở WPF tự động gọi `/api/v1/auth/refresh` một lần (có khóa tránh gọi lặp song song); nếu refresh thất bại, xóa phiên cục bộ và điều hướng về màn hình đăng nhập với thông báo rõ ràng.
- **Mật khẩu:** Hash phía server bằng `ASP.NET Core Identity` (`PasswordHasher` / PBKDF2) hoặc Argon2id; không tự viết thuật toán hash.

## 5. Thiết kế dữ liệu cốt lõi và ràng buộc đồng thời (PostgreSQL)

Mô hình dữ liệu tối thiểu tương ứng với các aggregate trong Domain:

```text
Users (Id, Email, PasswordHash, Role, IsActive, ...)
  │
  ├──< Applications (Id, StudentId, OpportunityId, Status, CoverLetter, SubmittedAt, ...)
  │       │ (1-0..1 khi Accepted)
  │       └── Placements (Id, ApplicationId, StudentId, OpportunityId, SupervisorId, Status, ...)
  │               ├──< ProgressEntries (Id, PlacementId, EntryDate, Content, Feedback, ...)
  │               └──< Evaluations (Id, PlacementId, EvaluatorId, TotalScore, Comments, ...)
  │
InternshipPeriods (Id, Name, StartDate, EndDate, ApplicationDeadline, Status, ...)
  └──< InternshipOpportunities (Id, PeriodId, Title, Organization, Quota, AcceptedCount, RowVersion/xmin, ...)

AuditLogs (Id, ActorId, EntityType, EntityId, Action, Reason, CreatedAtUtc, ...)
RefreshTokens (Id, UserId, TokenHash, ExpiresAtUtc, RevokedAtUtc, ...)
```

**Các ràng buộc bảo vệ tính toàn vẹn ở mức database:**
- **Chống nộp trùng:** Partial unique index trên `Applications(StudentId, OpportunityId)` với các trạng thái còn hiệu lực (không tính `Withdrawn`/`Rejected` nếu quy định cho nộp lại).
- **Chống tạo trùng đợt thực tập:** Unique index trên `Placements(ApplicationId)`.
- **Chống vượt chỉ tiêu khi duyệt đồng thời:** Dùng optimistic concurrency của PostgreSQL (`xmin` system column cấu hình qua EF Core `IsRowVersion()`) trên `InternshipOpportunities` kết hợp kiểm tra `AcceptedCount < Quota` trong cùng transaction; trả `409 Conflict` nếu xảy ra xung đột đồng thời.
- **Thời gian:** Mọi cột thời gian lưu `timestamptz` (UTC). Trong demo, WPF hiển thị theo `Asia/Ho_Chi_Minh` (UTC+07:00). [Quy định demo MVP](01-business-requirements.md#8-quy-định-demo-mvp-t-001)

## 6. Hai mô hình public (tùy chọn khi deploy online)

### Mô hình A — Azure (đề xuất chính nếu triển khai cloud)

1. Đẩy source lên GitHub; GitHub Actions restore, build API, chạy test và build WPF Windows artifact.
2. Khi CI đạt, deploy API lên staging của Azure App Service; cài bản WPF demo riêng trên máy Windows.
3. App Service đọc connection string/secrets từ cấu hình bảo vệ; kết nối Azure Database for PostgreSQL.
4. Dùng Azure Blob Storage nếu cần lưu tệp ở giai đoạn 2.
5. Gắn hostname API; có thể quản lý DNS/proxy qua Cloudflare.
6. Chỉ promote API và phân phối WPF production sau khi xác nhận quyền truy cập, backup/restore, log, HTTPS và phê duyệt dùng dữ liệu thật.

Azure App Service phù hợp host server .NET; database managed giảm phần việc cài đặt/patch/backup do nhóm tự gánh. Cần kiểm tra quota, region, chứng chỉ và chi phí hiện hành trong subscription trước khi bắt đầu.

### Mô hình B — VPS/Server tự quản lý + Cloudflare Tunnel (cho demo/lab)

```text
WPF trên Windows -> Cloudflare public API hostname -> Tunnel -> cloudflared trên VPS/Server
                                                            -> ASP.NET Core API localhost:8080
                                                            -> PostgreSQL mạng nội bộ
```

Cài API/container và `cloudflared` trên máy chủ có kết nối Internet; tạo Tunnel route hostname public đến cổng local của API. WPF gọi hostname API này. Tunnel mở kết nối outbound nên không cần public IP hoặc mở inbound port trên origin. Database không tạo public route. Tunnel hữu ích cho demo hoặc lab; người vận hành vẫn phải tự lo OS/container updates, firewall, database backup, logs, uptime và khôi phục. Tunnel đơn lẻ cũng không tạo high availability. Xem [Cloudflare Tunnel](https://developers.cloudflare.com/tunnel/) và [hướng dẫn publish application](https://developers.cloudflare.com/tunnel/get-started/).

Không nên dùng máy cá nhân tại nhà làm production cho dữ liệu thật vì điện, mạng, router, backup và cập nhật đều trở thành trách nhiệm vận hành của nhóm.

### Cloudflare đứng ở đâu?

```text
WPF --HTTPS--> Cloudflare DNS/proxy --HTTPS--> Azure App Service hoặc API origin qua Tunnel
```

Cloudflare là lớp DNS/proxy trước API; ASP.NET Core vẫn chạy trên App Service/VPS. WPF dùng HTTPS tới API; xác thực và phân quyền ở API, không dựa vào bí mật đặt trong client. Nếu bật proxy, kiểm tra TLS giữa client, Cloudflare và origin; tránh cấu hình bỏ xác minh chứng chỉ. Xem [Cloudflare proxy status](https://developers.cloudflare.com/dns/proxy-status/).

## 7. Bảo mật và vận hành

- Bắt buộc HTTPS; secrets lấy từ secret store hoặc cấu hình môi trường được bảo vệ.
- Xác thực và kiểm tra quyền tại API; kiểm tra quyền sở hữu hồ sơ/đợt thực tập để ngăn truy cập ID của người khác (IDOR).
- PostgreSQL chỉ nhận kết nối từ app/network cần thiết; không mở cổng database cho toàn Internet.
- Validate dữ liệu phía server; giới hạn loại/kích thước tệp, đổi tên tệp khi lưu và không tin MIME do client gửi.
- Tệp minh chứng không public mặc định; kiểm tra quyền hoặc dùng link có thời hạn khi tải trực tiếp.
- Nếu sau này có browser client, CORS chỉ cho phép đúng origin; quy tắc CORS không thay thế authentication/authorization.
- Không công khai Swagger/OpenAPI không được bảo vệ nếu tài liệu chứa endpoint nội bộ.
- Log request ID, lỗi và thao tác cần truy vết; không log mật khẩu, token hoặc dữ liệu cá nhân không cần thiết.
- Xác định backup/restore, cập nhật dependency và chính sách lưu/xóa dữ liệu trước khi nhận dữ liệu thật.

## 8. Việc cần nhóm xác nhận trước khi tạo hạ tầng

- Có triển khai staging online (Azure hoặc VPS) không, hay chạy local bằng Docker PostgreSQL cho phạm vi đồ án?
- Phiên bản Windows tối thiểu và cách phân phối/cập nhật ứng dụng WPF?
- Máy phát triển và CI đã sẵn sàng .NET 10 SDK chưa trước khi nâng từ .NET 9?
- Ngân sách tối đa và khu vực lưu dữ liệu (nếu dùng cloud)?
- Có upload tài liệu ở giai đoạn đầu không; ai chịu trách nhiệm vận hành và backup?

## 9. Cấu hình môi trường đề xuất

| Môi trường | Mục đích | Dữ liệu |
|---|---|---|
| Local | Phát triển cá nhân | Dữ liệu giả, secrets cục bộ không commit |
| CI | Build và kiểm thử | Dữ liệu test có thể tạo lại |
| Staging | Demo/kiểm thử gần production | Dữ liệu giả hoặc đã ẩn danh |
| Production (tùy chọn) | Dùng thật sau phê duyệt | Dữ liệu thật, backup và kiểm soát truy cập |

Không dùng dữ liệu sinh viên thật trong local/CI/staging nếu chưa có cơ sở và biện pháp bảo vệ phù hợp.
