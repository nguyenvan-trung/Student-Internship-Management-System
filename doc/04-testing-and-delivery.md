# Chiến lược kiểm thử và CI/CD

**Mục tiêu:** Có bằng chứng hệ thống làm đúng trước khi demo hoặc phát hành. Bộ test cần bám yêu cầu và rủi ro, không cần chạy mọi loại kiểm thử trong mọi commit.

## Mô hình phát hành đề xuất (Web App — Chi phí tối ưu)

- **Môi trường phát triển / CI (GitHub Actions):** Chạy PostgreSQL cục bộ/container cho phát triển và kiểm thử tích hợp; GitHub Actions tự động `dotnet restore`, `dotnet build` và chạy toàn bộ 4 tầng test Backend trên Ubuntu runner (nhanh và miễn phí).
- **Môi trường Public Demo ($0/tháng):** Deploy Backend ASP.NET Core bằng multi-stage `Dockerfile` lên **Render Free** (hoặc **Azure App Service** bằng gói **Azure for Students** $100 credit miễn phí), nối tới **Neon PostgreSQL Free Tier** (`main` branch). Frontend Web (phần tách riêng) deploy trên **Vercel Free** gọi API qua HTTPS + CORS. Chi tiết xem tại [09-deployment-and-cloud-guide.md](09-deployment-and-cloud-guide.md).

## 1. Ma trận kiểm thử Backend đề xuất

| Cấp | Project Test | Kiểm tra | Ví dụ |
|---|---|---|---|
| **Unit (Domain)** | `StudentSystem.Domain.Tests` | Quy tắc nghiệp vụ nội tại & 4 state machines | Chuyển trạng thái hợp lệ/trái phép; `Quota` invariant; `EvaluationScores` tính `TotalScore` & `Pass`/`Fail` |
| **Unit (Application)** | `StudentSystem.Application.Tests` | Điều phối Service với Mock/Fake & `FakeClock` | Quá hạn `ApplicationDeadline`; vượt `MaxApplicationsPerStudent`; auto-withdraw khi xác nhận `Placement`; chặn IDOR |
| **Integration (DB)** | `StudentSystem.Infrastructure.IntegrationTests` | EF Core + PostgreSQL thật (Docker / Neon branch test) | Migrations, partial unique indexes, **duyệt đồng thời 2 request vào vị trí còn 1 chỉ tiêu (`xmin` concurrency)** |
| **Integration (API)** | `StudentSystem.Api.IntegrationTests` | Full HTTP pipeline qua `WebApplicationFactory<Program>` | Status `200/201/400/401/403/404/409`, JWT Auth, khóa tài khoản thu hồi refresh token, CORS headers, format lỗi `ApiErrorResponse` |
| **Contract** | OpenAPI `/openapi/v1.json` | Hình dạng Request/Response DTO | Đảm bảo không rò rỉ entity/field nội bộ; đồng bộ hợp đồng với Frontend |
| **Manual Acceptance** | Swagger UI / Scalar / Frontend | Nghiệm thu E2E toàn luồng | Mở kỳ → Công bố vị trí → SV nộp 2 bước → Duyệt → Xác nhận → Nhật ký → Đánh giá → Chốt → Xem AuditLog |

## 1.1. Mô tả chi tiết phương pháp và yêu cầu kiểm thử

