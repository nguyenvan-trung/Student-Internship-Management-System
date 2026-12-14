# Đặc tả thiết kế UX/UI (Web Responsive — Đầu vào cho Frontend)

**Định hướng:** Ứng dụng **Web Responsive** (React / Next.js / Vue, deploy trên Vercel/Cloudflare Pages) giao tiếp với Backend ASP.NET Core qua REST API. Tài liệu này dùng làm đầu vào bàn giao cho phần Frontend; nhiệm vụ Backend không trực tiếp xây dựng giao diện.

## 1. Nguyên tắc

- Mỗi vai trò (`Student`, `InternshipCoordinator`, `SystemAdministrator`) thấy thanh điều hướng (sidebar/navbar) và dữ liệu phù hợp nhiệm vụ của họ.
- Trạng thái dùng nhãn chữ (`Badge`) và biểu tượng; không dùng màu làm tín hiệu duy nhất.
- Biểu mẫu có nhãn cố định, nhóm trường hợp lý, ví dụ/giúp đỡ ngắn và lỗi cạnh trường sai (map trực tiếp từ `errors` trong `ApiErrorResponse`).
- Mọi thao tác gửi/lưu/xóa có phản hồi (`toast`/banner); thao tác nguy hiểm (rút hồ sơ, từ chối, hủy đợt thực tập, chốt kết quả, khóa tài khoản) có hộp thoại xác nhận.
- Danh sách hỗ trợ tìm kiếm/lọc/sắp xếp/phân trang, trạng thái rỗng có hướng dẫn hành động tiếp theo.
- Thiết kế responsive từ màn hình desktop (`1280px+`) đến tablet/mobile; bảng dữ liệu hỗ trợ cuộn ngang khi màn hình hẹp.

## 2. Cấu trúc thông tin đề xuất

### Sinh viên

- Tổng quan: việc cần làm, hạn gần nhất, trạng thái hồ sơ và đợt thực tập.
- Vị trí thực tập: danh sách, bộ lọc, trang chi tiết.
- Hồ sơ của tôi: nháp, đã nộp/đang xét, được nhận/từ chối, đã rút.
- Đợt thực tập & Nhật ký tiến độ (kèm minh chứng nếu bật ở giai đoạn 2).
- Phiếu đánh giá/kết quả và thông tin cá nhân.

### Cán bộ điều phối

- Tổng quan tiến độ theo kỳ.
- Quản lý kỳ, vị trí thực tập, hồ sơ ứng tuyển và phân công đợt thực tập.
- Theo dõi nhật ký tiến độ, nhắc việc và phiếu đánh giá.
- Báo cáo và quản lý tài khoản theo quyền.

### Người hướng dẫn doanh nghiệp (nếu nằm trong phạm vi)

- Danh sách sinh viên được phân công.
- Nhật ký tiến độ cần phản hồi và biểu mẫu phiếu đánh giá.

## 3. Màn hình trọng tâm

| Màn hình | Nội dung chính | Hành động chính |
|---|---|---|
| Đăng nhập | Nhận diện hệ thống, trường đăng nhập, thông báo trợ giúp | Đăng nhập |
| Tổng quan | Tóm tắt việc cần làm, hạn và hồ sơ gần đây | Đi đến việc cần xử lý |
| Danh sách vị trí thực tập | Tìm kiếm, lọc theo kỳ/địa điểm/lĩnh vực, thẻ vị trí | Xem chi tiết, lưu hoặc ứng tuyển |
| Chi tiết vị trí thực tập | Mô tả, yêu cầu, chỉ tiêu, hạn, đơn vị, trạng thái còn nhận | Ứng tuyển |
| Hồ sơ ứng tuyển | Thông tin, tài liệu, xác nhận trước khi gửi | Lưu nháp/nộp hồ sơ |
| Chi tiết hồ sơ | Trạng thái hiện tại, timeline, người phụ trách, lý do phản hồi | Chỉnh sửa (khi còn nháp) / rút / duyệt theo quyền |
| Đợt thực tập | Trạng thái (`PendingConfirmation` → `Completed`), thông tin nơi thực tập, người hướng dẫn | Xác nhận/từ chối (Sinh viên); phân công/chuyển đánh giá/chốt hoàn tất/hủy (Cán bộ) |
| Nhật ký tiến độ | Danh sách theo ngày thuộc đợt thực tập, nội dung, số giờ và phản hồi | Thêm/sửa mục (khi `InProgress` và chưa có phản hồi); phản hồi (Cán bộ/Người hướng dẫn) |
| Phiếu đánh giá | 3 tiêu chí chuẩn (`0.0–10.0`), điểm tổng, kết quả Đạt/Không đạt và nhận xét | Lưu phiếu (khi `AwaitingEvaluation`, Cán bộ/Người hướng dẫn); xem kết quả (Sinh viên sau `Completed`) |
| Quản lý kỳ | Thời gian, hạn nộp, giới hạn hồ sơ/sinh viên, trạng thái (`Draft`/`Open`/`Closed`/`Archived`) | Tạo/sửa/mở/gia hạn/đóng/lưu trữ kỳ |

## 4. Trạng thái giao diện cần thiết kế

Với từng trang có dữ liệu, mô tả đủ: đang tải, có dữ liệu, rỗng, lỗi tải, không có quyền, phiên đăng nhập hết hạn và kết quả thao tác. Không để trang trắng khi API lỗi. Cho phép thử lại hoặc chỉ rõ bước tiếp theo.

Với thao tác bất đồng bộ, khóa nút gửi trong lúc xử lý, hiển thị tiến trình phù hợp và tránh gửi lặp. Với biểu mẫu dài, giữ dữ liệu đã nhập khi có lỗi; cân nhắc lưu nháp.

## 5. Hướng dẫn trực quan và khả năng truy cập

- Duy trì phân cấp tiêu đề rõ, thứ tự tab theo thứ tự đọc, focus nhìn thấy được và điều khiển được bằng bàn phím.
- Tương phản văn bản thường tối thiểu 4.5:1; văn bản lớn tối thiểu 3:1.
- Dùng tên truy cập được cho control, label rõ cho từng trường và thông báo lỗi có cách sửa.
- Bảng dữ liệu có tiêu đề cột; khi cửa sổ hẹp, cho cuộn/điều chỉnh cột để nội dung và thao tác vẫn sử dụng được.
- Biểu đồ (nếu có) cần chú giải và bảng/tóm tắt văn bản tương đương.
- Chuyển động ngắn, có ý nghĩa; tôn trọng tùy chọn giảm chuyển động.
- Dùng icon nhất quán từ một bộ icon; icon-only cần tên truy cập được.

## 6. Nội dung và ngôn ngữ

Ưu tiên tiếng Việt ngắn gọn. Dùng cùng một thuật ngữ cho một trạng thái trên mọi màn hình. Lỗi nên nói điều gì xảy ra và cách khắc phục (ví dụ: “Hồ sơ chưa được gửi vì thiếu CV. Tải CV lên rồi thử lại.”).

## 7. Cần thống nhất khi đội Frontend bắt đầu xây dựng

- Chọn framework Web (React + Vite, Next.js hoặc Vue 3) và thư viện UI (Tailwind CSS / shadcn/ui / Ant Design).
- Bộ nhận diện trường, logo, màu chính và font chữ.
- Cách sinh TypeScript types từ `/openapi/v1.json` của Backend và cấu hình interceptor tự gọi `/api/v1/auth/refresh` khi nhận `401`.
- Domain deploy trên Vercel để Backend cập nhật vào `Cors:AllowedOrigins`.
