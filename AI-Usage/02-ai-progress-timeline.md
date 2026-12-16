# AI Progress Timeline (Theo mẫu Mục VIII)

## Mốc 1 — Backlog và quy tắc nghiệp vụ của Đỗ Triệu Đức Phương · AI-001

Ngày 07–08/12/2026, Phương lập backlog, cập nhật danh mục tài liệu và bổ sung quy tắc nghiệp vụ tại `06855e1`, `7e27814`. Chưa có nhật ký gốc để xác định công cụ và model trong hai ngày này.

## Mốc 2 — Thiết kế PostgreSQL Schema, Ràng buộc & Concurrency Token (Tùng · `AI-002`, `AI-003`)
- **Initial state:** Đã có tài liệu ERD (`doc/09-database-erd.md`) nhưng chưa có cấu hình EF Core PostgreSQL, Migration và cơ chế bảo vệ cập nhật đồng thời.
- **AI action:** Tùng (`AI-002`, `AI-003`) sinh cấu hình Fluent API, khóa ngoại, Check Constraints, `StudentSystemDbContextFactory` và Migration PostgreSQL đầu tiên.
- **AI output:** Bộ schema PostgreSQL + migration khởi tạo; tuy nhiên bản đầu chưa có cơ chế chống ghi đè khi duyệt đơn đồng thời.
- **Human evaluation:** Đánh giá tình huống 2 tác nhân cùng xử lý một `Application` → bổ sung `xmin` concurrency token đặc thù của PostgreSQL.
- **Decision:** **Modified**.
- **Implementation:** Nhánh `feature/initial-postgresql-schema` — commits `45dc617`, `3bc9310`; được Đỗ Triệu Đức Phương review & merge qua PR #1 (`77b2575`).
- **Verification:** Kiểm tra migration PostgreSQL sinh đủ khóa ngoại, check constraints và token `xmin`.
- **Reflection:** Ràng buộc ở tầng CSDL (FK `Restrict`, `CHECK`, `xmin`) là lớp bảo vệ thứ hai cực kỳ quan trọng bên cạnh validation ở tầng Domain.

## Mốc 3 — Dựng kiến trúc 4 tầng Backend, Neon `.env` & 64 Tests + CI (Nguyễn Văn Trung · `AI-004`–`AI-007`)
- **Initial state:** Repository mới có template `WeatherForecast` và schema PostgreSQL của Tùng trên `develop`, chưa có 4 tầng Clean Architecture, Swagger JWT, kết nối Neon hay test tự động.
- **AI action:** Trung cùng Antigravity (`AI-004`–`AI-007`) dựng 4 project (`Domain`, `Application`, `Infrastructure`, `Api`), `EnvFileLoader`, tích hợp toàn bộ ràng buộc CSDL của Tùng, viết 64 test tự động và GitHub Actions CI.
- **AI output:**
  - Lần biên dịch đầu báo thiếu `AddHttpContextAccessor()` trong `Infrastructure` và lỗi ký tự `&` trong XML comment.
  - Khi chạy thật trên Neon, `EnsureCreatedAsync()` bị schema `neon_auth` đánh lừa không tạo bảng trong `public`.
  - Khi chạy Integration Test, 8 test trả `401` do `JwtBearer` bind key sớm và test tìm `"Đà Nẵng"` rỗng trên SQLite do hàm `LOWER()` không chuyển chữ `Đ`.
- **Human evaluation:** Đọc log biên dịch, log SQL Npgsql và stack trace test để truy tìm đúng nguyên nhân gốc.
- **Decision:** **Modified** — chuyển `AddHttpContextAccessor` sang API, đổi sang `IOptions<JwtOptions>`, sửa truy vấn tìm kiếm hỗ trợ Unicode tiếng Việt, dùng `CAST(... AS REAL)` cho Check Constraints để chạy được cả PostgreSQL & SQLite, và nâng cấp Neon sang EF Core Migrations.
- **Implementation:** `src/StudentSystem.*`, `tests/*`, `.github/workflows/backend-ci.yml` — commits `eb6056e`, `e078b40`, `941205e`, `4712ee0`, `0e131df`.
- **Verification:** `dotnet build` (0 warning), `dotnet test` 64/64 Passed, GitHub Actions xanh, Neon tạo bảng thành công.
- **Reflection:** Integration test toàn luồng phát hiện được cả lỗi thật về tiếng Việt và vòng đời DI mà unit test đơn lẻ dễ bỏ sót.

