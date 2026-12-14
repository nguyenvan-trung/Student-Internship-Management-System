# Hệ thống Quản lý Thực tập Sinh viên (Student Internship Management System — Backend API)

Backend RESTful API xây dựng bằng **ASP.NET Core (.NET 9)** theo kiến trúc **Clean Architecture + Domain-Driven Design (DDD)**, tách biệt rõ 4 tầng nghiệp vụ và phân quyền chặt chẽ theo từng vai trò (`SystemAdministrator`, `InternshipCoordinator`, `Student`).

Hệ thống hỗ trợ chạy và kiểm thử trực quan qua **Swagger UI (tích hợp JWT Authorize)**, kết nối linh hoạt **Neon PostgreSQL (Cloud)** hoặc **SQLite (Local)** qua file `.env`, đi kèm bộ **64 test cases tự động** (Domain Unit Tests + End-to-End API Integration Tests).

---

## 1. Kiến trúc & Cấu trúc thư mục

```text
Student-Internship-Management-System/
├── Student Internship Management System.sln
├── .env.example                                  # Mẫu cấu hình môi trường (copy thành .env)
├── doc/                                          # Tài liệu đặc tả nghiệp vụ, kỹ thuật, API, sơ đồ
├── src/
│   ├── StudentSystem.Domain/                     # Tầng 1: Entities, 4 State Machines, Value Objects (0 dependency)
│   ├── StudentSystem.Application/                # Tầng 2: Use Cases, Ports (Interfaces), Services, FluentValidation
│   ├── StudentSystem.Infrastructure/             # Tầng 3: EF Core (Npgsql/SQLite), Repositories, JWT, Seed
│   └── StudentSystem.Api/                        # Tầng 4: Controllers (/api/v1), Policies, ExceptionMiddleware, Swagger
└── tests/
    ├── StudentSystem.Domain.Tests/               # 40 Unit Tests (4 State Machines, Quota, EvaluationScores)
    └── StudentSystem.Api.IntegrationTests/       # 24 End-to-End API Integration Tests (HTTP, JWT, Role, IDOR, FakeClock)
```

---

## 2. Yêu cầu môi trường

- **.NET 9 SDK** (kiểm tra bằng lệnh `dotnet --version`).
- **Git**.
- **Cơ sở dữ liệu:**
  - Chạy nhanh tại máy: **SQLite** (tích hợp sẵn, không cần cài thêm phần mềm).
  - Chạy Cloud / Production: **Neon PostgreSQL** (hoặc PostgreSQL local).

---

## 3. Hướng dẫn cài đặt & khởi chạy nhanh

### Bước 1: Lấy mã nguồn về máy
```powershell
git clone <URL-repository>
cd Student-Internship-Management-System
git checkout feature/backend
```

### Bước 2: Tạo file cấu hình `.env`
Copy file mẫu `.env.example` thành `.env`:

```powershell
Copy-Item .env.example .env
```

Mở file `.env` và chọn **1 trong 2** cách kết nối CSDL:

- **Cách A — Chạy nhanh bằng SQLite local (mặc định, không cần cài DB):**
  ```env
  Database__Provider=Sqlite
  ConnectionStrings__DefaultConnection=Data Source=studentsystem.dev.db
  ```

- **Cách B — Kết nối Neon PostgreSQL (dán thẳng link `postgresql://...` từ Neon Dashboard):**
  ```env
  Database__Provider=Postgres
  ConnectionStrings__DefaultConnection=postgresql://neondb_owner:MAT_KHAU@ep-xxx-pooler.ap-southeast-1.aws.neon.tech/neondb?sslmode=require
  ```
  > **Lưu ý bảo mật:** File `.env` đã được liệt kê trong `.gitignore` nên không bị đẩy lên Git. Không sửa trực tiếp mật khẩu thật vào `.env.example` hay `appsettings.json`.

### Bước 3: Tải gói NuGet & Khởi chạy API
```powershell
dotnet restore
dotnet run --project src/StudentSystem.Api
```

Khi khởi chạy, hệ thống sẽ **tự động tạo đủ 9 bảng** (`Users`, `RefreshTokens`, `InternshipPeriods`, `InternshipOpportunities`, `Applications`, `Placements`, `ProgressEntries`, `Evaluations`, `AuditLogs`) và **tự nạp sẵn dữ liệu demo**.

### Bước 4: Mở Swagger UI & Health Check
- **Swagger UI:** `http://localhost:5033/swagger` (hoặc `https://localhost:7091/swagger`)
- **Health Check:** `http://localhost:5033/health` (trả về `Healthy`)

---

## 4. Hướng dẫn kiểm thử trên Swagger UI theo từng vai trò

Hệ thống nạp sẵn **4 tài khoản demo** (cùng 1 Kỳ thực tập đang `Open` và 2 Vị trí thực tập đang `Published`):

