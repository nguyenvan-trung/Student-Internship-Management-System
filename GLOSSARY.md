# Quản lý thực tập sinh viên

Ngôn ngữ chung cho quy trình quản lý thực tập của sinh viên, từ mở kỳ và ứng tuyển đến theo dõi, đánh giá và hoàn tất. Dùng các tên dưới đây thống nhất trong yêu cầu, giao diện, API và mã nguồn.

## Kỳ và đăng ký

**Kỳ thực tập**:
Khoảng thời gian do nhà trường mở để sinh viên đăng ký và hoàn thành thực tập, gồm thời hạn và điều kiện áp dụng.
_Avoid_: đợt tuyển dụng, mùa thực tập (trừ khi quy định trường dùng các tên này)

**Vị trí thực tập**:
Một vị trí do doanh nghiệp hoặc nhà trường công bố trong một **Kỳ thực tập**, kèm yêu cầu và chỉ tiêu (trong mã nguồn/API ánh xạ với `InternshipOpportunity` / `opportunities`).
_Avoid_: job, tin tuyển dụng, cơ hội thực tập (thống nhất dùng **Vị trí thực tập** trong giao diện và tài liệu tiếng Việt)

**Hồ sơ ứng tuyển**:
Đề nghị của một sinh viên cho một **Vị trí thực tập**, gồm thông tin và tài liệu cần xét duyệt.
_Avoid_: đơn (nếu không nói rõ đơn nào), hồ sơ thực tập

**Trạng thái hồ sơ**:
Vị trí hiện tại của **Hồ sơ ứng tuyển** trong quy trình như nháp, đã nộp, đang xét, được nhận, bị từ chối hoặc đã rút.
_Avoid_: trạng thái (khi cần phân biệt trạng thái hồ sơ với kỳ/vị trí)

## Thực hiện và kết quả

**Đợt thực tập**:
Quá trình thực tập được hình thành sau khi **Hồ sơ ứng tuyển** được chấp nhận, gắn sinh viên với nơi tiếp nhận và người hướng dẫn.
_Avoid_: kỳ thực tập (đây là quá trình cá nhân; kỳ là khoảng thời gian chung)

**Nhật ký tiến độ**:
Các mục do sinh viên gửi trong **Đợt thực tập** để ghi nhận công việc, thời gian và minh chứng; người hướng dẫn có thể phản hồi.
_Avoid_: báo cáo (nếu đang nói về từng mục cập nhật định kỳ)

**Phiếu đánh giá**:
Đánh giá theo tiêu chí được thống nhất, do người có thẩm quyền gửi cho **Đợt thực tập**.
_Avoid_: điểm (nếu biểu mẫu còn có nhận xét/tiêu chí ngoài điểm số)

**Cán bộ điều phối**:
Người thuộc nhà trường quản lý kỳ, xử lý hồ sơ và theo dõi kết quả thực tập.
_Avoid_: admin (trừ vai trò quản trị kỹ thuật hệ thống)

**Người hướng dẫn**:
Người được phân công hướng dẫn hoặc đánh giá sinh viên trong **Đợt thực tập**.
_Avoid_: mentor (trong giao diện tiếng Việt)
