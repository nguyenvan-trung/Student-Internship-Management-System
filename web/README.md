# InternHub Web

Giao diện **web responsive** cho Hệ thống quản lý thực tập sinh viên, làm theo
`doc/03-ui-ux-design.md` và gọi API `/api/v1` của backend ASP.NET Core.

React 19 · Vite · TypeScript · React Router 7 · Motion · Lucide.

## Chạy thử

```bash
cd web
npm install
npm run dev        # http://localhost:5173
```

Mặc định ứng dụng chạy ở **Chế độ Demo**: một backend giả lập ngay trong trình duyệt
(`src/api/mock.ts`, dùng chung với app mobile). Backend giả lập theo đúng route,
quyền và luồng trạng thái của API thật. Dữ liệu demo được giữ trong tab trình duyệt
(tải lại trang không mất) và đặt lại khi đóng tab hoặc khi bấm
**Cá nhân → Khôi phục dữ liệu demo**.

| Vai trò | Email | Mật khẩu |
|---|---|---|
| Sinh viên | student1@university.edu.vn | Student@123 |
| Cán bộ điều phối | coordinator@university.edu.vn | Coord@123 |
| Quản trị viên | admin@university.edu.vn | Admin@123 |

Ở màn đăng nhập có thể bấm thẻ vai trò để vào ngay.

## Kết nối backend thật

1. Chạy API (mặc định `http://localhost:5033`).
2. Thêm origin của web (ví dụ `http://localhost:5173`) vào `Cors:AllowedOrigins` của API.
3. Ở màn đăng nhập chọn **Máy chủ thật** và nhập địa chỉ API.

Có thể đặt địa chỉ mặc định qua biến môi trường `VITE_API_BASE_URL`
(xem `.env.example`). Access token được tự làm mới qua `/auth/refresh` khi gặp `401`.

## Build & deploy

```bash
npm run build      # kiểm tra kiểu + build ra dist/
npm run preview
```

`vercel.json` đã cấu hình rewrite cho SPA để deploy lên Vercel.

## Tính năng chính

- Sidebar theo vai trò (thu gọn được, chuyển thành ngăn kéo trên mobile).
- Bảng lệnh **Ctrl + K**: tìm trang, vị trí thực tập và thao tác nhanh; gõ không dấu vẫn tìm được.
- Tổng quan riêng cho từng vai trò: đếm ngược hạn nộp, việc cần làm, biểu đồ.
- Vị trí thực tập: tìm kiếm, lọc, xem dạng lưới/danh sách, đăng và sửa vị trí (cán bộ).
- Hồ sơ ứng tuyển: lưu nháp, nộp, rút; cán bộ xét duyệt, nhận hoặc từ chối kèm lý do.
- Đợt thực tập: xác nhận, phân công người hướng dẫn, nhật ký tiến độ có biểu đồ giờ,
  phản hồi nhật ký, phiếu đánh giá với điểm tổng tính trực tiếp
  (30% thái độ + 50% chuyên môn + 20% báo cáo, Đạt khi ≥ 5).
- Kỳ thực tập: tạo, sửa, mở, gia hạn, đóng, lưu trữ.
- Tài khoản và nhật ký hệ thống (quản trị viên).
- Có đủ trạng thái đang tải, rỗng, lỗi và không có quyền. Thao tác nguy hiểm đều hỏi xác nhận.
  Lỗi từ API hiện ngay cạnh trường nhập sai.
- Tôn trọng tùy chọn giảm chuyển động của hệ điều hành; có focus khi dùng bàn phím và nhãn truy cập.

## Cấu trúc

```
src/
  api/          types, client (JWT + refresh), endpoints, mock (Chế độ Demo)
  lib/          auth, theme, format, data hooks, audit labels
  components/   ui, overlay (toast/confirm/confetti), charts, Layout, opp, placement/
  pages/        Login, Dashboard, Opportunities, OpportunityDetail, Applications,
                ApplicationDetail, Placements, PlacementDetail, Periods, Users, Audit, Profile
```