| Vai trò | Email | Mật khẩu | Phạm vi quyền chính |
|---|---|---|---|
| **SystemAdministrator** | `admin@university.edu.vn` | `Admin@123` | Quản lý tài khoản (`/api/v1/users`), khóa/mở khóa (thu hồi token), tra cứu `AuditLogs`. |
| **InternshipCoordinator** | `coordinator@university.edu.vn` | `Coord@123` | Quản lý kỳ & vị trí thực tập, xét duyệt hồ sơ, phân công mentor, phản hồi nhật ký, chấm điểm & chốt kết quả, tra cứu `AuditLogs`. |
| **Student (SV 1)** | `student1@university.edu.vn` | `Student@123` | Xem kỳ/vị trí công bố, tạo nháp/sửa/nộp/rút hồ sơ của mình, xác nhận/từ chối đợt thực tập, ghi nhật ký tiến độ, xem kết quả sau khi `Completed`. |
| **Student (SV 2)** | `student2@university.edu.vn` | `Student@123` | Dùng để kiểm thử kịch bản nhiều sinh viên, tranh chấp chỉ tiêu (`Quota`) và chống IDOR. |

### Các bước đăng nhập và gắn Token trên Swagger:
1. Mở nhóm **`1. Auth`** → chọn `POST /api/v1/auth/login` → nhập email & mật khẩu của vai trò muốn thử → bấm **Execute**.
2. Copy giá trị `accessToken` trong kết quả JSON trả về.
3. Bấm nút **Authorize** (biểu tượng ổ khóa ở góc trên bên phải Swagger) → dán `accessToken` vào ô Value (không cần gõ chữ `Bearer `) → bấm **Authorize**.
4. Gọi các endpoint theo đúng vai trò (mỗi endpoint đều ghi rõ `[Vai trò: ...]` ngay trên tiêu đề Swagger; gọi sai vai trò sẽ trả về `403 Forbidden`).

---

## 5. Danh mục nhóm API (`/api/v1`)

| Nhóm | Base Route | Quyền truy cập |
|---|---|---|
| **Auth** | `/api/v1/auth` | Public (`login`, `refresh`), Authenticated (`logout`) |
| **Users** | `/api/v1/users` | Authenticated (`GET /me`), `SystemAdministrator` (CRUD, khóa/mở khóa) |
| **Internship Periods** | `/api/v1/internship-periods` | Authenticated (`GET`), `InternshipCoordinator` (`Draft → Open → Closed → Archived`, `extend-deadline`) |
| **Opportunities** | `/api/v1/opportunities` | Authenticated (`GET` lọc/phân trang), `InternshipCoordinator` (`Draft → Published ↔ Closed`) |
| **Applications** | `/api/v1/applications` | `Student` (tạo nháp, sửa nháp, nộp, rút, xem của mình), `InternshipCoordinator` (`start-review`, `review` Accept/Reject) |
| **Placements** | `/api/v1/placements` | `Student` (xác nhận `confirm`, từ chối `cancel` khi `PendingConfirmation`), `InternshipCoordinator` (gán mentor, hủy, `start-evaluation`, `complete`) |
| **Progress Entries** | `/api/v1/placements/{placementId}/progress-entries` | `Student` (tạo/sửa khi `InProgress` và chưa có phản hồi), `InternshipCoordinator` (xem, `feedback`) |
| **Evaluations** | `/api/v1/placements/{placementId}/evaluation` | `InternshipCoordinator` (`PUT` khi `AwaitingEvaluation`, server tự tính `TotalScore` & `Outcome`), `Student` (chỉ đọc sau khi `Completed`) |
| **Audit Logs** | `/api/v1/audit-logs` | `SystemAdministrator`, `InternshipCoordinator` (chỉ đọc, lọc & phân trang) |

---

## 6. Chạy bộ kiểm thử tự động (64 Test Cases)

Chạy toàn bộ **40 Domain Unit Tests** và **24 End-to-End API Integration Tests**:

```powershell
dotnet test
```

Hoặc chạy riêng từng tầng:
```powershell
# Chạy Unit Test tầng Domain (4 máy trạng thái, giá trị biên điểm số & chỉ tiêu)
dotnet test tests/StudentSystem.Domain.Tests

# Chạy Integration Test toàn luồng API (HTTP, JWT, phân quyền, IDOR, FakeClock, OpenAPI)
dotnet test tests/StudentSystem.Api.IntegrationTests
```

> Bộ Integration Test tự động dùng SQLite tạm cô lập cho từng test class nên **không ảnh hưởng đến dữ liệu trên Neon PostgreSQL** hay file DB local của bạn.

---

## 7. Tài liệu thiết kế chi tiết

Xem đầy đủ tài liệu phân tích & thiết kế tại thư mục [doc/](doc/README.md):
- [Đặc tả nghiệp vụ & Use Case](doc/01-business-requirements.md)
- [Kiến trúc & Công nghệ](doc/02-technical-design.md)
- [Chiến lược kiểm thử & CI/CD](doc/04-testing-and-delivery.md)
- [Hợp đồng API & DTO](doc/06-api-contract.md)
- [Cấu trúc dự án Clean Architecture](doc/07-project-structure.md)
- [Sơ đồ hệ thống (Use Case, ERD, Sequence, State)](doc/08-system-diagrams.md)
- [Hướng dẫn Deploy Cloud (Neon, Render, Vercel)](doc/09-deployment-and-cloud-guide.md)
