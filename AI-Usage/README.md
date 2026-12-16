# Hồ sơ Sử dụng AI Bắt buộc (`AI-Usage`) — Đề tài SSI-04

Thư mục này tổng hợp minh chứng theo **Mục III (Mandatory AI Use Documentation)**, **Mục VII (AI Usage Register Template)** và **Mục VIII (AI Progress Timeline Template)** trong đề bài *Software Systems Integration Final Project Requirements*.

## Danh mục tài liệu
1. [01-ai-tool-register.md](01-ai-tool-register.md) — Bảng đăng ký toàn bộ phiên sử dụng công cụ AI (`AI-001` đến `AI-019`), phân loại quyết định (`Accepted / Modified / Rejected / Learning only`) và mã commit đối chiếu.
2. [02-ai-progress-timeline.md](02-ai-progress-timeline.md) — Nhật ký tiến độ theo dòng thời gian (Initial state → AI action → AI output → Human evaluation → Decision → Implementation → Verification → Reflection).
3. [03-rejected-and-modified-ai-cases.md](03-rejected-and-modified-ai-cases.md) — **7 tình huống thực tế** chỉnh sửa hoặc từ chối gợi ý của AI (vượt yêu cầu tối thiểu 3 tình huống), kèm nguyên nhân kỹ thuật và cách xử lý đã kiểm chứng.
4. [04-verification-and-contribution-map.md](04-verification-and-contribution-map.md) — Biên bản kiểm chứng của sinh viên (67/67 tests, CI/CD, Neon, Render, Vercel), bản đồ đóng góp thành viên và bài học rút ra.
5. [05-phuong-prompt-log.md](05-phuong-prompt-log.md) — Công cụ, model, yêu cầu và kết quả đối chiếu của Đỗ Triệu Đức Phương.

## Cam kết bảo mật dữ liệu
- Không đưa mật khẩu thật, API keys, JWT Secret production hay dữ liệu cá nhân thật của sinh viên vào prompt gửi AI.
- File `.env` chứa chuỗi kết nối Neon PostgreSQL được chặn hoàn toàn bởi `.gitignore` và `.dockerignore`.
