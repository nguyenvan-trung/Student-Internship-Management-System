# AI Progress Timeline (Theo mẫu Mục VIII)

## Mốc 1 — Dựng kiến trúc 4 tầng Backend & Swagger JWT (`AI-001`)
- **Initial state:** Repository mới có template `WeatherForecast` mẫu và bộ tài liệu thiết kế trong `doc/`.
- **AI action:** Antigravity (`AI-001`) đề xuất và sinh cấu trúc 4 project Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).
- **AI output:** 4 máy trạng thái, 9 services, 9 controllers, `ExceptionHandlingMiddleware`, `AuthorizationPolicies`, Swagger UI có nút Authorize JWT.
- **Human evaluation:** Kiểm tra biên dịch phát hiện `AddHttpContextAccessor()` không tồn tại trong `Infrastructure` (chỉ có `Http.Abstractions`) và lỗi ký tự `&` trong XML doc comment.
- **Decision:** **Modified** — chuyển đăng ký `AddHttpContextAccessor()` sang `Program.cs` và escape `&amp;`.
- **Implementation:** `src/StudentSystem.*`, commit `eb6056e`.
- **Verification:** `dotnet build` 0 lỗi, 0 cảnh báo; gọi thử `/health`, `/swagger/v1/swagger.json`, kiểm chứng `403 Forbidden` khi Student gọi API Admin.
- **Reflection:** Tách tầng sạch giúp dễ thay thế tầng Persistence và viết test độc lập.

## Mốc 2 — Kết nối Neon PostgreSQL qua `.env` & xử lý `neon_auth` (`AI-002`)
- **Initial state:** Cần kết nối Neon PostgreSQL từ file `.env` cục bộ mà không lộ mật khẩu lên Git.
- **AI action:** Antigravity (`AI-002`) tạo `EnvFileLoader.cs`, `.env.example`, hàm `NormalizePostgresConnectionString` và thêm `.env` vào `.gitignore`.
- **AI output:** Kết nối Neon thành công nhưng `EnsureCreatedAsync()` bỏ qua tạo bảng do Neon có sẵn schema `neon_auth`.
- **Human evaluation:** Đọc log SQL từ Npgsql phát hiện `pg_class` trả `COUNT(*) > 0` vì các bảng của `neon_auth`, dẫn tới lỗi `42P01: relation "Users" does not exist`.
- **Decision:** **Modified** — kiểm tra cụ thể schema `public`, sau đó nâng cấp lên EF Core Migrations (`MigrateAsync`) với bảng `__EFMigrationsHistory`.
- **Implementation:** `DbInitializer.cs`, `Persistence/Migrations/*`, commit `eb6056e` và commit Migration `InitialSsi04Schema`.
- **Verification:** Kiểm tra trực tiếp trên Neon Console thấy đủ 13 bảng + `__EFMigrationsHistory` trong `public`.
- **Reflection:** Không bao giờ giả định `EnsureCreatedAsync()` hoạt động giống nhau trên mọi dịch vụ managed PostgreSQL.

## Mốc 3 — Bộ kiểm thử tự động 64→67 Tests & GitHub Actions CI (`AI-003`, `AI-004`)
- **Initial state:** Chưa có test tự động và pipeline CI.
- **AI action:** Antigravity (`AI-003`, `AI-004`) viết 40 Domain Unit Tests, 27 API Integration Tests (`WebApplicationFactory` + `FakeClock`) và workflow `.github/workflows/backend-ci.yml`.
- **AI output:** Lần chạy đầu 8 test trả `401` do `JwtBearer` bind key sớm trong `Program.cs`; lần chạy 64 test phát hiện lỗi tìm kiếm `"Đà Nẵng"` trên SQLite.
- **Human evaluation:** Đối chiếu stack trace xác định 2 lỗi thật: lệch `JwtOptions` khi override cấu hình test và `LOWER()` không chuyển chữ `Đ` trên SQLite.
- **Decision:** **Modified** — cấu hình `JwtBearerOptions` qua `IOptions<JwtOptions>` và sửa truy vấn tìm kiếm trong `OpportunityRepository`.
- **Implementation:** `Program.cs`, `Repositories.cs`, `tests/*`, `.github/workflows/backend-ci.yml`.
- **Verification:** `dotnet test` đạt **67/67 Passed**; GitHub Actions CI xanh 100%.
- **Reflection:** Integration test toàn luồng phát hiện được cả lỗi thật về tiếng Việt và vòng đời cấu hình DI.

## Mốc 4 — Deploy 2 tầng Render + Vercel + Neon (`AI-005`)
- **Initial state:** Cần đưa cả Backend và Frontend lên môi trường public online ($0/tháng).
- **AI action:** Antigravity (`AI-005`) từ chối phương án chạy C# trên Vercel, đề xuất và tạo multi-stage `Dockerfile` cho Render + cấu hình `PORT` động + hướng dẫn deploy `web/` lên Vercel và gắn CORS.
- **AI output:** `Dockerfile`, `.dockerignore`, đoạn bind `PORT` trong `Program.cs`.
- **Human evaluation:** Xác minh Render gói Free yêu cầu bind theo biến môi trường `PORT`, và cần cấu hình chính xác `Cors__AllowedOrigins__0` trùng domain Vercel (không dấu `/` cuối).
- **Decision:** **Accepted & Verified**.
- **Implementation:** `Dockerfile`, `.dockerignore`, `Program.cs` (commits `454edbb`, `00ff664`).
- **Verification:** `https://student-internship-api-lnxw.onrender.com/health` trả `Healthy`; Web Vercel gọi API thật thành công.
- **Reflection:** Tách rõ Frontend (Vercel) và Backend Docker (Render) giúp tối ưu chi phí $0 và dễ bảo trì.

## Mốc 5 — Hoàn thiện toàn bộ 20 hạng mục SSI-04 (Backend + Frontend + XML + Reports) (`AI-006`, `AI-007`, `AI-008`)
- **Initial state:** Đối chiếu bảng SSI-04 còn thiếu XML/XSD, Dashboard aggregation & export, vai trò `LecturerSupervisor`/`CompanySupervisor`, `Companies`, `TrainingPrograms`, giới hạn sức chứa DN, chống trùng lịch liên kỳ, điểm danh và báo cáo cuối kỳ.
- **AI action:** Antigravity (`AI-006..008`) triển khai đầy đủ Domain, Application, Infrastructure, 6 Controllers mới, bộ trang Web mới (`Reports`, `Companies`, `Students`, `AttendancePanel`, `FinalReportPanel`), bộ file mẫu `samples/xml/` và EF Core Migration.
- **AI output:** 50 endpoint paths, 13 bảng, 2 biểu đồ (`Donut` + `BarList`) trên `/reports`, kiểm tra chặt link Google Drive.
- **Human evaluation:** Sửa lỗi prop `variant="secondary"` không tồn tại trong `Button` của design system `web/`, và tách riêng `student3`/`student4` cho seed dữ liệu báo cáo để tránh xung đột `S23` với các integration test cũ.
- **Decision:** **Modified**.
- **Implementation:** `src/*`, `web/src/*`, `samples/xml/*`, `tests/*`, `AI-Usage/*`.
- **Verification:** `dotnet test` **67/67 Passed**, `npm run build` **0 lỗi**, Render & Vercel đều live.
- **Reflection:** Việc kiểm thử hồi quy sau mỗi lần mở rộng giúp phát hiện sớm xung đột giữa dữ liệu seed và các quy tắc nghiệp vụ chặt như `S23`.
