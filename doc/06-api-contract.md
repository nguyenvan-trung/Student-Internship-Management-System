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

**Có, bắt buộc dùng DTO** vì Frontend Web (React/Vue/Next.js) và Backend ASP.NET Core trao đổi dữ liệu qua HTTP/JSON. DTO là hợp đồng truyền dữ liệu bàn giao cho Frontend; nó không thay thế entity/aggregate của DDD.

- **Request DTO theo use case:** ví dụ `CreateApplicationRequest`, `ReviewApplicationRequest`, `CreatePeriodRequest`, `UpsertEvaluationRequest`. Chỉ nhận trường client được phép gửi; không nhận `StudentId`, role, `TotalScore`, `Outcome` hay trạng thái mà server phải tự xác định.
- **Query DTO:** ví dụ `SearchOpportunitiesQuery` với từ khóa, bộ lọc, trang và kích thước trang.
- **Response DTO:** dùng dạng summary (`*ListItemResponse`) cho danh sách và detail (`*DetailResponse`) cho màn hình chi tiết; chỉ trả thông tin người dùng đó được phép xem.
- **DTO dùng chung:** `PagedResponse<T>` cho danh sách phân trang và `ApiErrorResponse` thống nhất (Problem Details hoặc format đã chọn).
- **Upload *(Giai đoạn 2)*:** nhận `multipart/form-data`; response chỉ trả metadata/ID. Không nhúng nội dung tệp lớn vào JSON/Base64.

## 3. Nơi đặt DTO, CORS và bàn giao cho Frontend

- Toàn bộ HTTP request/response DTO đặt trong `StudentSystem.Api/Contracts/{Module}`, dùng C# `record`.
- Backend xuất đặc tả **OpenAPI 3.1** (`/openapi/v1.json`) kèm giao diện **Swagger UI / Scalar** để đội Frontend xem schema, thử trực tiếp endpoint và sinh TypeScript types/client tự động (`openapi-typescript`, `orval`, hoặc viết axios/fetch service).
- Backend cấu hình **CORS** theo danh sách origin (`Cors:AllowedOrigins`) cho phép Frontend ở `http://localhost:5173`/`3000` và domain deploy trên Vercel gọi API.
- Domain aggregate không chứa attribute JSON/HTTP; mapping giữa DTO ↔ Application Model ↔ Domain được viết tường minh tại `StudentSystem.Api/Mapping`.

## 4. Danh mục Endpoint đề xuất (MVP)

| Resource | Endpoint | Vai trò được phép | Mục đích |
|---|---|---|---|
| **Xác thực** | `POST /api/v1/auth/login`<br>`POST /api/v1/auth/refresh`<br>`POST /api/v1/auth/logout` | Public (login/refresh)<br>Authenticated (logout) | Đăng nhập JWT, làm mới phiên (rotation), thu hồi refresh token |
| **Người dùng** | `GET /api/v1/users/me`<br>`GET /api/v1/users`, `POST /api/v1/users`<br>`PATCH /api/v1/users/{id}/status` | Authenticated (`me`)<br>`SystemAdministrator` | Xem thông tin cá nhân; Admin tạo tài khoản, khóa/mở khóa tài khoản (thu hồi refresh token khi khóa) |
| **Kỳ thực tập** | `GET /api/v1/internship-periods`<br>`POST /api/v1/internship-periods`, `PUT /api/v1/internship-periods/{id}`<br>`POST /api/v1/internship-periods/{id}/open`<br>`POST /api/v1/internship-periods/{id}/extend-deadline`<br>`POST /api/v1/internship-periods/{id}/close`<br>`POST /api/v1/internship-periods/{id}/archive` | Authenticated (`GET`)<br>`InternshipCoordinator` (ghi/chuyển trạng thái) | Liệt kê, tạo/sửa (`Draft`), mở (`Open`), gia hạn hạn nộp (khi `Open`), đóng nhận hồ sơ (`Closed`), lưu trữ (`Archived`) |
| **Vị trí thực tập** | `GET /api/v1/opportunities`, `GET /api/v1/opportunities/{id}`<br>`POST /api/v1/opportunities`, `PUT /api/v1/opportunities/{id}`<br>`POST /api/v1/opportunities/{id}/publish`<br>`POST /api/v1/opportunities/{id}/close` | Authenticated (`GET`)<br>`InternshipCoordinator` (ghi/chuyển trạng thái) | Tìm kiếm/lọc/phân trang, tạo/sửa, công bố (`Published`), đóng (`Closed`) hoặc mở lại vị trí |
| **Hồ sơ ứng tuyển** | `GET /api/v1/applications`, `GET /api/v1/applications/{id}`<br>`POST /api/v1/applications`, `PUT /api/v1/applications/{id}`<br>`POST /api/v1/applications/{id}/submit`<br>`POST /api/v1/applications/{id}/withdraw`<br>`POST /api/v1/applications/{id}/start-review`<br>`POST /api/v1/applications/{id}/review` | `Student` (tạo/sửa nháp, nộp, rút, xem của mình)<br>`InternshipCoordinator` (xem tất cả, chuyển `UnderReview`, duyệt `Accepted`/`Rejected`) | Quy trình 2 bước `Draft` → `Submitted`, rút hồ sơ, chuyển đang xét, duyệt/từ chối (bắt buộc lý do khi `Rejected`) |
| **Đợt thực tập** | `GET /api/v1/placements`, `GET /api/v1/placements/{id}`<br>`POST /api/v1/placements/{id}/confirm`<br>`POST /api/v1/placements/{id}/cancel`<br>`PUT /api/v1/placements/{id}/supervisor`<br>`POST /api/v1/placements/{id}/start-evaluation`<br>`POST /api/v1/placements/{id}/complete` | `Student` (xem của mình, xác nhận/từ chối khi `PendingConfirmation`)<br>`InternshipCoordinator` (xem tất cả, gán người hướng dẫn, hủy, chuyển `AwaitingEvaluation`, chốt `Completed`) | Quản lý trọn vòng đời `PendingConfirmation` → `InProgress` → `AwaitingEvaluation` → `Completed` / `Cancelled` |
| **Nhật ký tiến độ** | `GET /api/v1/placements/{placementId}/progress-entries`<br>`POST /api/v1/placements/{placementId}/progress-entries`<br>`PUT /api/v1/placements/{placementId}/progress-entries/{entryId}`<br>`POST /api/v1/placements/{placementId}/progress-entries/{entryId}/feedback` | `Student` (tạo/sửa khi `InProgress` và chưa có phản hồi)<br>`InternshipCoordinator` *(và `CompanySupervisor` ở GĐ 2)* (xem, phản hồi) | Ghi nhận tiến độ và phản hồi theo `PlacementId` |
| **Phiếu đánh giá** | `GET /api/v1/placements/{placementId}/evaluation`<br>`PUT /api/v1/placements/{placementId}/evaluation` | `Student` (chỉ đọc sau khi chốt `Completed`)<br>`InternshipCoordinator` *(và `CompanySupervisor` ở GĐ 2)* (tạo/cập nhật khi `AwaitingEvaluation`) | Lưu phiếu đánh giá duy nhất cho `Placement` (server tự tính `TotalScore` và `Outcome`) |
| **Nhật ký nghiệp vụ** | `GET /api/v1/audit-logs` | `SystemAdministrator`, `InternshipCoordinator` | Tra cứu lịch sử thao tác theo `entityType`, `entityId`, `actorId`, khoảng thời gian (chỉ đọc) |

