# Định hướng hợp đồng API

Đây là quy ước đề xuất để API và client có hợp đồng ổn định. Endpoint nghiệp vụ dưới đây chưa được xác nhận là đã triển khai.

## 1. Quy ước chung

- Prefix phiên bản đề xuất: `/api/v1`.
- Dùng danh từ số nhiều cho resource; JSON camelCase; ngày giờ ISO 8601 có timezone.
- Dùng HTTP status có nghĩa: `200` đọc/cập nhật, `201` tạo, `204` xóa thành công không body, `400` dữ liệu sai, `401` chưa xác thực, `403` không đủ quyền, `404` không tìm thấy, `409` xung đột trạng thái, `500` lỗi không dự kiến.
- Lỗi có mã máy đọc được, thông điệp ngắn và mã tương quan; không trả stack trace hoặc chi tiết nội bộ.
- Danh sách lớn có phân trang và quy tắc sắp xếp rõ ràng.
- Các thao tác đổi trạng thái cần authorization và ghi lịch sử.

## 2. DTO cần có ở ranh giới API

**Có, cần DTO** vì WPF và API trao đổi dữ liệu qua HTTP. DTO là hợp đồng truyền dữ liệu; nó không thay thế entity/aggregate của DDD.

- **Request DTO theo use case:** ví dụ `SubmitApplicationRequest`, `ReviewApplicationRequest`, `CreateInternshipPeriodRequest`. Chỉ nhận trường client được phép gửi; không nhận `StudentId`, role, điểm đã tính hoặc trạng thái mà server phải tự xác định.
- **Query DTO:** ví dụ `OpportunitySearchRequest` với từ khóa, bộ lọc, trang và kích thước trang.
- **Response DTO:** dùng dạng summary cho danh sách và detail cho màn hình chi tiết; chỉ trả thông tin người dùng đó được phép xem.
- **DTO dùng chung:** `PagedResponse<T>` cho danh sách phân trang và error response thống nhất (Problem Details hoặc format đã chọn).
- **Upload:** nếu có tệp, endpoint nhận multipart/form-data; metadata/ID/kết quả trả về vẫn có response DTO. Không nhúng nội dung tệp lớn vào JSON/Base64.

Ví dụ tên file C# có thể thấy trong cây đích: `StudentSystem.Api/Contracts/Applications/SubmitApplicationRequest.cs`, `ApplicationDetailResponse.cs`, `StudentSystem.Api/Contracts/Common/PagedResponse.cs`. Đây là tên đề xuất; các file chưa tồn tại trong source hiện tại.

Không cần tạo DTO cho mọi entity, value object hoặc thuộc tính nội bộ. Tạo theo input/output thực sự của endpoint/use case; request tạo, cập nhật và chuyển trạng thái nên là các DTO riêng khi quyền/trường cho phép khác nhau.

## 3. Nơi đặt DTO và mapping

- HTTP request/response DTO đặt trong `StudentSystem.Api/Contracts`, nhóm theo bounded context/use case.
- WPF trao đổi bằng typed client/DTO sinh từ OpenAPI, hoặc client contracts riêng trong project WPF. Không tham chiếu project Domain/Application server và không dùng EF entity làm payload.
- Application có thể dùng command/query/result model riêng để điều phối use case. API map request DTO sang command/query và map kết quả use case sang response DTO.
- Domain aggregate chỉ nhận hành vi nghiệp vụ; không thêm attribute JSON/HTTP để phục vụ client.
- Duy trì mapping tường minh để kiểm soát field được phép đọc/ghi; tránh trả entity trực tiếp bằng automatic serialization.

## 4. Resource đề xuất

| Resource | Ví dụ đường dẫn | Mục đích |
|---|---|---|
| Xác thực | `/api/v1/auth/login`, `/api/v1/auth/refresh`, `/api/v1/auth/logout` | Đăng nhập JWT, làm mới phiên, thu hồi refresh token |
| Người dùng | `/api/v1/users/me` | Thông tin tài khoản hiện tại |
| Kỳ thực tập | `/api/v1/internship-periods` | Liệt kê và quản lý kỳ |
| Vị trí thực tập | `/api/v1/opportunities` | Tìm kiếm và quản lý vị trí thực tập |
| Hồ sơ ứng tuyển | `/api/v1/applications`, `/api/v1/applications/{id}/submit`, `/api/v1/applications/{id}/review`, `/api/v1/applications/{id}/withdraw` | Lưu nháp, nộp, duyệt/từ chối, rút và xem trạng thái hồ sơ |
| Đợt thực tập | `/api/v1/placements` | Quản lý đợt thực tập hình thành sau khi hồ sơ đạt `Accepted` và phân công người hướng dẫn |
| Nhật ký tiến độ | `/api/v1/placements/{placementId}/progress-entries` | Ghi nhận tiến độ và phản hồi theo `PlacementId` |
| Phiếu đánh giá | `/api/v1/placements/{placementId}/evaluations` | Gửi/xem phiếu đánh giá cuối kỳ theo `PlacementId` |

## 5. Ví dụ hợp đồng minh họa

### Tạo nháp và nộp hồ sơ ứng tuyển

Luồng chuẩn tách 2 bước (khớp FR-04):
1. `POST /api/v1/applications` — tạo hồ sơ ở trạng thái `Draft` (trả về `201 Created`).
2. `POST /api/v1/applications/{id}/submit` — xác thực điều kiện/hạn nộp và chuyển sang `Submitted` (trả về `200 OK`).

*(Nếu nhóm thống nhất cho phép nộp thẳng không cần bước nháp trong MVP, có thể giữ một endpoint `POST /api/v1/applications` tạo trực tiếp trạng thái `Submitted`, nhưng phải chốt thống nhất trong OpenAPI và test.)*

Ví dụ request tạo hồ sơ (`POST /api/v1/applications`):

```json
{
  "opportunityId": "opportunity-id",
  "coverLetter": "Nội dung giới thiệu ngắn"
}
```

Server lấy `StudentId` từ danh tính đã xác thực (`ICurrentUser`), không tin `StudentId` do client tự gửi. Phản hồi minh họa sau khi nộp thành công (`ApplicationReceiptResponse`):

```json
{
  "id": "application-id",
  "status": "Submitted",
  "submittedAt": "2026-12-07T10:00:00Z"
}
```

### Lỗi validation minh họa

```json
{
  "code": "validation_failed",
  "message": "Vui lòng kiểm tra lại thông tin.",
  "traceId": "request-correlation-id",
  "errors": {
    "opportunityId": ["Vị trí thực tập không còn nhận hồ sơ."]
  }
}
```

Đây là ví dụ để thống nhất thiết kế; cần đồng bộ với format lỗi thực tế (ví dụ Problem Details) khi triển khai.

## 6. Tài liệu hóa

- Duy trì OpenAPI khớp với endpoint thực tế và ví dụ response.
- Mô tả quyền cần thiết, validation, trạng thái có thể thay đổi và lỗi thường gặp cho từng endpoint.
- Không đưa dữ liệu cá nhân thật hoặc token thật vào ví dụ.
- Chỉ công khai tài liệu API theo quyết định vận hành; tài liệu đầy đủ không đồng nghĩa endpoint phải public không kiểm soát.
