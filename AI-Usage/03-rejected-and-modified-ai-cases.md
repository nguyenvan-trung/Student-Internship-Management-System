# Các tình huống chỉnh sửa hoặc từ chối gợi ý của AI (Mục III — Yêu cầu tối thiểu 3 tình huống)

## Tình huống 1 — Từ chối phương án deploy Backend ASP.NET Core lên Vercel (`Rejected` · Nguyễn Văn Trung)
- **Bối cảnh:** Khi chuẩn bị deploy, ban đầu nhóm thử đưa toàn bộ repository (gồm Backend C# .NET 9) lên Vercel.
- **Vấn đề / Rủi ro:** Vercel không hỗ trợ runtime .NET/C# hoặc container Docker; cố gắng cấu hình build command trên Vercel sẽ thất bại.
- **Quyết định của sinh viên:** **Từ chối** triển khai Backend trên Vercel; tách kiến trúc 2 tầng đúng chuẩn: **Backend ASP.NET Core (.NET 9 Docker)** chạy trên **Render.com**, **Database** trên **Neon PostgreSQL**, và chỉ deploy thư mục `web/` (Vite/React) lên **Vercel** rồi nối qua `VITE_API_BASE_URL` + `Cors__AllowedOrigins__0`.
- **Kết quả kiểm chứng:** Cả 2 tầng đều chạy ổn định với chi phí `$0/tháng`, Web Vercel gọi API thật trên Render thành công (commits `454edbb`, `00ff664`).

## Tình huống 2 — Từ chối theme cam-neon ban đầu & sửa lỗi đè chữ `Ctrl+K` trên giao diện (`Rejected & Modified` · Phong)
- **Bối cảnh:** Trong quá trình hoàn thiện giao diện Desktop WPF (`InternHub.Desktop`) và Web (`web/`), phiên bản style ban đầu áp dụng bảng màu trắng + cam nhạt kết hợp hiệu ứng phát sáng neon (`fef4da1`), đồng thời ô tìm kiếm gặp lỗi chữ placeholder đè lên nhãn phím tắt `Ctrl+K`.
- **Vấn đề phát hiện khi kiểm thử trực quan:** Hiệu ứng neon làm giao diện nghiệp vụ hành chính bị rối mắt, giảm độ tương phản chữ và thiếu đồng bộ giữa ứng dụng Desktop với Web; lỗi đè chữ trên ô tìm kiếm gây xấu UX.
- **Quyết định của sinh viên:** **Từ chối** phong cách cam-neon; sửa dứt điểm lỗi chồng chữ placeholder/phím tắt `Ctrl+K` (`7abcbd3`), sau đó chuyển đồng bộ cả Desktop WPF (`b6754f1`) và Web (`3d77be9`, PR #8) sang **theme Đen – Trắng tối giản** có độ tương phản cao.
- **Kết quả kiểm chứng:** Giao diện Web và Desktop đồng nhất, rõ ràng, dễ đọc trên cả màn hình thường và khi trình chiếu demo.

## Tình huống 3 — Bổ sung `xmin` Concurrency Token cho bảng `Applications` ở tầng PostgreSQL (`Modified` · Tùng)
- **Bối cảnh:** Phiên bản schema PostgreSQL khởi tạo (`45dc617`) đã có đủ khóa ngoại và Check Constraints nhưng chưa có cơ chế khóa lạc quan (optimistic concurrency) trên bảng `Applications`.
- **Vấn đề / Rủi ro:** Khi 2 tác nhân (ví dụ Admin/Cán bộ hướng dẫn và Sinh viên rút đơn) cùng cập nhật một hồ sơ đăng ký thực tập tại cùng thời điểm, dữ liệu có thể bị ghi đè im lặng (lost update).
- **Quyết định của sinh viên:** Bổ sung `xmin` concurrency token của PostgreSQL cho bảng `Applications` (`3bc9310`), sau đó tiếp tục tích hợp vào tầng Domain/EF Core dùng chung (`941205e`).
- **Kết quả kiểm chứng:** Migration PostgreSQL cấu hình đúng concurrency token và được review/merge sạch qua PR #1 (`77b2575`).

## Tình huống 4 — Sửa cách khởi tạo bảng trên Neon PostgreSQL vì `EnsureCreatedAsync()` bị `neon_auth` đánh lừa (`Modified` · Nguyễn Văn Trung)
- **Bối cảnh:** Ban đầu AI sinh đoạn khởi tạo DB dùng `await db.Database.EnsureCreatedAsync()`.
- **Vấn đề phát hiện khi chạy thật trên Neon:** Neon PostgreSQL có sẵn schema `neon_auth` chứa các bảng hệ thống; Npgsql `EnsureCreatedAsync()` đếm tổng bảng toàn DB thấy `> 0` nên bỏ qua bước tạo bảng trong `public`, gây crash `42P01: relation "Users" does not exist`.
- **Chỉnh sửa thực hiện:** Sinh bộ **EF Core Migrations (`InitialSsi04Schema`)** chuẩn và đổi sang `await db.Database.MigrateAsync()` trên PostgreSQL (dùng bảng `__EFMigrationsHistory` riêng trong `public`).
- **Kết quả kiểm chứng:** Tạo thành công 13 bảng + Foreign Keys + Check Constraints trên Neon, không xung đột `neon_auth` (commit `0aa7ef3`).

## Tình huống 5 — Sửa lỗi tìm kiếm tiếng Việt có dấu (`Đ`/`đ`) và lệch cấu hình JWT khi chạy Integration Test (`Modified` · Nguyễn Văn Trung)
- **Bối cảnh:** Khi viết bộ kiểm thử tích hợp toàn luồng (`WebApplicationFactory<Program>`):
  1. AI cấu hình `JwtBearer` đọc `builder.Configuration` đồng bộ trong `Program.cs`, khiến override `Jwt:SecretKey` của test không có hiệu lực → 8/8 test trả `401 Unauthorized`.
  2. AI viết truy vấn tìm kiếm `x.Location.ToLower().Contains(loc)` nhưng hàm `LOWER()` của SQLite không chuyển chữ Unicode `Đ` → `đ`, làm test tìm `"Đà Nẵng"` bị rỗng.
- **Chỉnh sửa thực hiện:**
  1. Đổi sang `AddOptions<JwtBearerOptions>(...).Configure<IOptions<JwtOptions>>(...)` để JWT issuer và validator luôn dùng cùng 1 cấu hình.
  2. Cập nhật `OpportunityRepository.SearchAsync` kiểm tra cả chuỗi gốc lẫn chữ thường (`Contains(raw) || ToLower().Contains(lower)`).
- **Kết quả kiểm chứng:** Toàn bộ **67/67 test cases** (40 Domain Unit + 27 API Integration) đều xanh (commits `eb6056e`, `f10ea23`).

## Tình huống 6 — Điều chỉnh lưu báo cáo cuối kỳ sang Link Google Drive có validate & tách dữ liệu Seed (`Modified` · Nguyễn Văn Trung)
- **Bối cảnh:**
  1. Thay vì lưu tệp PDF/Word lên ổ đĩa cục bộ của Render Free (sẽ bị xóa sạch mỗi lần container ngủ/redeploy), nhóm quyết định dùng **link chia sẻ Google Drive / OneDrive** nhưng phải kiểm tra chặt để chống nhập bừa.
  2. Khi bổ sung seed dữ liệu báo cáo (Placement + Evaluation + Late Log), nếu gắn vào `student1`/`student2` sẽ kích hoạt luật chống trùng lịch liên kỳ (`S23`) làm hỏng các kịch bản test tích hợp.
- **Chỉnh sửa thực hiện:**
  1. Thêm kiểm tra domain nghiêm ngặt trong `FinalReport.cs` (chỉ nhận `https://` thuộc `drive.google.com`, `docs.google.com`, `onedrive.live.com`, `1drv.ms`, `*.sharepoint.com`, trả lỗi `400` tiếng Việt rõ ràng nếu sai).
  2. Tạo riêng 2 tài khoản seed `student3` & `student4` cho dữ liệu báo cáo mẫu, giữ sạch `student1` & `student2` cho kiểm thử.
- **Kết quả kiểm chứng:** Trang `/reports` có ngay số liệu KPI, 2 biểu đồ và nhật ký muộn khi mở lần đầu, đồng thời 67/67 test vẫn pass 100% (commits `f10ea23`, `0aa7ef3`).

## Tình huống 7 — Thu gọn bảng phân công theo yêu cầu của Phương · AI-017

- **Đầu ra ban đầu:** Codex với GPT-6 đưa 34 mục vào cùng một bảng, gồm chức năng, kiểm thử, tài liệu và các minh chứng cần xác nhận.
- **Đánh giá của Phương:** Nhóm cần danh sách để giao phần phát triển cho Trung, Tùng và Phong. Phương chủ động để việc kiểm thử sang bước sau.
- **Quyết định:** **Modified**. Lọc còn 20 hạng mục chức năng, giữ mã ban đầu, người phụ trách chính, người phối hợp và tiêu chí hoàn thành.
- **Kiểm tra tại thời điểm lập bảng:** 13 mục thiếu và 7 mục hoàn thành một phần. Các số liệu này thuộc bản `00ff664`. Xem [yêu cầu gốc của Phương](05-phuong-prompt-log.md).