| Hạng mục kiểm thử | Mô tả chi tiết cách thực hiện | Tiêu chí đạt / Lưu ý quan trọng |
|---|---|---|
| **Kiểm thử quy tắc nghiệp vụ cốt lõi** | Kiểm tra trực tiếp từng quy tắc chuyển trạng thái, điều kiện hợp lệ của kỳ thực tập, vị trí, hồ sơ ứng tuyển và đợt thực tập một cách độc lập, không phụ thuộc cơ sở dữ liệu hay mạng. | Mọi chuyển trạng thái hợp lệ đều thành công; mọi thao tác trái quy tắc (như nộp khi kỳ đóng, từ chối thiếu lý do) đều bị chặn nhất quán. |
| **Kiểm thử điều phối luồng nghiệp vụ** | Kiểm tra từng ca sử dụng ở tầng điều phối bằng cách thay thế các phụ thuộc bên ngoài (lưu trữ dữ liệu, xác thực người dùng, lưu tệp) bằng thành phần giả lập có kiểm soát. | Xác nhận đúng thứ tự kiểm tra quyền, kiểm tra dữ liệu đầu vào, gọi quy tắc nghiệp vụ và trả kết quả mong đợi cho cả tình huống thành công lẫn lỗi. |
| **Kiểm thử tích hợp API** | Gửi yêu cầu HTTP đầy đủ qua toàn bộ luồng xử lý phía máy chủ (định tuyến, kiểm tra dữ liệu đầu vào, xác thực, phân quyền, xử lý ngoại lệ và trả phản hồi) để kiểm chứng hành vi thực tế của từng endpoint. | Mã trạng thái HTTP (`200`, `201`, `400`, `401`, `403`, `404`, `409`, `500`), cấu trúc dữ liệu trả về và thông báo lỗi khớp hoàn toàn với hợp đồng API; không lộ chi tiết nội bộ khi có lỗi hệ thống. |
| **Kiểm thử tích hợp cơ sở dữ liệu** | Chạy kiểm thử trên một cơ sở dữ liệu quan hệ PostgreSQL thật dành riêng cho kiểm thử (không dùng cơ sở dữ liệu giả lập trong bộ nhớ) để xác minh ánh xạ bảng, migration, truy vấn lọc/phân trang và ràng buộc toàn vẹn. | Xác nhận các ràng buộc duy nhất (chống nộp trùng hồ sơ, chống tạo trùng đợt thực tập), giao dịch và xử lý tranh chấp đồng thời (chống duyệt vượt chỉ tiêu) hoạt động đúng như thiết kế. |
| **Cô lập và làm sạch dữ liệu kiểm thử** | Trước hoặc sau mỗi ca kiểm thử tích hợp, đưa dữ liệu kiểm thử về trạng thái sạch ban đầu và chỉ khởi tạo dữ liệu mẫu tối thiểu cần thiết cho ca đó. | Các ca kiểm thử chạy độc lập với nhau, không phụ thuộc thứ tự chạy và có thể lặp lại nhiều lần với cùng kết quả. |
| **Kiểm thử theo mốc thời gian** | Sử dụng nguồn thời gian có thể điều chỉnh được trong môi trường kiểm thử thay vì phụ thuộc trực tiếp vào đồng hồ máy tính. | Kiểm chứng chính xác các trường hợp biên như đúng thời điểm hết hạn nộp hồ sơ, đóng kỳ thực tập hoặc hết hạn phiên đăng nhập mà không cần chờ thời gian thực. |
| **Kiểm thử giao diện và tương tác client** | Kiểm tra logic điều khiển màn hình WPF với nguồn phản hồi API được giả lập cho đủ các kịch bản (thành công, dữ liệu rỗng, lỗi xác thực, mất kết nối, hết phiên). | Giao diện hiển thị đúng trạng thái đang tải, giữ dữ liệu đã nhập khi gửi lỗi, khóa nút chống gửi lặp và cho phép thử lại mà không cần khởi động máy chủ thật. |

## 1.2. Ma trận truy vết yêu cầu ↔ kiểm thử (MVP)

| Mã FR | Phạm vi kiểm tra chính | Mức độ kiểm thử áp dụng |
|---|---|---|
| **FR-01** | Đăng nhập đúng/sai, phiên đăng nhập hết hạn, làm mới (rotation) và thu hồi phiên, khóa tài khoản chặn đăng nhập/refresh, phân quyền theo vai trò | Kiểm thử tích hợp API, Kiểm thử giao diện client |
| **FR-02** | Vòng đời kỳ (`Draft` → `Open` → `Closed` → `Archived`), kiểm tra khoảng ngày và hạn nộp, gia hạn hạn nộp, chặn `Archived` khi còn hồ sơ/đợt chưa kết thúc | Kiểm thử quy tắc nghiệp vụ, Kiểm thử tích hợp API |
| **FR-03** | Tạo/sửa/công bố/đóng/mở lại vị trí thực tập, tìm kiếm/lọc/phân trang, cấm giảm `Quota < AcceptedCount`, tự đóng khi `AcceptedCount == Quota` | Kiểm thử quy tắc nghiệp vụ, Kiểm thử tích hợp cơ sở dữ liệu, Kiểm thử tích hợp API |
| **FR-04** | Luồng 2 bước lưu nháp (`Draft`) → sửa nháp → nộp (`Submitted`) → rút (`Withdrawn`); chặn nộp khi kỳ đóng/quá hạn/vị trí đóng/vượt `MaxApplicationsPerStudent` hoặc nộp trùng; cho nộp lại sau `Rejected`/`Withdrawn` | Kiểm thử quy tắc nghiệp vụ, Kiểm thử điều phối, Kiểm thử tích hợp API |
| **FR-05** | Duyệt `UnderReview` → `Accepted`/`Rejected` (bắt buộc lý do), chặn IDOR, chống vượt chỉ tiêu khi duyệt đồng thời (`409 Conflict`), chặn duyệt nếu sinh viên đã có `Placement` hoạt động cùng kỳ, tự tạo `Placement` ở `PendingConfirmation` | Kiểm thử quy tắc nghiệp vụ, Kiểm thử tích hợp cơ sở dữ liệu, Kiểm thử tích hợp API |
| **FR-06** | Sinh viên xác nhận `Placement` (`PendingConfirmation` → `InProgress`) tự động rút hồ sơ chờ và hủy `Placement` chờ khác cùng kỳ (hoàn trả chỉ tiêu); hủy ở `PendingConfirmation` hoàn trả chỉ tiêu còn hủy ở `InProgress` không hoàn; nhật ký tiến độ chỉ tạo/sửa khi `InProgress` và chưa có phản hồi | Kiểm thử quy tắc nghiệp vụ, Kiểm thử điều phối, Kiểm thử tích hợp cơ sở dữ liệu, Kiểm thử tích hợp API |
| **FR-07** | Chuyển `AwaitingEvaluation`, lưu 1 phiếu đánh giá duy nhất (3 tiêu chí `0.0–10.0`), server tự tính `TotalScore` & `Outcome` (`Pass`/`Fail`), chặn `Completed` khi chưa có phiếu, khóa sửa nhật ký/phiếu sau `Completed` | Kiểm thử quy tắc nghiệp vụ, Kiểm thử tích hợp API |
| **FR-10** | Ghi nhận đầy đủ `AuditLog` chỉ đọc (người thực hiện, thời điểm, lý do) cho các thao tác duyệt, gia hạn, chuyển trạng thái và khóa tài khoản | Kiểm thử tích hợp API |

