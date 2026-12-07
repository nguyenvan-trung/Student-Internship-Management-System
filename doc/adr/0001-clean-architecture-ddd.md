# ADR-0001: Clean Architecture và DDD cho hệ thống quản lý thực tập

- **Trạng thái:** Đã chọn theo yêu cầu dự án
- **Ngày:** 2026-12-07

## Bối cảnh

Hệ thống có nhiều quy tắc về kỳ thực tập, vị trí, hồ sơ, chuyển trạng thái, phân công, tiến độ và đánh giá. Đặt toàn bộ quy tắc trong controller hoặc truy vấn database sẽ làm khó kiểm thử và dễ tạo trạng thái sai. Repo hiện mới có API mẫu và WPF mẫu; chưa có mô hình nghiệp vụ được triển khai.

## Quyết định

Dùng **Clean Architecture** để hướng dependency vào Domain, kết hợp **Domain-Driven Design (DDD)** để mô hình hóa các quy tắc nghiệp vụ. Bắt đầu với một bounded context chính: **Quản lý thực tập**. Chia phần server thành Domain, Application, Infrastructure và API; dùng **WPF làm client desktop trên Windows** gọi API qua HTTPS.

Các aggregate root đề xuất ban đầu:

- `InternshipPeriod`: thời gian, điều kiện và trạng thái mở/đóng của kỳ.
- `InternshipOpportunity`: yêu cầu, chỉ tiêu và trạng thái công bố của vị trí; tham chiếu kỳ bằng ID.
- `Application`: hồ sơ của sinh viên cho một vị trí; quản lý quy tắc nộp, duyệt, từ chối và rút.
- `Placement`: đợt thực tập được hình thành khi hồ sơ được chấp nhận; quản lý phân công và vòng đời thực tập.
- `ProgressEntry` và `Evaluation`: tách thành aggregate riêng nếu lịch sử/tập con có vòng đời độc lập hoặc lớn; giữ tham chiếu `PlacementId`.

Đây là mô hình khởi đầu cần được kiểm tra với quy định của trường. Không gộp toàn bộ quá trình vào một aggregate lớn; thao tác qua nhiều aggregate cần được điều phối trong Application layer và dùng ràng buộc database cho tính duy nhất cần bảo vệ đồng thời.

## Quy tắc dependency

```text
WPF client --HTTPS/JSON--> API
                             |
                             v
Application <────────── Infrastructure
     |
     v
  Domain
```

- Domain không tham chiếu ASP.NET Core, EF Core, database hoặc project ngoài.
- Application tham chiếu Domain; chứa use case, authorization policy ở mức ứng dụng, transaction boundary và port/interface.
- Infrastructure implement persistence, identity và file-storage ports do Application/Domain định nghĩa.
- API là composition root/server presentation: nhận request, xác thực/ủy quyền, gọi use case và trả kết quả.
- WPF chỉ là client presentation; gọi API qua HTTP contracts, không tham chiếu Domain, Application hay Infrastructure phía server.
- Không để controller/page tự chứa quy tắc chuyển trạng thái; không để Domain gọi ngược Infrastructure.

## Lựa chọn khác đã cân nhắc

- **CRUD nhiều tầng đơn giản:** ít cấu trúc ban đầu nhưng quy tắc chuyển trạng thái dễ phân tán khi chức năng tăng.
- **Microservices:** tốn chi phí deploy, quan sát và giao tiếp cho quy mô đồ án; chưa cần tách service.
- **DDD đầy đủ/event sourcing:** quá nặng khi quy định nghiệp vụ còn cần xác nhận; chưa dùng event sourcing.

## Hệ quả

- Tăng số project và quy ước ban đầu; cần giữ cấu trúc vừa đủ và không tạo abstraction khi chưa có use case.
- Domain rules có thể kiểm thử không cần database/web host.
- PostgreSQL/EF Core nằm ở Infrastructure; database schema không trở thành mô hình miền.
- API contract/DTO không dùng trực tiếp làm entity/aggregate của Domain; WPF trao đổi với API bằng DTO/HTTP contract.
- Cập nhật `GLOSSARY.md` khi nhóm chốt thêm thuật ngữ nghiệp vụ.
