# InternHub — Ứng dụng React Native (Expo)

Giao diện di động cho **Student Internship Management System**, gọi trực tiếp REST API `/api/v1` của backend ASP.NET Core trong repo này.

## Chạy thử nhanh

```bash
cd mobile
npm install
npx expo start          # quét QR bằng Expo Go, hoặc nhấn a (Android) / i (iOS) / w (Web)
```

Mặc định app chạy **Chế độ Demo**: một backend giả lập trong bộ nhớ (`src/api/mock.ts`) mô phỏng đúng route, phân quyền và state machine của server (giới hạn hồ sơ, hạn nộp, chỉ tiêu, tự rút hồ sơ khác khi xác nhận, công thức điểm 0.3/0.5/0.2…). Không cần .NET hay PostgreSQL. Dữ liệu đặt lại khi mở lại app.

Tài khoản demo (giống seed của backend):

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Sinh viên | student1@university.edu.vn | Student@123 |
| Cán bộ điều phối | coordinator@university.edu.vn | Coord@123 |
| Quản trị | admin@university.edu.vn | Admin@123 |

## Kết nối backend thật

1. Chạy API: `dotnet run --project src/StudentSystem.Api` (mặc định `http://localhost:5033`).
2. Ở màn đăng nhập chọn **Máy chủ thật** và nhập địa chỉ API:
   - Android emulator: `http://10.0.2.2:5033`
   - iOS simulator / web: `http://localhost:5033`
   - Điện thoại thật: `http://<IP-LAN-máy-chạy-API>:5033`
3. Bản web cần thêm `http://localhost:8081` vào `Cors:AllowedOrigins` của backend. App native không bị CORS.

Access token được lưu bằng `expo-secure-store`; khi nhận `401` app tự gọi `/auth/refresh` (rotation) rồi thử lại.

## Cấu trúc

```
src/
  app/                 # Expo Router — mỗi file là một màn hình
    login.tsx          # đăng nhập, chọn Demo / Máy chủ thật, đăng nhập nhanh theo vai trò
    (tabs)/            # tab bar nổi theo vai trò: home, explore, applications, placements, users, profile
    opportunity/[id]   # chi tiết vị trí (hero parallax)
    apply/[id]         # viết thư giới thiệu → lưu nháp → nộp (2 bước)
    application/[id]   # timeline hồ sơ, rút / xét / duyệt / từ chối
    placement/[id]     # vòng đời đợt thực tập, nhật ký tiến độ + biểu đồ giờ, phản hồi, phiếu đánh giá
    evaluate/[id]      # chấm điểm bằng slider, tổng điểm & Đạt/Không đạt tính trực tiếp
    periods.tsx        # quản lý kỳ: tạo/sửa/mở/gia hạn/đóng/lưu trữ
    audit.tsx          # nhật ký hệ thống
  api/                 # types (khớp ApiContracts.cs), client (JWT + refresh), endpoints, mock
  components/          # Aurora, Glass, GradientButton, Field, Sheet, Toast/Confirm/Confetti, TabBar…
  theme/               # màu, gradient, nhãn trạng thái tiếng Việt + icon
```

## Kiểm tra

```bash
npx tsc --noEmit
npx expo-doctor
```
