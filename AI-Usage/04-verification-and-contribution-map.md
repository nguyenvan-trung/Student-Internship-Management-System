# Biên bản Kiểm chứng & Bản đồ Đóng góp Thành viên

## 1. Bằng chứng kiểm chứng của sinh viên (Human Verification Record)
| Hạng mục kiểm chứng | Người thực hiện | Lệnh / Cách kiểm tra | Kết quả xác nhận |
|---|---|---|---|
| Tài liệu nghiệp vụ & Backlog (`S01–S27`) | Đỗ Triệu Đức Phương | Rà soát chéo `doc/` với bảng yêu cầu SSI-04 | Backlog và quy tắc ban đầu tại `06855e1`, `7e27814`. Bảng rà soát bổ sung tại AI-017. |
| Schema PostgreSQL & Concurrency (`xmin`) | Tùng & Phương | Tạo migration PostgreSQL & review PR #1 (`feature/initial-postgresql-schema`) | Đủ FK `Restrict`, Check Constraints & `xmin` (`45dc617`, `3bc9310`, `77b2575`) |
| Build Backend 4 tầng (.NET 9) | Nguyễn Văn Trung | `dotnet build "Student Internship Management System.sln"` | Thành công (`0 Warning, 0 Error`) |
| Kiểm thử tự động (Domain + API E2E) | Nguyễn Văn Trung | `dotnet test "Student Internship Management System.sln"` | **67/67 Passed** (40 Unit + 27 Integration) |
| Giao diện Mobile, Web & WPF Desktop | Phong & Phương | Kiểm thử trực quan UI, sửa đè chữ `Ctrl+K`, đồng bộ theme Đen–Trắng, review PR #5, #6, #7, #8 | Giao diện nhất quán, merge sạch vào `develop` (`0465ca0`, `3101bdc`, `6125404`, `7abcbd3`, `b6754f1`, `3d77be9`) |
| Build Frontend Web (TypeScript + Vite) | Nguyễn Văn Trung & Phong | `cd web && npm run build` | Thành công (`0 TS Error`, bundle sạch) |
| CI/CD tự động trên GitHub | Nguyễn Văn Trung | Tab Actions (`.github/workflows/backend-ci.yml`) | Build & Test xanh trên `develop` / `main` |
| Neon PostgreSQL + EF Migrations | Nguyễn Văn Trung & Tùng | Chạy `MigrateAsync()` & kiểm tra Neon Console | Đủ 13 bảng + `__EFMigrationsHistory` + FKs + Check Constraints |
| Deploy Backend Online (Render) | Nguyễn Văn Trung | `GET https://student-internship-api-lnxw.onrender.com/health` & `/swagger` | `Healthy`, 50 API endpoint paths |
| Deploy Frontend Online (Vercel) | Nguyễn Văn Trung | Mở link Vercel ở chế độ **Máy chủ thật** | Đăng nhập, báo cáo, XML/XSD, điểm danh & báo cáo cuối kỳ hoạt động đúng |
| Kiểm chứng XML / XSD | Nguyễn Văn Trung | Tải `samples/xml/valid-placement.xml` (201) & 2 file `invalid-*.xml` (400) | Chặn XML sai trước khi ghi DB, không lưu dở dang |

### Đối chiếu riêng của Đỗ Triệu Đức Phương

| Mục | Kết quả kiểm tra bằng Codex · GPT-6 | Quyết định của Phương hoặc việc cần xác nhận |
|---|---|---|
| AI-012 | Đọc CI và mã PR #5, chạy TypeScript và giao diện mẫu. | Phương cung cấp ảnh desktop để xác định đúng phiên bản giao diện. |
| AI-017 | Bảng chức năng có 20 dòng, gồm 9 việc chính của Trung, 7 của Tùng và 4 của Phong. | Phương yêu cầu tách phần test khỏi bảng giao việc phát triển. |
| AI-018 | Word phân trang 48 trang, 14 ảnh web và 5 sơ đồ. Đối chiếu 34,5 giờ và điểm 8,90 ở hai đợt khác nhau. | Cần rà soát lại nội dung sau các thay đổi của Trung. |
| AI-019 | Kiểm tra tác giả và phiên bản theo Git. | Phương xác định phần migration, XML mẫu, biểu đồ và bộ hồ sơ ban đầu do Trung thực hiện. |

## 2. Bản đồ đóng góp thành viên (Contribution Map — Nhóm SSI-04 gồm 4 thành viên)