## Mốc 4 — Xây dựng 3 nền tảng Client (Mobile, Web, WPF Desktop) & Tái thiết kế UI (Phong & Phương · `AI-008`–`AI-012`)
- **Initial state:** Đã có Backend API và tài liệu màn hình, cần xây dựng giao diện người dùng cho Web, Desktop WPF và Mobile Expo.
- **AI action:** Phong (`AI-008`–`AI-011`) xây dựng ứng dụng Mobile React Native Expo (`mobile/`), Web React+Vite (`web/`), và Desktop WPF (`InternHub.Desktop`) đầy đủ các màn hình nghiệp vụ.
- **AI output:** Bản dựng đầy đủ 3 client; ở Desktop ban đầu thử nghiệm theme trắng + cam nhạt hiệu ứng neon (`fef4da1`) và xuất hiện lỗi chữ placeholder ô tìm kiếm bị đè lên nhãn phím tắt `Ctrl+K`.
- **Human evaluation:** Phong kiểm thử trực quan nhận thấy theme neon gây rối mắt, thiếu đồng bộ giữa Desktop và Web, đồng thời phát hiện lỗi đè chữ trên thanh tìm kiếm. Đỗ Triệu Đức Phương thực hiện review & merge lần lượt PR #5, #6, #7 vào `develop`.
- **Decision:** **Rejected & Modified** — loại bỏ theme neon, sửa dứt điểm lỗi đè chữ `Ctrl+K` (`7abcbd3`), và chuẩn hóa đồng bộ giao diện tối giản Đen – Trắng trên cả WPF (`b6754f1`) và Web (`3d77be9`).
- **Implementation:** `mobile/*`, `web/*`, `InternHub.Desktop/*` — commits `0465ca0`, `3101bdc`, `6125404`, `3032a21`, `fef4da1`, `7abcbd3`, `b6754f1`, `3d77be9`; merges `7db8bfb`, `96f828c`, `c3156a7`, `57e7d6b`.
- **Verification:** Chạy kiểm tra giao diện trực quan trên Web & WPF, các PR đều merge sạch không xung đột vào `develop`.
- **Reflection:** UI sinh nhanh bằng AI luôn cần người dùng chạy thử thật để phát hiện các lỗi thị giác nhỏ (như đè phím tắt `Ctrl+K`) và giữ phong cách thiết kế nhất quán.

## Mốc 5 — Deploy 2 tầng Render + Vercel + Neon (Nguyễn Văn Trung · `AI-013`)
- **Initial state:** Cần đưa cả Backend và Frontend lên môi trường public online ($0/tháng).
- **AI action:** Trung cùng Antigravity (`AI-013`) đánh giá phương án deploy, tạo multi-stage `Dockerfile` cho Render + cấu hình bind biến `PORT` động + triển khai `web/` lên Vercel và nối CORS.
- **AI output:** `Dockerfile`, `.dockerignore`, đoạn bind `PORT` trong `Program.cs`.
- **Human evaluation:** Xác nhận Vercel không chạy được .NET 9 Docker; Render Free yêu cầu bind theo `PORT` và `Cors__AllowedOrigins__0` phải khớp chính xác domain Vercel.
- **Decision:** **Rejected & Redirected** (từ chối deploy Backend lên Vercel → tách Render + Vercel + Neon).
- **Implementation:** `Dockerfile`, `.dockerignore`, `Program.cs` — commits `454edbb`, `00ff664`.
- **Verification:** `https://student-internship-api-lnxw.onrender.com/health` trả `Healthy`; Web Vercel gọi API thật thành công.
- **Reflection:** Tách rõ Frontend (Vercel) và Backend Docker (Render) giúp tối ưu chi phí $0 và dễ bảo trì.

