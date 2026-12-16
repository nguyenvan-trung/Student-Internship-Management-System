# Biên bản Kiểm chứng & Bản đồ Đóng góp Thành viên

## 1. Bằng chứng kiểm chứng của sinh viên (Human Verification Record)
| Hạng mục kiểm chứng | Lệnh / Cách kiểm tra | Kết quả xác nhận |
|---|---|---|
| Build Backend 4 tầng (.NET 9) | `dotnet build "Student Internship Management System.sln"` | Thành công (`0 Warning, 0 Error`) |
| Kiểm thử tự động (Domain + API E2E) | `dotnet test "Student Internship Management System.sln"` | **67/67 Passed** (40 Unit + 27 Integration) |
| Build Frontend Web (TypeScript + Vite) | `cd web && npm run build` | Thành công (`0 TS Error`, bundle sạch) |
| CI/CD tự động trên GitHub | Tab Actions (`.github/workflows/backend-ci.yml`) | Build & Test xanh trên `develop` / `main` |
| Neon PostgreSQL + EF Migrations | Chạy `MigrateAsync()` & kiểm tra Neon Console | Đủ 13 bảng + `__EFMigrationsHistory` + FKs + Check Constraints |
| Deploy Backend Online (Render) | `GET https://student-internship-api-lnxw.onrender.com/health` & `/swagger` | `Healthy`, 50 API endpoint paths |
| Deploy Frontend Online (Vercel) | Mở link Vercel ở chế độ **Máy chủ thật** | Đăng nhập, báo cáo, XML/XSD, điểm danh & báo cáo cuối kỳ hoạt động đúng |
| Kiểm chứng XML / XSD | Tải `samples/xml/valid-placement.xml` (201) & 2 file `invalid-*.xml` (400) | Chặn XML sai trước khi ghi DB, không lưu dở dang |

## 2. Bản đồ đóng góp thành viên (Contribution Map — Nhóm SSI-04)

> *Ghi chú: Các thành viên rà soát và điền tỷ lệ % xác nhận cuối cùng trước khi nộp báo cáo.*

| Thành viên | Vai trò chính | Phạm vi phụ trách | Tỷ lệ đóng góp | Xác nhận |
|---|---|---|---|---|
| **Nguyễn Văn Trung** | Backend, XML/XSD, Reports API, Tests & Deploy | Clean Architecture 4 tầng, 50 REST API endpoints, JWT & phân quyền 5 vai trò, XML/XSD, Dashboard Aggregation API, 67 Automated Tests, CI/CD, Deploy Render/Vercel/Neon | `...%` | `[ ]` |
| **Tùng** | Cơ sở dữ liệu & Ràng buộc | Thiết kế ERD PostgreSQL, Foreign Keys, Check Constraints, Concurrency Token, EF Core Migrations, kiểm tra sức chứa doanh nghiệp & truy vấn báo cáo | `...%` | `[ ]` |
| **Phong** | Frontend Web / Desktop / Mobile | Giao diện Web React/Vite (theme đen trắng), màn hình luồng nghiệp vụ, bộ lọc & biểu đồ Dashboard, tích hợp XML, Điểm danh, Báo cáo cuối kỳ & kiểm thử UX | `...%` | `[ ]` |

## 3. Bài học rút ra (Reflection)
- AI tăng tốc rất tốt ở khâu sinh boilerplate Clean Architecture, DTO, test cases và UI components, nhưng **bắt buộc phải có kiểm chứng thực tế** trên môi trường thật (Neon, Render, Vercel) và test tích hợp để phát hiện các lỗi tinh vi như `neon_auth` schema, Unicode `LOWER()` trên SQLite, hay vòng đời `IOptions` của JWT.
- Chuẩn hóa hợp đồng API qua OpenAPI/Swagger và XSD giúp tách biệt rõ trách nhiệm giữa Backend, Database và Frontend.
