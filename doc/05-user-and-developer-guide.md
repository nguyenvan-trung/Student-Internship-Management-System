# Hướng dẫn người dùng và phát triển

**Lưu ý:** Hướng dẫn này là khung cho mục tiêu đã đề xuất. Hiện API/client còn ở trạng thái mẫu; các bước tính năng chưa thể dùng cho người dùng cuối cho đến khi được triển khai.

## 1. Đối với người dùng cuối

### Sinh viên

1. Đăng nhập bằng tài khoản được cấp.
2. Kiểm tra thông tin cá nhân và kỳ thực tập đang mở.
3. Tìm vị trí thực tập, đọc điều kiện và hạn nộp.
4. Chuẩn bị thông tin/tài liệu theo yêu cầu, lưu nháp và rà soát.
5. Nộp hồ sơ; lưu ý trạng thái và thông báo xác nhận.
6. Theo dõi phản hồi; nếu được nhận, xác nhận (hoặc từ chối) đợt thực tập ở trạng thái chờ xác nhận, sau đó cập nhật nhật ký tiến độ định kỳ trong suốt đợt thực tập.
7. Xem phiếu đánh giá cuối kỳ và kết quả sau khi cán bộ điều phối chốt hoàn tất.

### Cán bộ điều phối

1. Tạo kỳ (`Draft`), kiểm tra mốc thời gian/giới hạn hồ sơ và mở kỳ (`Open`).
2. Tạo và công bố vị trí thực tập (`Published`); kiểm tra chỉ tiêu và nội dung hiển thị.
3. Xem hồ sơ, chuyển đang xét, ghi lý do khi từ chối hoặc chấp nhận để khởi tạo đợt thực tập.
4. Phân công người hướng dẫn cho đợt thực tập, theo dõi và phản hồi nhật ký tiến độ.
5. Chuyển đợt thực tập sang chờ đánh giá (`AwaitingEvaluation`), nhập/thu nhận phiếu đánh giá, xác nhận chốt hoàn tất kết quả (`Completed`) và đóng/lưu trữ kỳ khi kết thúc.

Các bước trên chỉ áp dụng sau khi chức năng tương ứng được xây dựng và cấp quyền.

## 2. Đối với lập trình viên Backend (ASP.NET Core)

### Điều kiện

- **.NET 10 SDK** (hoặc .NET 9 SDK đối với bản mẫu ban đầu) và IDE (Visual Studio 2022/2026, Rider hoặc VS Code).
- **PostgreSQL:** chạy bằng Docker local hoặc dùng trực tiếp **Neon PostgreSQL (branch `dev`)** miễn phí theo hướng dẫn tại [09-deployment-and-cloud-guide.md](09-deployment-and-cloud-guide.md).
- Công cụ EF Core CLI: `dotnet tool install --global dotnet-ef`.
- Git để quản lý mã nguồn.

### Chạy Backend API ở local

1. **Cấu hình secrets cục bộ (không commit vào git):**
   ```powershell
   dotnet user-secrets init --project src/StudentSystem.Api
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<Npgsql-Connection-String>" --project src/StudentSystem.Api
   dotnet user-secrets set "Jwt:SecretKey" "<chuoi-bi-mat-toi-thieu-32-ky-tu>" --project src/StudentSystem.Api
   ```
2. **Chạy Migration và khởi chạy API:**
   ```powershell
   dotnet ef database update --project src/StudentSystem.Infrastructure --startup-project src/StudentSystem.Api
   dotnet run --project src/StudentSystem.Api
   ```
3. **Kiểm tra API:**
   - Health check: `GET /health`
   - Tài liệu OpenAPI / Swagger UI: `/swagger` (hoặc `/scalar/v1`) để test toàn bộ luồng nghiệp vụ và bàn giao cho đội Frontend.
4. **Chạy toàn bộ bộ kiểm thử:**
   ```powershell
   dotnet test
   ```

*(Lưu ý hiện trạng repo ban đầu: file `Student Internship Management System.sln` và project `StudentSystem.api` hiện là bản template khởi đầu trước khi tách 4 tầng `src/StudentSystem.*`.)*

### Quy ước đóng góp đề xuất

- Mỗi thay đổi chức năng cập nhật yêu cầu/endpoint/màn hình và test liên quan.
- Không commit dữ liệu sinh viên, credential, token hoặc file cấu hình chứa secrets.
- Dùng migration có thể review khi đổi schema; không sửa database production thủ công mà không có kế hoạch.
- Pull request mô tả mục tiêu, cách kiểm tra, ảnh màn hình khi đổi UI và rủi ro dữ liệu nếu có.
- Khi sửa luồng hồ sơ, cập nhật sơ đồ trạng thái và các test chuyển trạng thái.

## 3. Xử lý lỗi thường gặp

- **API không khởi động:** xem target SDK, output build và cổng đang được `launchSettings.json` sử dụng.
- **Client không gọi được API:** kiểm tra API đang chạy, base URL, HTTPS certificate, mạng và phiên đăng nhập. CORS không áp dụng cho WPF native client.
- **OpenAPI không xuất hiện:** cấu hình hiện tại chỉ map OpenAPI trong môi trường Development.
- **Không có dữ liệu:** hiện chưa có database/seed nghiệp vụ được mô tả; WeatherForecast mẫu không đại diện cho dữ liệu thực tập.

## 4. Cập nhật hướng dẫn

Khi hoàn tất đăng nhập, database, endpoint, workflow hoặc deploy, thay phần đề xuất bằng lệnh/cấu hình đã được xác minh. Ghi phiên bản .NET, URL môi trường, dữ liệu demo và quy trình reset dữ liệu. Không ghi mật khẩu thật vào tài liệu.
