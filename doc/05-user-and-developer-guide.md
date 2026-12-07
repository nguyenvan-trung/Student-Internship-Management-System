# Hướng dẫn người dùng và phát triển

**Lưu ý:** Hướng dẫn này là khung cho mục tiêu đã đề xuất. Hiện API/client còn ở trạng thái mẫu; các bước tính năng chưa thể dùng cho người dùng cuối cho đến khi được triển khai.

## 1. Đối với người dùng cuối

### Sinh viên

1. Đăng nhập bằng tài khoản được cấp.
2. Kiểm tra thông tin cá nhân và kỳ thực tập đang mở.
3. Tìm vị trí thực tập, đọc điều kiện và hạn nộp.
4. Chuẩn bị thông tin/tài liệu theo yêu cầu, lưu nháp và rà soát.
5. Nộp hồ sơ; lưu ý trạng thái và thông báo xác nhận.
6. Theo dõi phản hồi; nếu được nhận, xác nhận đợt thực tập, cập nhật nhật ký tiến độ và minh chứng theo hướng dẫn.
7. Hoàn thành biểu mẫu phiếu đánh giá cuối kỳ và xem kết quả.

### Cán bộ điều phối

1. Tạo kỳ và kiểm tra mốc thời gian/điều kiện.
2. Công bố vị trí thực tập; kiểm tra quyền và nội dung hiển thị.
3. Xem hồ sơ, ghi lý do và cập nhật quyết định.
4. Phân công người hướng dẫn cho đợt thực tập, theo dõi nhật ký tiến độ và nhắc các trường hợp còn thiếu.
5. Thu nhận phiếu đánh giá, xác nhận kết quả và xuất báo cáo được phép.

Các bước trên chỉ áp dụng sau khi chức năng tương ứng được xây dựng và cấp quyền.

## 2. Đối với lập trình viên

### Điều kiện

- Visual Studio hoặc .NET SDK tương thích với project. Repo hiện target .NET 9; kiểm tra sẵn sàng .NET 10 SDK trên máy dev/CI trước khi nâng lên .NET 10 LTS.
- Windows để chạy client WPF.
- PostgreSQL cục bộ (hoặc môi trường cơ sở dữ liệu kiểm thử tách biệt) cho phát triển và kiểm thử tích hợp.
- Git để lấy mã nguồn.

### Chạy API ở local

> **Lưu ý hiện trạng:** File `Student Internship Management System.sln` hiện đang trống (chưa đăng ký các `.csproj`). Vì vậy cần chạy trực tiếp theo từng file `.csproj`, hoặc thêm project vào solution trước (`dotnet sln "Student Internship Management System.sln" add .\StudentSystem.api\StudentSystem.api.csproj .\Web\Web.csproj`).

Từ thư mục gốc:

```powershell
dotnet restore .\StudentSystem.api\StudentSystem.api.csproj
dotnet run --project .\StudentSystem.api\StudentSystem.api.csproj
```

Địa chỉ và profile chạy phụ thuộc `StudentSystem.api/Properties/launchSettings.json`. Trong Development, OpenAPI được ánh xạ theo cấu hình hiện tại. Không đưa cấu hình có secrets vào git.

### Chạy ứng dụng WPF

```powershell
dotnet restore .\Web\Web.csproj
dotnet run --project .\Web\Web.csproj
```

Client giao diện chính là WPF cho Windows. Cấu hình base URL API theo môi trường local/staging/production; WPF không chứa connection string database hay secrets server. Khi phát hành, build/publish artifact Windows và cung cấp cách cài đặt/cập nhật phù hợp.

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