## 5. Ví dụ hợp đồng minh họa

### 5.1. Quy trình 2 bước: Tạo nháp và nộp hồ sơ ứng tuyển (Chốt cho MVP)

Luồng chuẩn tách 2 bước (khớp FR-04):
1. `POST /api/v1/applications` — tạo hồ sơ ở trạng thái `Draft` (trả về `201 Created`). Sinh viên có thể sửa nội dung nháp qua `PUT /api/v1/applications/{id}`.
2. `POST /api/v1/applications/{id}/submit` — xác thực lại điều kiện kỳ/vị trí/hạn nộp/giới hạn hồ sơ và chuyển sang `Submitted` (trả về `200 OK`).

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
  "submittedAtUtc": "2026-12-07T10:00:00Z"
}
```

### 5.2. Gửi phiếu đánh giá cuối kỳ (`PUT /api/v1/placements/{placementId}/evaluation`)

Client chỉ gửi điểm từng tiêu chí (`0.0`–`10.0`) và nhận xét; server tự tính `totalScore` và `outcome`:

```json
{
  "attitudeScore": 8.5,
  "technicalScore": 8.0,
  "reportingScore": 9.0,
  "comments": "Sinh viên có thái độ tốt, hoàn thành đúng tiến độ các đầu việc được giao."
}
```

Phản hồi minh họa (`200 OK` / `201 Created`):

```json
{
  "id": "evaluation-id",
  "placementId": "placement-id",
  "attitudeScore": 8.5,
  "technicalScore": 8.0,
  "reportingScore": 9.0,
  "totalScore": 8.35,
  "outcome": "Pass",
  "comments": "Sinh viên có thái độ tốt, hoàn thành đúng tiến độ các đầu việc được giao.",
  "evaluatedAtUtc": "2026-12-20T09:30:00Z"
}
```

### 5.3. Lỗi validation và xung đột trạng thái minh họa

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

Ví dụ `409 Conflict` khi chuyển trạng thái không hợp lệ hoặc hết chỉ tiêu do duyệt đồng thời:

```json
{
  "code": "opportunity_quota_exceeded",
  "message": "Vị trí thực tập đã hết chỉ tiêu tiếp nhận.",
  "traceId": "request-correlation-id"
}
```

Đây là ví dụ để thống nhất thiết kế; cần đồng bộ với format lỗi thực tế (ví dụ Problem Details) khi triển khai.

## 6. Tài liệu hóa

- Duy trì OpenAPI khớp với endpoint thực tế và ví dụ response.
- Mô tả quyền cần thiết, validation, trạng thái có thể thay đổi và lỗi thường gặp cho từng endpoint.
- Không đưa dữ liệu cá nhân thật hoặc token thật vào ví dụ.
- Chỉ công khai tài liệu API theo quyết định vận hành; tài liệu đầy đủ không đồng nghĩa endpoint phải public không kiểm soát.
