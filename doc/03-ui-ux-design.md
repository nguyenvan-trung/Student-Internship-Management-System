# Đặc tả thiết kế UX/UI

**Định hướng:** Ứng dụng desktop WPF trên Windows, ưu tiên rõ trạng thái, biểu mẫu dễ hoàn thành và truy cập được. Đây là đặc tả thiết kế, không phải giao diện đã xây dựng.

## 1. Nguyên tắc

- Mỗi vai trò thấy điều hướng và dữ liệu phù hợp nhiệm vụ của họ.
- Trạng thái dùng nhãn chữ và biểu tượng; không dùng màu làm tín hiệu duy nhất.
- Biểu mẫu có nhãn cố định, nhóm trường hợp lý, ví dụ/giúp đỡ ngắn và lỗi cạnh trường sai.
- Mọi thao tác gửi/lưu/xóa có phản hồi; thao tác nguy hiểm có xác nhận và cách khôi phục nếu có thể.
- Danh sách hỗ trợ tìm kiếm/lọc/sắp xếp, trạng thái rỗng có hướng dẫn hành động tiếp theo.
- Xác định kích thước cửa sổ tối thiểu; khi resize, bảng/danh sách/form phải tiếp tục truy cập được và không che hành động chính.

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
| Chi tiết hồ sơ | Trạng thái hiện tại, timeline, người phụ trách, lý do phản hồi | Bổ sung/rút/duyệt theo quyền |
| Nhật ký tiến độ | Danh sách theo ngày thuộc đợt thực tập, nội dung, minh chứng và phản hồi | Thêm/cập nhật mục |
| Phiếu đánh giá | Tiêu chí, mô tả thang điểm, nhận xét và xác nhận gửi | Lưu/gửi đánh giá |
| Quản lý kỳ | Thời gian, điều kiện, số liệu và danh sách hồ sơ | Tạo/sửa/đóng kỳ |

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

## 7. Cần quyết định trước khi vẽ prototype WPF

- Phiên bản Windows tối thiểu, kích thước cửa sổ/độ phân giải hỗ trợ.
- Bộ nhận diện trường, logo, màu chính và font được phép sử dụng.
- Tên gọi chính thức của các vai trò, trạng thái và biểu mẫu.
- Cách đóng gói/cài đặt/cập nhật ứng dụng cho người dùng demo.