## 2. Trường hợp kiểm thử ưu tiên

- Đăng nhập đúng/sai, phiên hết hạn; quyền từng vai trò.
- Tạo/sửa/nộp hồ sơ hợp lệ; thiếu trường, dữ liệu sai, gửi trùng.
- Hạn nộp đã qua hoặc kỳ đóng; chuyển trạng thái không hợp lệ.
- Truy cập hồ sơ bằng ID của người dùng khác.
- Duyệt/từ chối có lý do; lịch sử lưu đúng người và thời điểm.
- Nhật ký và tệp: loại/kích thước không hợp lệ, lỗi tải lên, quyền đọc.
- API trả 400/401/403/404/409/500 phù hợp; lỗi 500 không lộ stack trace.
- Danh sách rỗng/lớn, lọc và phân trang; timezone và định dạng ngày.
- WPF: loading, lỗi mạng, thử lại, empty state, điều hướng bàn phím, resize cửa sổ và mất kết nối API.

## 3. Đề xuất pipeline CI

Mỗi pull request/commit vào nhánh chính nên chạy:

1. Restore dependency và build solution ở cấu hình thống nhất.
2. Chạy unit test và integration test có thể chạy ổn định trong CI.
3. Kiểm tra formatting/lint nếu nhóm đã thống nhất công cụ.
4. Kiểm tra secrets và dependency; xem xét kết quả trước khi merge.
5. Lưu test report và artifact build khi phù hợp.

Hiện repository chưa có project test/workflow CI được thấy trong cấu trúc đã kiểm tra. Khi nhóm tạo chúng, cập nhật lệnh chính xác tại đây. CI phải dùng dữ liệu giả và secrets của môi trường CI, không dùng dữ liệu thật.

## 4. CD và phát hành theo mức

| Mức | Có cần cho đồ án? | Mô tả |
|---|---|---|
| Chạy local | Có | Hướng dẫn để giảng viên/nhóm khởi chạy và tái tạo dữ liệu demo |
| CI tự động | Nên có | Build và test tự động khi push/PR; tạo bằng chứng chất lượng |
| Deploy staging | Tốt nếu còn thời gian | Môi trường demo online với dữ liệu giả, bảo vệ quyền truy cập phù hợp |
| Public production | Không mặc định bắt buộc | Chỉ làm khi có yêu cầu thật, hosting, domain, bảo mật, backup, giám sát và phê duyệt dữ liệu |

Mô hình Tunnel cho demo: `WPF trên Windows → Cloudflare API hostname → Tunnel → cloudflared trên VPS/Server → API localhost → PostgreSQL nội bộ`. Tunnel không tự lo backup, cập nhật máy chủ, high availability hay vận hành database. Tham khảo [Cloudflare Tunnel get started](https://developers.cloudflare.com/tunnel/get-started/).

Public API và phát hành ứng dụng WPF là hai phần riêng: API được deploy lên server, còn WPF được cài/chạy trên máy Windows. Nếu chỉ cần demo từ xa, staging được bảo vệ thường phù hợp hơn khi dùng dữ liệu thật.

## 5. Cổng phát hành đề xuất

Trước deploy staging: CI xanh, migration có kế hoạch, cấu hình không chứa secrets trong repo, smoke test API qua HTTPS và cài/chạy thử WPF artifact trên Windows được hỗ trợ.

Trước production: chủ dữ liệu và đơn vị vận hành chấp thuận; phân quyền đã kiểm tra; backup/restore được xác minh; HTTPS/domain, log/monitoring, xử lý sự cố, cập nhật lỗ hổng và chính sách dữ liệu đã có người phụ trách. Đây là mục tiêu vận hành nếu triển khai thật, không phải yêu cầu tối thiểu cho bản demo trên máy.

## 6. Báo cáo kiểm thử

Ghi phiên bản/commit, môi trường, lệnh chạy, số test đạt/trượt/bỏ qua, lỗi đã biết và người xác nhận. Phân biệt “đã kiểm thử” với “đã triển khai”; không ghi đạt nếu chưa có bằng chứng chạy.