> *Ghi chú: Các thành viên rà soát lại phần công cụ AI đã dùng trong `01-ai-tool-register.md`, điền tỷ lệ `%` đóng góp thống nhất (tổng = 100%) và đánh dấu `[x]` xác nhận trước khi nộp báo cáo.*

| Thành viên (GitHub) | Vai trò chính | Phạm vi phụ trách & Bằng chứng Commit/PR | Tỷ lệ đóng góp | Xác nhận |
|---|---|---|---|---|
| **Nguyễn Văn Trung**<br>(`nguyenvan-trung`) | Backend, XML/XSD, Reports API, Tests, CI/CD & Deploy | Kiến trúc 4 tầng Clean Architecture + DDD, 50 REST API endpoints, JWT & phân quyền 5 vai trò, XML/XSD, Dashboard Aggregation & Export API, hoàn thiện Web SSI-04, 67 Automated Tests, GitHub Actions CI, Deploy Render/Vercel/Neon, EF Core Migration `InitialSsi04Schema` (`eb6056e`, `e078b40`, `941205e`, `454edbb`, `f10ea23`, `741e482`, `0aa7ef3`) | `...%` | `[ ]` |
| **Phong**<br>(`Phongcntt` / `Phongcnttta01`) | Frontend Web, Desktop WPF & Mobile Expo | Xây dựng ứng dụng Web React/Vite (`web/`), ứng dụng Desktop WPF (`InternHub.Desktop`) và ứng dụng Mobile React Native Expo (`mobile/`); xử lý lỗi UI `Ctrl+K` và chuẩn hóa đồng bộ theme Đen – Trắng (PR #5, #6, #7, #8 · `0465ca0`, `3101bdc`, `6125404`, `3032a21`, `7abcbd3`, `b6754f1`, `3d77be9`) | `...%` | `[ ]` |
| **Tùng**<br>(`tung51652-alt`) | Cơ sở dữ liệu PostgreSQL & Ràng buộc toàn vẹn | Thiết kế schema PostgreSQL khởi tạo, Foreign Keys `Restrict`, Check Constraints, `StudentSystemDbContextFactory`, EF tooling và bổ sung `xmin` Concurrency Token cho bảng `Applications` (PR #1 · `45dc617`, `3bc9310`) | `...%` | `[ ]` |
| **Đỗ Triệu Đức Phương**<br>(`ducphuong2005`) | Phân tích nghiệp vụ, Tài liệu & Kiểm duyệt tích hợp (PR Review) | Lập Team Backlog, cập nhật `doc/README.md`, đặc tả Business Rules (`06855e1`, `7e27814`); review và kiểm soát tích hợp merge 4 PR lớn (#1 DB, #5 Mobile, #6 Web, #7 WPF) vào `develop` (`77b2575`, `7db8bfb`, `96f828c`, `c3156a7`). Đối chiếu SSI-04, lập bảng chức năng, chuẩn bị báo cáo và [nhật ký AI](05-phuong-prompt-log.md). | `...%` | `[ ]` |

## 3. Bài học rút ra (Reflection)

**Phần của Phương.** Khi rà soát một tính năng, cần ghi rõ ai được thao tác, nguồn dữ liệu và phiên bản đã xem. Ví dụ, số giờ trên màn hình Demo có thể đối chiếu với nhật ký trong trình duyệt. Muốn chứng minh tích hợp, cần theo dõi thêm yêu cầu gửi tới API thật và kết quả đọc lại từ cơ sở dữ liệu.


- AI tăng tốc rất tốt ở khâu sinh boilerplate Clean Architecture, schema EF Core, test cases và UI components đa nền tảng, nhưng **bắt buộc phải có kiểm chứng thực tế của từng thành viên** trên môi trường thật (Neon, Render, Vercel, WPF/Web) để phát hiện các lỗi tinh vi như `neon_auth` schema, Unicode `LOWER()` trên SQLite, lỗi đè chữ `Ctrl+K`, hay nhu cầu khóa đồng thời `xmin`.
- Phân tách rõ trách nhiệm theo nhánh Git (`feature/initial-postgresql-schema`, `feature/backend`, `feature/web-app`, `feature/wpf-app`, `feature/mobile-app`, `feature/web-bw`) kết hợp PR review và chuẩn hóa hợp đồng OpenAPI/Swagger + XSD giúp 4 thành viên phối hợp mượt mà và truy vết đóng góp minh bạch.
