# Nhật ký AI của Đỗ Triệu Đức Phương

**Tài khoản GitHub** `ducphuong2005` · **Vai trò** Phân tích nghiệp vụ, rà soát tích hợp và tài liệu

**Công cụ** OpenAI Codex · **Model** GPT-6 · **Phạm vi** Phiên làm việc ngày 15–16/12/2026

Các trích đoạn dưới đây giữ nguyên lời yêu cầu chính. Đề bài SSI-04, ảnh đính kèm và đường dẫn công khai được mô tả riêng. Mã AI liên kết với [sổ công cụ](01-ai-tool-register.md). Những lần kiểm tra bằng Codex được ghi riêng với quyết định của Phương.

## AI-012 — Rà soát PR và chạy thử ngày 15/12

1. “xem cho tôi PR mới nhất có còn gì vướng bận không”
2. “chạy thử cho tôi xem như nào”
3. “chạy lại đi, mới fetch code mới về”
4. “lấy code từ develop mới về để chạy xem”
5. “tưởng giao diện mới snhuw này” — kèm ảnh dashboard quản trị trên Windows.

Codex đọc [PR #5](https://github.com/nguyenvan-trung/Student-Internship-Management-System/pull/5), kiểm tra TypeScript, chạy Expo và Vite, rồi thử các tài khoản mẫu trong trình duyệt. Hai lượt CI trên PR chạy bộ test .NET. Thử nghiệm phản hồi làm mới token đến muộn cho thấy phiên có thể được khôi phục sau đăng xuất. Hai điểm khác cần theo dõi là kết quả lọc về sai thứ tự và thống kê chỉ tính trên trang đầu.

Phương gửi ảnh để đối chiếu giao diện. Bản desktop tại `b6754f1` dùng giao diện đen trắng. Lúc đối chiếu, máy macOS chỉ chạy được web và Expo. Giao diện web sau đó cũng được cập nhật ở `3d77be9`.

## AI-017 — Kịch bản demo và rà soát yêu cầu ngày 15–16/12

1. “đây là web tôi đã deploy, hãy đọc và list ra cho tôi những chức năng và công nghệ cần cho vào trong video demo”
2. “tóm tắt những ý chính thôi, đừng ghi dài, ghi mấy dòng chính để tôi biết thôi”
3. “Đọc file docx tôi mới up lên ở trong phần doc, và xem cho tôi web của tôi đã đáp ứng đủ các yêu cầu trong đó chưa” — kèm đề SSI-04 và URL Vercel.
4. “làm cho tôi 1 bảng những lỗi chưa hoàn thành để tôi hoàn thành”
5. “điền cho tôi lỗi đó của người nào, thuộc nhiệm vụ của ai thì sửa”
6. “phần test của Phương để sau đi, chỉ liệt kê những chức năng đang chưa hoàn thành”

Codex đối chiếu web Demo, Swagger và mã tại `00ff664` với đề. Phương yêu cầu thu gọn 34 đầu việc thành 20 hạng mục chức năng, giữ người phụ trách và người phối hợp. Bảng `SSI-04-Chuc-nang.xlsx` là danh sách tại thời điểm rà soát. Các thay đổi của Trung tại `f10ea23`, `741e482` và `0aa7ef3` cần được tính đến khi đánh giá lại từng mục.

## AI-018 — Báo cáo tiếng Anh ngày 16/12

> xem lại file docx yêu cầu bài tập lớn và gửi cho tôi mục lục của đề tài của tôi

> dựa theo mục lục đã phân tích và yêu cầu trong file docx
> hãy hoàn thành cho tôi báo cáo của môn này
>
> viết bằng tiếng Anh, không được mở ngoặc giải thích rườm rà, dung lượng >40 trang <50 trang
> lên web đã deploy của tôi để chụp ảnh cho vào báo cáo: https://student-internship-management-syste-amber.vercel.app/login?next=%2F
> viết theo format chuẩn chỉ, sạch sẽ, font Times new roman, căn chỉnh đẹp
> phần lý thuyết thì research trên mạng và không viết rườm rà, không mở ngoặc giải thích hay viết tắt nhiều từ
> viết xong báo cáo thì verify lại 1 lần để xem khớp với web chưa
> output: file .docx không bị lỗi, mở được bình thường bằng MS Word

Codex lập mục lục, tra cứu tài liệu kỹ thuật, chụp giao diện và soạn bản Word 48 trang. Kiểm tra tự động trong Word xác nhận phân trang và mục lục. Phiên trình duyệt thứ hai đối chiếu tổng 34,5 giờ trong 5 ngày và điểm 8,90 của một đợt thực tập khác. Thử nghiệm XSD trong phụ lục dùng dữ liệu giả lập riêng.

**Giới hạn của bản thảo** Báo cáo phản ánh phiên bản `00ff664`. Phần nhận xét về vai trò, báo cáo tổng hợp và XML cần cập nhật theo bản sau khi Trung bổ sung tính năng. Phương cần duyệt nội dung trước khi xác nhận nộp.

## AI-019 — Bổ sung hồ sơ ngày 16/12

> Trung đã làm phần này
> có phần AI log hay phần nào thì bạn ghi phần của tôi vào nhá, cả model

Phương cung cấp ảnh tổng hợp công việc của Trung. Codex đối chiếu tác giả commit `0aa7ef3`, tách phần triển khai của Trung khỏi phần rà soát của Phương và cập nhật hồ sơ ở mốc `669baf6`.