## 15–16/12/2026 — Rà soát tích hợp và báo cáo của Phương · AI-012, AI-017, AI-018

- **Initial state:** CI của PR #5 chỉ kiểm tra .NET. Nhóm cần đối chiếu bản triển khai với yêu cầu SSI-04.
- **AI action:** Phương dùng OpenAI Codex với GPT-6 để đọc PR, chạy Expo và Vite, xem Vercel, đọc Swagger và rà soát đề.
- **AI output:** Nhận xét PR, danh sách chức năng và bản báo cáo tiếng Anh có ảnh chụp.
- **Human evaluation:** Phương gửi ảnh giao diện để đối chiếu, yêu cầu tách phần kiểm thử và thu gọn bảng phân công.
- **Decision:** **Modified**. Giữ 20 hạng mục chức năng trong bảng giao việc.
- **Implementation:** [Nhật ký và đầu ra](05-phuong-prompt-log.md) ghi mốc mã nguồn cho từng lần đánh giá.
- **Verification:** Codex đối chiếu giao diện Demo, số giờ và điểm. Kết quả thuộc phiên bản trước khi mở rộng SSI-04.
- **Reflection:** Cần ghi cả phiên bản và nguồn dữ liệu để tránh dùng ảnh cũ làm bằng chứng cho tính năng mới.

## Mốc 6 — Triển khai các hạng mục SSI-04 và gói nộp · AI-014 đến AI-016
- **Initial state:** Đối chiếu bảng SSI-04 và đề bài 10 trang còn thiếu XML/XSD, Dashboard aggregation & export, vai trò `LecturerSupervisor`/`CompanySupervisor`, `Companies`, `TrainingPrograms`, giới hạn sức chứa DN, chống trùng lịch liên kỳ, điểm danh, báo cáo cuối kỳ, EF Core Migration chuẩn và tài liệu `AI-Usage/`.
- **AI action:** Trung cùng Antigravity (`AI-014`–`AI-016`) mở rộng toàn bộ Backend (50 paths, 13 bảng), nối giao diện Web trên nền design system của Phong (`Reports` với 2 biểu đồ `Donut` + `BarList`, `Companies`, `Students`, `AttendancePanel`, `FinalReportPanel`), tạo `samples/xml/` và EF Core Migration `InitialSsi04Schema`.
- **AI output:** Bộ tính năng SSI-04 hoàn chỉnh trên cả Backend, Frontend, Neon và bộ file mẫu XML/XSD.
- **Human evaluation:** Sửa lỗi prop `variant="secondary"` không tồn tại trong `Button` của design system `web/`, chọn giải pháp link Google Drive có validate chặt thay vì lưu file lên ổ đĩa tạm của Render Free, và tách riêng `student3`/`student4` cho seed dữ liệu báo cáo để không xung đột luật `S23` với các test cũ.
- **Decision:** **Modified**.
- **Implementation:** `src/*`, `web/src/*`, `samples/xml/*`, `tests/*`, `AI-Usage/*` — commits `f10ea23`, `741e482`, `0aa7ef3`.
- **Verification:** `dotnet test` **67/67 Passed**, `npm run build` **0 lỗi**, Neon đủ 13 bảng + `__EFMigrationsHistory`, Render & Vercel đều live.
- **Reflection:** Việc kiểm thử hồi quy sau mỗi lần mở rộng giúp phát hiện sớm xung đột giữa dữ liệu seed và các quy tắc nghiệp vụ chặt như `S23`.

## 16/12/2026 — Đối chiếu hồ sơ của Phương · AI-019

Phương xác định Trung thực hiện các thay đổi trong ảnh tổng hợp. Codex với GPT-6 kiểm tra commit `0aa7ef3` và cập nhật sổ công cụ, nhật ký, đánh giá đầu ra và bảng đóng góp theo phạm vi từng người. Phần trăm đóng góp và xác nhận cá nhân do nhóm quyết định.
