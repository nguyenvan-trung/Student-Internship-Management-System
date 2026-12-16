# Các tình huống chỉnh sửa hoặc từ chối gợi ý của AI (Mục III — Yêu cầu tối thiểu 3 tình huống)

## Tình huống 1 — Từ chối phương án deploy Backend ASP.NET Core lên Vercel (`Rejected`)
- **Bối cảnh:** Khi chuẩn bị deploy, ban đầu nhóm thử đưa toàn bộ repository (gồm Backend C# .NET 9) lên Vercel.
- **Vấn đề / Rủi ro:** Vercel không hỗ trợ runtime .NET/C# hoặc container Docker; cố gắng cấu hình build command trên Vercel sẽ thất bại.
- **Quyết định của sinh viên:** **Từ chối** triển khai Backend trên Vercel; tách kiến trúc 2 tầng đúng chuẩn: **Backend ASP.NET Core (.NET 9 Docker)** chạy trên **Render.com**, **Database** trên **Neon PostgreSQL**, và chỉ deploy thư mục `web/` (Vite/React) lên **Vercel** rồi nối qua `VITE_API_BASE_URL` + `Cors__AllowedOrigins__0`.
- **Kết quả kiểm chứng:** Cả 2 tầng đều chạy ổn định với chi phí `$0/tháng`, Web Vercel gọi API thật trên Render thành công.

## Tình huống 2 — Sửa cách khởi tạo bảng trên Neon PostgreSQL vì `EnsureCreatedAsync()` bị `neon_auth` đánh lừa (`Modified`)
- **Bối cảnh:** Ban đầu AI sinh đoạn khởi tạo DB dùng `await db.Database.EnsureCreatedAsync()`.
- **Vấn đề phát hiện khi chạy thật trên Neon:** Neon PostgreSQL có sẵn schema `neon_auth` chứa các bảng hệ thống; Npgsql `EnsureCreatedAsync()` đếm tổng bảng toàn DB thấy `> 0` nên bỏ qua bước tạo bảng trong `public`, gây crash `42P01: relation "Users" does not exist`.
- **Chỉnh sửa thực hiện:** Sinh bộ **EF Core Migrations (`InitialSsi04Schema`)** chuẩn và đổi sang `await db.Database.MigrateAsync()` trên PostgreSQL (dùng bảng `__EFMigrationsHistory` riêng trong `public`).
- **Kết quả kiểm chứng:** Tạo thành công 13 bảng + Foreign Keys + Check Constraints trên Neon, không xung đột `neon_auth`.

## Tình huống 3 — Sửa lỗi tìm kiếm tiếng Việt có dấu (`Đ`/`đ`) và lỗi lệch cấu hình JWT khi chạy Integration Test (`Modified`)
- **Bối cảnh:** Khi viết bộ kiểm thử tích hợp toàn luồng (`WebApplicationFactory<Program>`):
  1. AI cấu hình `JwtBearer` đọc `builder.Configuration` đồng bộ trong `Program.cs`, khiến override `Jwt:SecretKey` của test không có hiệu lực → 8/8 test trả `401 Unauthorized`.
  2. AI viết truy vấn tìm kiếm `x.Location.ToLower().Contains(loc)` nhưng hàm `LOWER()` của SQLite không chuyển chữ Unicode `Đ` → `đ`, làm test tìm `"Đà Nẵng"` bị rỗng.
- **Chỉnh sửa thực hiện:**
  1. Đổi sang `AddOptions<JwtBearerOptions>(...).Configure<IOptions<JwtOptions>>(...)` để JWT issuer và validator luôn dùng cùng 1 cấu hình.
  2. Cập nhật `OpportunityRepository.SearchAsync` kiểm tra cả chuỗi gốc lẫn chữ thường (`Contains(raw) || ToLower().Contains(lower)`).
- **Kết quả kiểm chứng:** Toàn bộ **67/67 test cases** (40 Domain Unit + 27 API Integration) đều xanh.

## Tình huống 4 — Điều chỉnh chiến lược lưu tệp báo cáo cuối kỳ (từ Upload ổ đĩa sang Link Google Drive có validate) & tách dữ liệu Seed (`Modified`)
- **Bối cảnh:**
  1. Thay vì lưu tệp PDF/Word lên ổ đĩa cục bộ của Render Free (sẽ bị xóa sạch mỗi lần container ngủ/redeploy), nhóm quyết định dùng **link chia sẻ Google Drive / OneDrive** nhưng phải kiểm tra chặt để chống nhập bừa.
  2. Khi bổ sung seed dữ liệu báo cáo (Placement + Evaluation + Late Log), nếu gắn vào `student1`/`student2` sẽ kích hoạt luật chống trùng lịch liên kỳ (`S23`) làm hỏng các kịch bản test tích hợp.
- **Chỉnh sửa thực hiện:**
  1. Thêm kiểm tra domain nghiêm ngặt trong `FinalReport.cs` (chỉ nhận `https://` thuộc `drive.google.com`, `docs.google.com`, `onedrive.live.com`, `1drv.ms`, `*.sharepoint.com`, trả lỗi `400` tiếng Việt rõ ràng nếu sai).
  2. Tạo riêng 2 tài khoản seed `student3` & `student4` cho dữ liệu báo cáo mẫu, giữ sạch `student1` & `student2` cho kiểm thử.
- **Kết quả kiểm chứng:** Trang `/reports` có ngay số liệu KPI, 2 biểu đồ và nhật ký muộn khi mở lần đầu, đồng thời 67/67 test vẫn pass 100%.
