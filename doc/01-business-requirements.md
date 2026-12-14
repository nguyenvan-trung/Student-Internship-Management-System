# Đặc tả nghiệp vụ

**Trạng thái:** Bản chốt chi tiết cho phạm vi đồ án (MVP và định hướng Giai đoạn 2). Các quy tắc dưới đây là nguồn chuẩn để thiết kế cơ sở dữ liệu, xây dựng API, giao diện WPF và viết kịch bản kiểm thử.

## 1. Tổng quan hệ thống (Hệ thống là gì?)

**Hệ thống Quản lý Thực tập Sinh viên** là phần mềm hỗ trợ nhà trường tổ chức, vận hành và theo dõi toàn bộ vòng đời thực tập của sinh viên trên một nguồn dữ liệu thống nhất — từ lúc mở **Kỳ thực tập** và công bố **Vị trí thực tập**, tiếp nhận và xét duyệt **Hồ sơ ứng tuyển**, cho đến khi hình thành **Đợt thực tập**, ghi nhận **Nhật ký tiến độ**, lập **Phiếu đánh giá** và chốt kết quả cuối kỳ.

Hệ thống thay thế quy trình quản lý rời rạc bằng giấy tờ, bảng tính và trao đổi thủ công, giúp:
- **Sinh viên** chủ động tìm vị trí phù hợp, nộp và theo dõi trạng thái hồ sơ minh bạch, xác nhận nơi thực tập, cập nhật tiến độ và xem kết quả đúng hạn.
- **Cán bộ điều phối** kiểm soát tập trung thời hạn, chỉ tiêu, tiến độ xét duyệt, phân công hướng dẫn, tiếp nhận đánh giá và tổng hợp báo cáo toàn kỳ.
- **Người hướng dẫn** *(Giai đoạn 2)* theo dõi đúng danh sách sinh viên được phân công, phản hồi nhật ký kịp thời và gửi đánh giá theo biểu mẫu thống nhất.
- **Quản trị hệ thống** quản lý tài khoản, phân quyền và tra cứu nhật ký vận hành an toàn, có thể truy vết khi cần đối chiếu.

### 1.1. Các thành phần nghiệp vụ cốt lõi trong hệ thống

Toàn bộ dữ liệu và chức năng xoay quanh 7 khái niệm chính (thống nhất theo [GLOSSARY.md](../GLOSSARY.md)):

| Thành phần | Ánh xạ miền (Domain) | Ý nghĩa trong hệ thống |
|---|---|---|
| **Kỳ thực tập** | `InternshipPeriod` | Khoảng thời gian do nhà trường mở để tổ chức thực tập, quy định ngày bắt đầu, ngày kết thúc, hạn chót nộp hồ sơ và số hồ sơ tối đa mỗi sinh viên. |
| **Vị trí thực tập** | `InternshipOpportunity` | Một suất/vị trí cụ thể do doanh nghiệp hoặc nhà trường công bố trong một **Kỳ thực tập**, kèm mô tả công việc, yêu cầu và chỉ tiêu tiếp nhận (`Quota`). |
| **Hồ sơ ứng tuyển** | `Application` | Đề nghị đăng ký của một sinh viên cho một **Vị trí thực tập**, đi qua các **Trạng thái hồ sơ** rõ ràng từ lúc lưu nháp đến khi có kết quả xét duyệt. |
| **Đợt thực tập** | `Placement` | Quá trình thực tập chính thức của từng sinh viên sau khi **Hồ sơ ứng tuyển** được chấp nhận, gắn sinh viên với đơn vị tiếp nhận và **Người hướng dẫn**. |
| **Nhật ký tiến độ** | `ProgressEntry` | Các mục cập nhật định kỳ do sinh viên gửi trong **Đợt thực tập** để ghi nhận công việc, thời gian và minh chứng; **Cán bộ điều phối** / **Người hướng dẫn** có thể phản hồi trực tiếp. |
| **Phiếu đánh giá** | `Evaluation` | Biểu mẫu đánh giá cuối kỳ theo tiêu chí và thang điểm thống nhất do người có thẩm quyền gửi cho **Đợt thực tập** để tổng hợp kết quả. |
| **Nhật ký nghiệp vụ** | `AuditLog` | Lịch sử ghi nhận tự động, chỉ đọc (append-only) cho các thao tác quan trọng (ai thực hiện, khi nào, lý do) nhằm minh bạch hóa quy trình và xử lý tranh chấp. |

## 2. Đối tượng sử dụng và phân quyền chi tiết (Ai làm được gì?)

> **Quyết định phạm vi MVP về phân quyền:** Trong MVP, **Cán bộ điều phối** quản lý toàn bộ dữ liệu thực tập của hệ thống (chưa phân tách dữ liệu theo Khoa/Chương trình `DepartmentId`; phạm vi theo khoa là hạng mục mở rộng ở Giai đoạn 2). Vai trò **Người hướng dẫn** đăng nhập riêng cũng thuộc Giai đoạn 2 — ở MVP, **Cán bộ điều phối** trực tiếp phản hồi nhật ký tiến độ và nhập phiếu đánh giá tổng hợp thay cho doanh nghiệp.

| Vai trò | Phạm vi | Chức năng được phép thực hiện | Giới hạn / Không được phép | Mã FR liên quan |
|---|---|---|---|---|
| **Sinh viên** (`Student`) | MVP | - Đăng nhập, xem thông tin cá nhân, đăng xuất.<br>- Xem danh sách **Kỳ thực tập** đang mở; tìm kiếm, lọc và xem chi tiết **Vị trí thực tập** đang công bố.<br>- Tạo nháp, chỉnh sửa nháp, nộp, xem trạng thái/lịch sử phản hồi và rút **Hồ sơ ứng tuyển** của chính mình.<br>- Xác nhận hoặc từ chối **Đợt thực tập** khi hồ sơ được chấp nhận.<br>- Tạo/cập nhật **Nhật ký tiến độ** trong đợt thực tập đang diễn ra của mình.<br>- Xem phản hồi nhật ký và xem **Phiếu đánh giá**/kết quả cuối kỳ sau khi được chốt. | - Không xem hoặc sửa hồ sơ, đợt thực tập, nhật ký, kết quả của sinh viên khác.<br>- Không tạo/sửa kỳ, vị trí thực tập; không tự duyệt hồ sơ hay tự điền/sửa phiếu đánh giá.<br>- Không sửa hồ sơ sau khi đã nộp (`Submitted` trở đi).<br>- Không nộp hồ sơ khi kỳ đã đóng, quá hạn, vị trí đã đóng hoặc vượt giới hạn hồ sơ. | FR-01, FR-03, FR-04, FR-06, FR-07, FR-08 |
| **Cán bộ điều phối** (`InternshipCoordinator`) | MVP | - Tạo, chỉnh sửa, mở, đóng và lưu trữ **Kỳ thực tập**; gia hạn thời hạn nộp hồ sơ khi kỳ còn mở (có ghi nhật ký).<br>- Tạo, cập nhật, công bố hoặc đóng nhận hồ sơ cho **Vị trí thực tập** và quản lý chỉ tiêu.<br>- Xem danh sách **Hồ sơ ứng tuyển**, chuyển đang xét, chấp nhận hoặc từ chối (bắt buộc kèm lý do).<br>- Quản lý **Đợt thực tập**: gán thông tin người hướng dẫn, hủy đợt thực tập khi có lý do, chuyển sang giai đoạn chờ đánh giá.<br>- Theo dõi và phản hồi **Nhật ký tiến độ** của sinh viên.<br>- Nhập **Phiếu đánh giá** (ở MVP) và xác nhận chốt hoàn tất kết quả cuối kỳ.<br>- Xem báo cáo thống kê và tra cứu **Nhật ký nghiệp vụ** thuộc nghiệp vụ thực tập. | - Không sửa hoặc xóa **Nhật ký nghiệp vụ**.<br>- Không duyệt vượt quá chỉ tiêu còn lại của vị trí thực tập; không từ chối hồ sơ hoặc hủy đợt thực tập mà thiếu lý do.<br>- Không sửa kết quả sau khi đợt thực tập đã chốt `Completed`.<br>- Không quản lý tài khoản người dùng (thuộc Quản trị hệ thống). | FR-01, FR-02, FR-03, FR-05, FR-06, FR-07, FR-08, FR-09, FR-10 |
| **Quản trị hệ thống** (`SystemAdministrator`) | MVP | - Tạo mới, cập nhật vai trò, khóa hoặc mở khóa tài khoản người dùng.<br>- Quản lý cấu hình vận hành chung của hệ thống.<br>- Tra cứu toàn bộ **Nhật ký nghiệp vụ** để hỗ trợ xử lý sự cố/tranh chấp. | - Không trực tiếp duyệt hồ sơ, sửa nhật ký tiến độ hay sửa điểm đánh giá của sinh viên.<br>- Không xóa hay sửa đổi bản ghi **Nhật ký nghiệp vụ**. | FR-01, FR-09, FR-10 |
| **Người hướng dẫn** (`CompanySupervisor`) | Giai đoạn 2 | - Đăng nhập và xem danh sách sinh viên / **Đợt thực tập** được phân công.<br>- Đọc và phản hồi **Nhật ký tiến độ** của sinh viên được phân công.<br>- Điền và gửi **Phiếu đánh giá** cuối kỳ theo tiêu chí đã thống nhất. | - Chỉ xem và thao tác trên sinh viên/đợt thực tập được phân công.<br>- Không quản lý **Kỳ thực tập**, không duyệt hồ sơ đại trà, không tự ý sửa đánh giá sau khi cán bộ điều phối đã chốt `Completed`. | FR-01, FR-06, FR-07, FR-08 |

## 3. Quy trình nghiệp vụ chuẩn (End-to-End)

1. **Chuẩn bị kỳ & vị trí:** Cán bộ điều phối tạo **Kỳ thực tập** (`Draft`), khai báo các **Vị trí thực tập** (`Draft`) thuộc kỳ đó, sau đó mở kỳ (`Open`) và công bố các vị trí (`Published`).
2. **Ứng tuyển (2 bước):** Sinh viên tìm kiếm **Vị trí thực tập** đang `Published` trong kỳ đang `Open`, tạo **Hồ sơ ứng tuyển** ở trạng thái nháp (`Draft`), chỉnh sửa thông tin, rồi chính thức nộp (`Submitted`) trước hạn `ApplicationDeadline`.
3. **Xét duyệt hồ sơ:** Cán bộ điều phối tiếp nhận hồ sơ (`Submitted` → `UnderReview`), sau đó đưa ra quyết định:
   - **Từ chối (`Rejected`):** Bắt buộc ghi lý do phản hồi.
   - **Chấp nhận (`Accepted`):** Hệ thống kiểm tra còn chỉ tiêu (`AcceptedCount < Quota`), tăng `AcceptedCount + 1` (chống race condition) và tự động khởi tạo một **Đợt thực tập** (`Placement`) ở trạng thái `PendingConfirmation`.
4. **Xác nhận đợt thực tập:** Sinh viên xem đề nghị thực tập và thực hiện một trong hai hành động:
   - **Xác nhận (`PendingConfirmation` → `InProgress`):** Chính thức bắt đầu đợt thực tập. Hệ thống tự động rút (`Withdrawn`) các hồ sơ khác của sinh viên đang ở `Draft`/`Submitted`/`UnderReview` trong cùng kỳ và hủy (`Cancelled`) các `Placement` khác đang ở `PendingConfirmation` trong cùng kỳ (kèm hoàn trả chỉ tiêu cho các vị trí đó).
   - **Từ chối đề nghị (`PendingConfirmation` → `Cancelled`):** Bắt buộc ghi lý do; hệ thống hoàn trả chỉ tiêu (`AcceptedCount - 1`) cho vị trí tương ứng.
5. **Theo dõi tiến độ:** Cán bộ điều phối gán người hướng dẫn phụ trách. Trong suốt thời gian `InProgress`, sinh viên ghi nhận các mục **Nhật ký tiến độ** định kỳ; Cán bộ điều phối (hoặc Người hướng dẫn ở Giai đoạn 2) xem và ghi nhận xét phản hồi.
6. **Chuyển giai đoạn đánh giá & chấm điểm:** Khi kết thúc thời gian thực tập, Cán bộ điều phối chuyển `Placement` từ `InProgress` → `AwaitingEvaluation`. Người có thẩm quyền lập **Phiếu đánh giá** theo bộ tiêu chí chuẩn (server tự tính điểm tổng và kết quả Đạt/Không đạt).
7. **Chốt kết quả & đóng kỳ:** Cán bộ điều phối xác nhận chốt hoàn tất (`AwaitingEvaluation` → `Completed`), khóa chỉnh sửa nhật ký và phiếu đánh giá; sinh viên xem được kết quả cuối cùng. Sau khi toàn bộ đợt thực tập trong kỳ đã kết thúc (`Completed`/`Cancelled`), Cán bộ điều phối có thể chuyển kỳ sang `Archived`.

## 4. Vòng đời trạng thái chi tiết (State Machines)

Hệ thống chuẩn hóa **4 máy trạng thái độc lập** tương ứng 4 aggregate chính. Mọi chuyển đổi ngoài bảng dưới đây đều **không hợp lệ** và phải trả lỗi `409 Conflict` (hoặc `400 Bad Request` nếu thiếu dữ liệu bắt buộc như lý do).

### 4.1. Trạng thái Kỳ thực tập (`InternshipPeriodStatus`)

```text
Draft ──▶ Open ──▶ Closed ──▶ Archived
```

| Từ trạng thái | Sang trạng thái | Tác nhân | Điều kiện & Hệ quả nghiệp vụ |
|---|---|---|---|
| *(Mới)* | `Draft` | Cán bộ điều phối | Yêu cầu `StartDate < EndDate`, `ApplicationDeadline <= EndDate`, `MaxApplicationsPerStudent >= 1` (mặc định `3`). |
| `Draft` | `Open` | Cán bộ điều phối | Mở tiếp nhận đăng ký. Chỉ kỳ ở trạng thái `Open` mới cho phép công bố vị trí và nộp hồ sơ. |
| `Open` | `Closed` | Cán bộ điều phối | Đóng tiếp nhận hồ sơ mới và tự động đóng nhận hồ sơ cho các vị trí đang `Published` thuộc kỳ. **Không** khóa cập nhật nhật ký hay đánh giá của các `Placement` đã hình thành. |
| `Closed` | `Archived` | Cán bộ điều phối | Chỉ được lưu trữ khi không còn `Application` ở `Submitted`/`UnderReview` và không còn `Placement` ở `PendingConfirmation`/`InProgress`/`AwaitingEvaluation`. Toàn bộ dữ liệu kỳ chuyển sang chỉ đọc. |

### 4.2. Trạng thái Vị trí thực tập (`InternshipOpportunityStatus`)

```text
Draft ──▶ Published ──▶ Closed
              ▲            │
              └────────────┘ (Mở lại khi kỳ còn Open, chưa quá hạn và AcceptedCount < Quota)
```

| Từ trạng thái | Sang trạng thái | Tác nhân | Điều kiện & Hệ quả nghiệp vụ |
|---|---|---|---|
| *(Mới)* | `Draft` | Cán bộ điều phối | Thuộc kỳ hợp lệ (`Draft` hoặc `Open`), `Quota > 0`, `AcceptedCount = 0`. |
| `Draft` | `Published` | Cán bộ điều phối | Kỳ thực tập phải đang `Open` và chưa quá `ApplicationDeadline`. |
| `Published` | `Closed` | Cán bộ điều phối / Hệ thống | Chuyển khi cán bộ đóng thủ công, khi kỳ chuyển `Closed`, hoặc tự động khi `AcceptedCount == Quota`. Không cho tạo/nộp hồ sơ mới; các hồ sơ `Draft` không thể nộp; các hồ sơ `Submitted`/`UnderReview` vẫn được xử lý từ chối (hoặc duyệt nếu vẫn còn chỉ tiêu). |
| `Closed` | `Published` | Cán bộ điều phối | Chỉ cho phép mở lại nếu kỳ vẫn `Open`, chưa quá `ApplicationDeadline` và `AcceptedCount < Quota` (ví dụ sau khi có sinh viên hủy ở `PendingConfirmation` hoặc tăng `Quota`). |

### 4.3. Trạng thái Hồ sơ ứng tuyển (`ApplicationStatus`)

```text
Draft ──▶ Submitted ──▶ UnderReview ──▶ Accepted (khởi tạo Placement ở PendingConfirmation)
  │           │              │
  │           │              └──▶ Rejected (bắt buộc lý do)
  └──▶ Withdrawn ◀───────────┘
```

| Từ trạng thái | Sang trạng thái | Tác nhân | Điều kiện & Hệ quả nghiệp vụ |
|---|---|---|---|
| *(Mới)* | `Draft` | Sinh viên | Kỳ đang `Open`, chưa quá `ApplicationDeadline`, vị trí đang `Published`, sinh viên chưa có `Placement` đang hoạt động (`InProgress`/`AwaitingEvaluation`/`Completed`) trong kỳ, chưa có hồ sơ hiệu lực ở cùng vị trí và chưa vượt `MaxApplicationsPerStudent`. |
| `Draft` | `Submitted` | Sinh viên | Kiểm tra lại toàn bộ điều kiện hợp lệ của kỳ/vị trí/hạn nộp/giới hạn số hồ sơ và thông tin bắt buộc. Sau khi nộp, không được chỉnh sửa nội dung hồ sơ. |
| `Draft` / `Submitted` / `UnderReview` | `Withdrawn` | Sinh viên / Hệ thống | Sinh viên tự rút (tùy chọn lý do), hoặc hệ thống tự rút khi sinh viên xác nhận một `Placement` khác trong cùng kỳ. |
| `Submitted` | `UnderReview` | Cán bộ điều phối | Đánh dấu hồ sơ đang được xem xét. |
| `Submitted` / `UnderReview` | `Accepted` | Cán bộ điều phối | Kiểm tra sinh viên chưa có `Placement` ở trạng thái `InProgress`/`AwaitingEvaluation`/`Completed` trong kỳ, và vị trí còn chỉ tiêu (`AcceptedCount < Quota`). Trong cùng transaction: cập nhật `Accepted`, tăng `AcceptedCount + 1`, tạo `Placement` ở trạng thái `PendingConfirmation`, ghi `AuditLog`. |
| `Submitted` / `UnderReview` | `Rejected` | Cán bộ điều phối | **Bắt buộc có lý do** (`Reason` không rỗng). Ghi `AuditLog`. |

### 4.4. Trạng thái Đợt thực tập (`PlacementStatus`)

```text
PendingConfirmation ──▶ InProgress ──▶ AwaitingEvaluation ──▶ Completed
         │                  │                   │
         └──────────────────┴───────────────────┴──▶ Cancelled (bắt buộc lý do)
```

| Từ trạng thái | Sang trạng thái | Tác nhân | Điều kiện & Hệ quả nghiệp vụ |
|---|---|---|---|
| *(Khởi tạo từ `Accepted`)* | `PendingConfirmation` | Hệ thống | Tự động tạo ngay khi hồ sơ được duyệt `Accepted`. |
| `PendingConfirmation` | `InProgress` | Sinh viên | Sinh viên xác nhận nơi thực tập. Hệ thống tự động rút (`Withdrawn`) các `Application` khác đang hiệu lực và hủy (`Cancelled`) các `Placement` khác đang `PendingConfirmation` của sinh viên trong cùng kỳ (kèm hoàn trả chỉ tiêu của các vị trí bị hủy). |
| `PendingConfirmation` | `Cancelled` | Sinh viên / Cán bộ điều phối / Hệ thống | Bắt buộc có lý do. **Hoàn trả chỉ tiêu (`AcceptedCount - 1`)** cho vị trí thực tập tương ứng trong cùng transaction. Ghi `AuditLog`. |
| `InProgress` | `AwaitingEvaluation` | Cán bộ điều phối | Chuyển sang giai đoạn đánh giá cuối kỳ. Sau khi chuyển, sinh viên không thêm mới nhật ký tiến độ. |
| `InProgress` / `AwaitingEvaluation` | `Cancelled` | Cán bộ điều phối | Hủy giữa chừng (ví dụ sinh viên bỏ thực tập), **bắt buộc có lý do**. **Không** hoàn trả `AcceptedCount` vì đợt thực tập đã chính thức diễn ra. Ghi `AuditLog`. |
| `AwaitingEvaluation` | `Completed` | Cán bộ điều phối | Yêu cầu đã có **Phiếu đánh giá** (`Evaluation`) hợp lệ cho `Placement`. Sau khi `Completed`, toàn bộ `ProgressEntry` và `Evaluation` bị khóa chỉ đọc. Ghi `AuditLog`. |

## 5. Bảng mô tả chi tiết yêu cầu chức năng (SRS)

| Mã | Tên chức năng | Tác nhân chính | Mô tả chi tiết nghiệp vụ | Điều kiện & Ràng buộc |
|---|---|---|---|---|
| **FR-01** | **Tài khoản và phân quyền** | Tất cả người dùng, Quản trị hệ thống | Cho phép đăng nhập bằng email/mật khẩu, duy trì phiên bằng JWT + Refresh Token, tự làm mới phiên và đăng xuất thu hồi token. Quản trị hệ thống tạo mới, cập nhật vai trò, khóa hoặc mở khóa tài khoản. Trong MVP, hệ thống có sẵn tài khoản demo được seed để kiểm thử và demo. | Tài khoản bị khóa (`IsActive = false`) không thể đăng nhập, không thể làm mới phiên và bị thu hồi ngay các refresh token hiện có. Mọi kiểm tra quyền thực hiện ở phía API. |
| **FR-02** | **Quản lý kỳ thực tập** | Cán bộ điều phối | Tạo mới (`Draft`), chỉnh sửa thông tin, mở đăng ký (`Open`), gia hạn `ApplicationDeadline` (khi kỳ còn `Open`), đóng nhận hồ sơ (`Closed`) và lưu trữ (`Archived`). | `StartDate < EndDate`; `ApplicationDeadline <= EndDate`; `MaxApplicationsPerStudent >= 1`. Không hỗ trợ nộp quá hạn ngoại lệ ở MVP — muốn mở thêm thời gian phải gia hạn `ApplicationDeadline` của kỳ (ghi `AuditLog`). |
| **FR-03** | **Quản lý và tra cứu vị trí thực tập** | Cán bộ điều phối, Sinh viên | Cán bộ điều phối tạo, sửa, công bố (`Published`), đóng (`Closed`) hoặc mở lại vị trí thực tập thuộc một kỳ cụ thể. Sinh viên tìm kiếm theo từ khóa, lọc theo kỳ/địa điểm/lĩnh vực/trạng thái còn nhận, sắp xếp và xem chi tiết. | `Quota > 0`; không được giảm `Quota` xuống thấp hơn `AcceptedCount` hiện tại. Sinh viên chỉ thấy các vị trí đã `Published` (hoặc vị trí mình đã nộp hồ sơ). Danh sách hỗ trợ phân trang. |
| **FR-04** | **Hồ sơ ứng tuyển** | Sinh viên | Sinh viên tạo hồ sơ ở trạng thái `Draft`, chỉnh sửa nội dung giới thiệu (`CoverLetter`), rà soát rồi bấm nộp (`Submitted`). Sau khi nộp, sinh viên theo dõi trạng thái, lịch sử phản hồi và có thể rút hồ sơ (`Withdrawn`) khi chưa có quyết định cuối cùng. | Chỉ nộp khi kỳ `Open`, vị trí `Published` và trước `ApplicationDeadline`. Không nộp trùng vị trí khi đang có hồ sơ ở `Draft`/`Submitted`/`UnderReview`/`Accepted`. Cho phép nộp lại nếu hồ sơ cũ đã `Rejected` hoặc `Withdrawn`. Tối đa `MaxApplicationsPerStudent` hồ sơ đang hiệu lực (`Draft`/`Submitted`/`UnderReview`) trong 1 kỳ. |
| **FR-05** | **Phê duyệt hồ sơ và khởi tạo đợt thực tập** | Cán bộ điều phối | Xem danh sách hồ sơ theo kỳ/vị trí/trạng thái, chuyển `UnderReview`, duyệt `Accepted` hoặc từ chối `Rejected` kèm lý do. Khi `Accepted`, tự động tạo `Placement` ở `PendingConfirmation` và cập nhật chỉ tiêu. | Từ chối bắt buộc có lý do. Chống vượt `Quota` khi nhiều người duyệt đồng thời (trả `409 Conflict` nếu xung đột). Không thể duyệt `Accepted` nếu sinh viên đã có `Placement` ở `InProgress`/`AwaitingEvaluation`/`Completed` trong cùng kỳ. |
| **FR-06** | **Xác nhận đợt thực tập và nhật ký tiến độ** | Sinh viên, Cán bộ điều phối, Người hướng dẫn *(GĐ 2)* | Sinh viên xác nhận (`InProgress`) hoặc từ chối (`Cancelled`) đợt thực tập khi ở `PendingConfirmation`. Cán bộ điều phối phân công người hướng dẫn (lưu tên/thông tin liên hệ ở MVP hoặc `SupervisorId` ở GĐ 2). Trong `InProgress`, sinh viên tạo/sửa `ProgressEntry` (ngày, nội dung công việc, số giờ); Cán bộ điều phối/Người hướng dẫn xem và ghi nhận xét phản hồi. | Sinh viên chỉ xem/sửa nhật ký thuộc `Placement` của chính mình và chỉ khi `Placement` đang `InProgress`. Không cho sửa nhật ký đã có phản hồi hoặc khi `Placement` đã chuyển sang `AwaitingEvaluation`/`Completed`/`Cancelled`. |
| **FR-07** | **Đánh giá cuối kỳ và chốt kết quả** | Cán bộ điều phối, Người hướng dẫn *(GĐ 2)*, Sinh viên | Cán bộ điều phối chuyển `Placement` sang `AwaitingEvaluation`. Người có thẩm quyền điền 1 **Phiếu đánh giá** gồm 3 tiêu chí chuẩn (thang `0.0–10.0`) và nhận xét tổng kết. Server tự tính `TotalScore` và `Outcome` (`Pass`/`Fail`). Sau đó Cán bộ điều phối chốt hoàn tất (`Completed`) để sinh viên xem kết quả cuối kỳ. | Chỉ cho phép tạo/cập nhật phiếu đánh giá khi `Placement` đang ở `AwaitingEvaluation`. Mỗi `Placement` có duy nhất 1 `Evaluation` ở MVP. Không cho chuyển `Completed` nếu chưa có `Evaluation`. Sau khi `Completed`, khóa chỉnh sửa vĩnh viễn. |
| **FR-08** | **Thông báo nghiệp vụ** *(Giai đoạn 2)* | Tất cả người dùng | Tự động tạo thông báo khi mở kỳ mới, sắp hết hạn nộp, hồ sơ đổi trạng thái, có phản hồi nhật ký hoặc có kết quả đánh giá; hỗ trợ đánh dấu đã đọc. | Chỉ gửi đúng đối tượng sở hữu/liên quan; không lộ dữ liệu người khác. |
| **FR-09** | **Báo cáo và thống kê** *(Giai đoạn 2)* | Cán bộ điều phối, Quản trị hệ thống | Lọc và tổng hợp số liệu theo kỳ, trạng thái hồ sơ, trạng thái đợt thực tập, doanh nghiệp và tỷ lệ đạt/không đạt. | Phản ánh đúng dữ liệu hiện hành; không chứa thông tin nhạy cảm ngoài phạm vi báo cáo. |
| **FR-10** | **Nhật ký nghiệp vụ và truy vết** | Hệ thống, Quản trị hệ thống, Cán bộ điều phối | Tự động ghi nhận các thao tác quan trọng: mở/đóng/gia hạn/lưu trữ kỳ, nộp/rút/duyệt/từ chối hồ sơ, xác nhận/hủy/chuyển đánh giá/chốt hoàn tất đợt thực tập, tạo/cập nhật phiếu đánh giá, khóa/mở khóa tài khoản. Lưu rõ `ActorId`, `EntityType`, `EntityId`, `Action`, `Reason`, `CreatedAtUtc`. | Chỉ đọc (append-only); không có API sửa hay xóa `AuditLog`. |

## 6. Quy tắc tính điểm và tiêu chí Phiếu đánh giá (MVP)

Để đảm bảo tính nhất quán khi code và kiểm thử `Evaluation`:

| Mã tiêu chí | Tên tiêu chí | Thang điểm | Trọng số |
|---|---|---|---|
| `ATTITUDE` | Thái độ, kỷ luật và tác phong làm việc | `0.0` – `10.0` | `30%` |
| `TECHNICAL` | Năng lực chuyên môn và mức độ hoàn thành công việc | `0.0` – `10.0` | `50%` |
| `REPORTING` | Chất lượng nhật ký tiến độ và báo cáo | `0.0` – `10.0` | `20%` |

- **Công thức tính `TotalScore` (tính ở phía server):**
  $$\text{TotalScore} = \text{round}(0.3 \times \text{Attitude} + 0.5 \times \text{Technical} + 0.2 \times \text{Reporting},\ 2)$$
- **Kết quả (`Outcome`):** `Pass` nếu $\text{TotalScore} \ge 5.0$, ngược lại `Fail`.
- **Ràng buộc:** Mỗi điểm thành phần phải nằm trong đoạn `[0.0, 10.0]`; nhận xét tổng kết (`Comments`) bắt buộc không rỗng (tối thiểu 10 ký tự). Server từ chối mọi trường `TotalScore`/`Outcome` do client tự gửi lên.

## 7. Tổng hợp quy tắc nghiệp vụ cốt lõi (Business Rules)

- **BR-01 (Thời hạn & múi giờ):** Mọi mốc thời gian lưu UTC (`timestamptz`) ở server và trả về chuẩn ISO 8601 (`Z`) để Frontend Web tự định dạng theo múi giờ người dùng. Kiểm tra quá hạn dùng `IClock.UtcNow > period.ApplicationDeadlineUtc`.
- **BR-02 (Nộp hồ sơ hợp lệ):** Chỉ được tạo nháp/nộp hồ sơ khi `period.Status == Open`, `opportunity.Status == Published` và chưa quá `ApplicationDeadlineUtc`.
- **BR-03 (Chống trùng & giới hạn hồ sơ):** Một sinh viên không được có quá 1 hồ sơ ở nhóm trạng thái hiệu lực (`Draft`, `Submitted`, `UnderReview`, `Accepted`) cho cùng một `OpportunityId`, và không quá `period.MaxApplicationsPerStudent` hồ sơ ở nhóm (`Draft`, `Submitted`, `UnderReview`) trong cùng một kỳ. Hồ sơ cũ đã `Rejected` hoặc `Withdrawn` không chặn sinh viên nộp lại.
- **BR-04 (Duy nhất 1 đợt thực tập hoạt động mỗi kỳ):** Trong cùng một `InternshipPeriod`, mỗi sinh viên chỉ được có tối đa 1 `Placement` ở trạng thái hoạt động (`InProgress`, `AwaitingEvaluation`, `Completed`). Khi sinh viên xác nhận 1 `Placement` (`PendingConfirmation` → `InProgress`), hệ thống tự động rút toàn bộ hồ sơ còn chờ và hủy toàn bộ `Placement` đang `PendingConfirmation` khác của sinh viên đó trong cùng kỳ.
- **BR-05 (Bảo toàn chỉ tiêu):** `0 <= AcceptedCount <= Quota` luôn đúng. Duyệt `Accepted` tăng `AcceptedCount + 1` (dùng optimistic concurrency để chống race condition). Hủy `Placement` từ `PendingConfirmation` hoàn trả `AcceptedCount - 1`; hủy từ `InProgress`/`AwaitingEvaluation` không hoàn trả chỉ tiêu.
- **BR-06 (Lý do bắt buộc):** Thao tác `Rejected` (hồ sơ) và `Cancelled` (đợt thực tập) bắt buộc kèm `Reason` không rỗng.
- **BR-07 (Quyền sở hữu & chống IDOR):** Sinh viên chỉ truy cập được `Application`, `Placement`, `ProgressEntry`, `Evaluation` có `StudentId == CurrentUser.UserId`.
- **BR-08 (Bất biến sau chốt):** Sau khi `Placement` đạt `Completed` hoặc `Cancelled`, cấm sửa/xóa `ProgressEntry` và `Evaluation`. Sau khi `InternshipPeriod` đạt `Archived`, cấm mọi thay đổi dữ liệu trong kỳ.
- **BR-09 (Truy vết):** Mọi thay đổi trạng thái nghiệp vụ, gia hạn kỳ và khóa/mở khóa tài khoản phải sinh bản ghi `AuditLog` trong cùng transaction.

## 8. Yêu cầu phi chức năng

- **Ứng dụng Web hiện đại (tách Frontend/Backend):** Backend xây dựng bằng **ASP.NET Core Web API** theo Clean Architecture + DDD, cung cấp RESTful API và tài liệu OpenAPI/Swagger để Frontend (React/Vue/Next.js) tích hợp độc lập.
- Xác thực và phân quyền thực thi hoàn toàn ở phía Backend API; cấu hình CORS chặt chẽ chỉ cho phép các domain Frontend được cấp phép (ví dụ localhost khi dev và domain Vercel khi deploy).
- API trả lỗi nhất quán theo chuẩn `ProblemDetails` / format thống nhất (`code`, `message`, `traceId`, `errors`), không lộ stack trace hay mật khẩu/token trong log.
- Dữ liệu lưu trên PostgreSQL (hỗ trợ Neon PostgreSQL cho môi trường cloud chi phí tối ưu), có sao lưu/khôi phục trước khi dùng với dữ liệu thật; tệp tải lên *(Giai đoạn 2)* giới hạn định dạng/kích thước.
- Hiệu năng cơ bản cho đồ án/triển khai thực tế: mọi danh sách đều hỗ trợ phân trang, lọc, sắp xếp; truy vấn đọc dùng `AsNoTracking()` để tối ưu bộ nhớ và tốc độ phản hồi.

## 9. Tiêu chí chấp nhận cấp hệ thống

- Mỗi vai trò chỉ truy cập được dữ liệu và thao tác đúng phạm vi đã cấp (kiểm chứng bằng integration test cho `401`/`403`).
- Toàn bộ 4 máy trạng thái (`InternshipPeriodStatus`, `InternshipOpportunityStatus`, `ApplicationStatus`, `PlacementStatus`) chặn đúng mọi chuyển đổi trái phép (`409 Conflict`).
- Chạy đồng thời nhiều yêu cầu duyệt hồ sơ vào vị trí còn 1 chỉ tiêu chỉ cho phép đúng 1 yêu cầu thành công, các yêu cầu còn lại trả `409 Conflict` và `AcceptedCount` không vượt `Quota`.
- Xác nhận 1 `Placement` tự động rút các hồ sơ chờ và hủy các `Placement` đang chờ xác nhận khác cùng kỳ, đồng thời hoàn trả đúng chỉ tiêu.
- Tính điểm `Evaluation` hoàn toàn phía server; khóa sửa sau khi `Completed`.
- Toàn bộ thao tác quan trọng được truy vết đầy đủ trong `AuditLog`.

## 10. Mô hình miền ban đầu (DDD)

Ngôn ngữ nghiệp vụ thống nhất tại [GLOSSARY.md](../GLOSSARY.md):

- `InternshipPeriod` (Aggregate Root): quản lý thời gian, hạn nộp, `MaxApplicationsPerStudent` và trạng thái `Draft`/`Open`/`Closed`/`Archived`.
- `InternshipOpportunity` (Aggregate Root): thuộc 1 kỳ (tham chiếu `PeriodId`), quản lý mô tả, `Quota`, `AcceptedCount` và trạng thái `Draft`/`Published`/`Closed`.
- `Application` (Aggregate Root): thuộc 1 sinh viên và 1 vị trí, tự bảo vệ các chuyển trạng thái hợp lệ và lý do từ chối.
- `Placement` (Aggregate Root): khởi tạo từ 1 `Application` đã `Accepted`, quản lý vòng đời `PendingConfirmation` → `InProgress` → `AwaitingEvaluation` → `Completed` / `Cancelled` và thông tin phân công hướng dẫn.
- `ProgressEntry` & `Evaluation` (Aggregate độc lập tham chiếu `PlacementId`): tách khỏi `Placement` để tránh aggregate lớn; `Evaluation` chứa các value object `EvaluationCriterionScore` và logic tính `TotalScore`/`Outcome`.

Quy tắc nội tại của từng aggregate nằm trong Domain model; quy tắc liên aggregate (như kiểm tra kỳ mở khi nộp hồ sơ, tự rút hồ sơ khác khi xác nhận đợt thực tập, cập nhật `AcceptedCount` khi duyệt/hủy) được điều phối trong Application use case trong cùng transaction và bảo vệ bằng database constraint/concurrency token.

## 11. Phân kỳ phạm vi (MVP vs. Giai đoạn 2)

- **Giai đoạn 1 (MVP — phạm vi ưu tiên hoàn thiện và kiểm thử đầy đủ):**
  - FR-01: Đăng nhập JWT + Refresh Token, seed tài khoản demo, và API cơ bản cho `SystemAdministrator` tạo/khóa/mở khóa tài khoản.
  - FR-02: Quản lý vòng đời `InternshipPeriod` (`Draft`/`Open`/`Closed`/`Archived`, gia hạn hạn nộp).
  - FR-03: Quản lý và tìm kiếm/phân trang `InternshipOpportunity` (`Draft`/`Published`/`Closed`, quản lý `Quota`).
  - FR-04: Quy trình 2 bước tạo nháp → sửa nháp → nộp → rút `Application`.
  - FR-05: Xét duyệt `UnderReview` → `Accepted`/`Rejected` (chống vượt chỉ tiêu đồng thời) và tự khởi tạo `Placement`.
  - FR-06: Xác nhận/từ chối `Placement` (tự động rút hồ sơ khác & hoàn chỉ tiêu) và `ProgressEntry` dạng văn bản + phản hồi của Cán bộ điều phối.
  - FR-07: Chuyển `AwaitingEvaluation`, lập 1 `Evaluation` (3 tiêu chí chuẩn, server tính điểm) và chốt `Completed`.
  - FR-10: Tự động ghi `AuditLog` chỉ đọc và tra cứu lịch sử.
- **Giai đoạn 2 (Mở rộng khi đủ thời gian):**
  - Tài khoản đăng nhập riêng cho `CompanySupervisor` (Người hướng dẫn doanh nghiệp).
  - Phân quyền dữ liệu theo Khoa/Chương trình (`DepartmentId`).
  - Đính kèm tệp CV / minh chứng qua Azure Blob Storage.
  - FR-08 (Thông báo nghiệp vụ tự động) và FR-09 (Báo cáo thống kê nâng cao).

## 12. Đặc tả Use Case chi tiết (Use Case Specification)

Bảng tóm tắt các Use Case cốt lõi của hệ thống (MVP), dùng trực tiếp để thiết kế sơ đồ ở [08-system-diagrams.md](08-system-diagrams.md) và viết test tích hợp:

### UC-01: Đăng nhập, làm mới phiên và khóa tài khoản
- **Tác nhân chính:** Tất cả người dùng (`Student`, `InternshipCoordinator`, `SystemAdministrator`).
- **Tiền điều kiện:** Tài khoản tồn tại trong hệ thống với `IsActive = true`.
- **Luồng chính:**
  1. Người dùng gửi `email` và `password` tới `POST /api/v1/auth/login`.
  2. Hệ thống tìm user theo `email`, kiểm tra `IsActive == true` và xác minh `PasswordHash`.
  3. Hệ thống sinh `AccessToken` (JWT, hạn 15–30 phút) và `RefreshToken` (hạn 7 ngày), lưu hash của `RefreshToken` vào bảng `RefreshTokens`.
  4. Trả về `200 OK` kèm cặp token và thông tin cơ bản của user.
- **Luồng phụ / Ngoại lệ:**
  - *E1 (Sai thông tin):* Email không tồn tại hoặc sai mật khẩu → trả `401 Unauthorized` (thông điệp chung, không tiết lộ email có tồn tại hay không).
  - *E2 (Tài khoản bị khóa):* `IsActive == false` → trả `403 Forbidden` (hoặc `401` kèm mã lỗi `account_disabled`).
  - *A1 (Làm mới phiên):* Gửi `RefreshToken` tới `POST /api/v1/auth/refresh` → kiểm tra chưa hết hạn, chưa bị revoke, user còn `IsActive` → revoke token cũ (rotation), phát hành cặp token mới.
  - *A2 (Admin khóa tài khoản):* `SystemAdministrator` gọi `PATCH /api/v1/users/{id}/status` đặt `IsActive = false` → thu hồi toàn bộ `RefreshTokens` đang hiệu lực của user và ghi `AuditLog`.
- **Hậu điều kiện:** Phiên làm việc hợp lệ được cấp hoặc thu hồi hoàn toàn.

### UC-02: Quản lý vòng đời Kỳ thực tập
- **Tác nhân chính:** `InternshipCoordinator`.
- **Tiền điều kiện:** Đã đăng nhập với vai trò `InternshipCoordinator`.
- **Luồng chính:**
  1. Cán bộ tạo kỳ mới (`POST /api/v1/internship-periods`) ở trạng thái `Draft` với `StartDateUtc < EndDateUtc`, `ApplicationDeadlineUtc <= EndDateUtc`, `MaxApplicationsPerStudent >= 1`.
  2. Cán bộ mở kỳ (`POST /api/v1/internship-periods/{id}/open`) → `Open`, ghi `AuditLog`.
  3. Khi hết thời gian nhận hồ sơ, cán bộ đóng kỳ (`POST /api/v1/internship-periods/{id}/close`) → `Closed`, tự động đóng nhận hồ sơ các vị trí đang `Published` của kỳ, ghi `AuditLog`.
  4. Khi toàn bộ `Application` và `Placement` đã kết thúc, cán bộ lưu trữ kỳ (`POST /api/v1/internship-periods/{id}/archive`) → `Archived`, ghi `AuditLog`.
- **Luồng phụ / Ngoại lệ:**
  - *A1 (Gia hạn):* Khi kỳ đang `Open`, cán bộ gọi `extend-deadline` với mốc mới `<= EndDateUtc` và lý do → cập nhật và ghi `AuditLog`.
  - *E1 (Khoảng ngày sai):* `StartDateUtc >= EndDateUtc` hoặc `ApplicationDeadlineUtc > EndDateUtc` → `400 Bad Request`.
  - *E2 (Lưu trữ sớm):* Còn hồ sơ `Submitted`/`UnderReview` hoặc `Placement` chưa `Completed`/`Cancelled` → `409 Conflict`.
- **Hậu điều kiện:** Trạng thái kỳ được chuyển đúng quy tắc và có bản ghi `AuditLog`.

### UC-03: Quản lý và tìm kiếm Vị trí thực tập
- **Tác nhân chính:** `InternshipCoordinator` (quản lý), `Student` (tìm kiếm/xem).
- **Tiền điều kiện:** Đã có `InternshipPeriod` hợp lệ.
- **Luồng chính:**
  1. Cán bộ tạo vị trí (`Draft`) thuộc kỳ (`Draft`/`Open`) với `Quota > 0`.
  2. Khi kỳ ở `Open` và chưa quá hạn, cán bộ công bố vị trí (`POST /api/v1/opportunities/{id}/publish`) → `Published`.
  3. Sinh viên gọi `GET /api/v1/opportunities` với bộ lọc (`keyword`, `periodId`, `location`, `field`, `page`, `pageSize`) để xem danh sách phân trang.
- **Luồng phụ / Ngoại lệ:**
  - *E1 (Giảm chỉ tiêu không hợp lệ):* Cập nhật `Quota < AcceptedCount` → `409 Conflict`.
  - *E2 (Công bố khi kỳ đóng):* Kỳ không ở `Open` → `409 Conflict`.
  - *A1 (Tự đóng khi đủ chỉ tiêu):* Khi `AcceptedCount == Quota` lúc duyệt hồ sơ, vị trí tự chuyển sang `Closed`.
- **Hậu điều kiện:** Vị trí hiển thị chính xác trạng thái và số suất còn lại (`Quota - AcceptedCount`).

### UC-04: Tạo nháp, nộp và rút Hồ sơ ứng tuyển (2 bước)
- **Tác nhân chính:** `Student`.
- **Tiền điều kiện:** Kỳ đang `Open`, vị trí đang `Published`, chưa quá `ApplicationDeadlineUtc`.
- **Luồng chính:**
  1. Sinh viên gửi `POST /api/v1/applications` (`opportunityId`, `coverLetter`) → hệ thống kiểm tra BR-02, BR-03, BR-04 → tạo hồ sơ `Draft`, trả `201 Created`.
  2. Sinh viên có thể sửa nháp qua `PUT /api/v1/applications/{id}`.
  3. Sinh viên nộp hồ sơ qua `POST /api/v1/applications/{id}/submit` → hệ thống kiểm tra lại toàn bộ điều kiện (BR-01..BR-04) → chuyển `Submitted`, lưu `SubmittedAtUtc`, ghi `AuditLog`, trả `200 OK`.
- **Luồng phụ / Ngoại lệ:**
  - *A1 (Rút hồ sơ):* Ở `Draft`/`Submitted`/`UnderReview`, sinh viên gọi `POST /api/v1/applications/{id}/withdraw` → chuyển `Withdrawn`, ghi `AuditLog`.
  - *E1 (Nộp trùng / vượt giới hạn):* Đã có hồ sơ hiệu lực cho vị trí đó hoặc đã đủ `MaxApplicationsPerStudent` hồ sơ trong kỳ → `409 Conflict`.
  - *E2 (Quá hạn / kỳ đóng / vị trí đóng):* `IClock.UtcNow > ApplicationDeadlineUtc` hoặc trạng thái không hợp lệ → `409 Conflict`.
  - *E3 (IDOR):* Sinh viên thao tác lên hồ sơ của sinh viên khác → `403 Forbidden`.
- **Hậu điều kiện:** Hồ sơ ở `Submitted` (chờ xét duyệt) hoặc `Withdrawn`.

### UC-05: Xét duyệt hồ sơ và khởi tạo Đợt thực tập
- **Tác nhân chính:** `InternshipCoordinator`.
- **Tiền điều kiện:** Hồ sơ ở trạng thái `Submitted` hoặc `UnderReview`.
- **Luồng chính:**
  1. Cán bộ chuyển hồ sơ sang `UnderReview` (`POST /api/v1/applications/{id}/start-review`).
  2. Cán bộ gọi `POST /api/v1/applications/{id}/review` với quyết định `Accept` hoặc `Reject` (+ `reason`).
  3. Nếu `Accept`: trong cùng 1 database transaction:
     - Kiểm tra sinh viên chưa có `Placement` hoạt động trong kỳ.
     - Kiểm tra `opportunity.AcceptedCount < opportunity.Quota`.
     - Chuyển `Application` → `Accepted`, tăng `AcceptedCount + 1` (tự chuyển `Opportunity` → `Closed` nếu `AcceptedCount == Quota`), tạo `Placement` ở `PendingConfirmation`, ghi `AuditLog`.
     - `SaveChangesAsync()` kèm kiểm tra `xmin` concurrency token.
  4. Nếu `Reject`: kiểm tra `reason` không rỗng → chuyển `Application` → `Rejected`, lưu `ReviewReason`, ghi `AuditLog`.
- **Luồng phụ / Ngoại lệ:**
  - *E1 (Từ chối thiếu lý do):* `reason` rỗng → `400 Bad Request`.
  - *E2 (Hết chỉ tiêu / xung đột đồng thời):* `AcceptedCount >= Quota` hoặc `DbUpdateConcurrencyException` → rollback transaction, trả `409 Conflict`.
- **Hậu điều kiện:** Hồ sơ có kết quả cuối cùng; nếu `Accepted` thì `Placement` đã được khởi tạo ở `PendingConfirmation`.

### UC-06: Xác nhận hoặc từ chối Đợt thực tập
- **Tác nhân chính:** `Student`.
- **Tiền điều kiện:** `Placement` thuộc sinh viên hiện tại và đang ở trạng thái `PendingConfirmation`.
- **Luồng chính (Xác nhận):**
  1. Sinh viên gọi `POST /api/v1/placements/{id}/confirm`.
  2. Trong cùng 1 transaction:
     - Chuyển `Placement` → `InProgress`, lưu `ConfirmedAtUtc`.
     - Tự động chuyển các `Application` khác của sinh viên trong cùng kỳ đang ở `Draft`/`Submitted`/`UnderReview` → `Withdrawn`.
     - Tự động chuyển các `Placement` khác của sinh viên trong cùng kỳ đang ở `PendingConfirmation` → `Cancelled` (kèm giảm `AcceptedCount - 1` cho từng vị trí tương ứng).
     - Ghi `AuditLog`.
- **Luồng phụ (Từ chối đề nghị):**
  - Sinh viên gọi `POST /api/v1/placements/{id}/cancel` kèm `reason` bắt buộc → chuyển `Placement` → `Cancelled`, giảm `AcceptedCount - 1` cho vị trí tương ứng trong cùng transaction, ghi `AuditLog`.
- **Hậu điều kiện:** Sinh viên có duy nhất 1 `Placement` đang `InProgress` trong kỳ, hoặc đã hủy và trả lại chỉ tiêu.

### UC-07: Ghi nhận và phản hồi Nhật ký tiến độ
- **Tác nhân chính:** `Student` (ghi nhật ký), `InternshipCoordinator` *(và `CompanySupervisor` ở GĐ 2)* (phản hồi).
- **Tiền điều kiện:** `Placement` đang ở trạng thái `InProgress`.
- **Luồng chính:**
  1. Sinh viên gọi `POST /api/v1/placements/{placementId}/progress-entries` (`entryDate`, `workSummary`, `hoursSpent`).
  2. Cán bộ xem danh sách nhật ký và gọi `POST /api/v1/placements/{placementId}/progress-entries/{entryId}/feedback` để lưu nhận xét (`feedback`, `feedbackById`, `feedbackAtUtc`).
- **Luồng phụ / Ngoại lệ:**
  - *E1 (Sửa nhật ký đã có phản hồi hoặc ngoài `InProgress`):* Trả `409 Conflict`.
  - *E2 (Truy cập chéo):* Sinh viên khác gọi vào `placementId` không phải của mình → `403 Forbidden`.
- **Hậu điều kiện:** Lịch sử công việc và phản hồi được lưu gắn với `PlacementId`.

### UC-08: Đánh giá cuối kỳ và chốt hoàn tất Đợt thực tập
- **Tác nhân chính:** `InternshipCoordinator` *(và `CompanySupervisor` ở GĐ 2)*.
- **Tiền điều kiện:** `Placement` đang ở `InProgress`.
- **Luồng chính:**
  1. Cán bộ gọi `POST /api/v1/placements/{id}/start-evaluation` → chuyển `Placement` sang `AwaitingEvaluation`, ghi `AuditLog`.
  2. Cán bộ gọi `PUT /api/v1/placements/{id}/evaluation` với 3 điểm tiêu chí (`attitudeScore`, `technicalScore`, `reportingScore` ∈ `[0.0, 10.0]`) và `comments` (≥ 10 ký tự).
  3. Server tự tính `TotalScore = round(0.3*A + 0.5*T + 0.2*R, 2)` và `Outcome = TotalScore >= 5.0 ? Pass : Fail`, lưu bản ghi `Evaluation` duy nhất, ghi `AuditLog`.
  4. Cán bộ gọi `POST /api/v1/placements/{id}/complete` → kiểm tra đã tồn tại `Evaluation` → chuyển `Placement` sang `Completed`, lưu `CompletedAtUtc`, ghi `AuditLog`.
- **Luồng phụ / Ngoại lệ:**
  - *E1 (Chốt khi chưa có phiếu đánh giá):* Trả `409 Conflict`.
  - *E2 (Điểm ngoài khoảng 0–10 hoặc nhận xét quá ngắn):* Trả `400 Bad Request`.
  - *E3 (Sửa đánh giá sau khi `Completed`):* Trả `409 Conflict`.
- **Hậu điều kiện:** Đợt thực tập hoàn tất, dữ liệu bị khóa chỉ đọc, sinh viên xem được kết quả cuối kỳ.

### UC-09: Tra cứu Nhật ký nghiệp vụ (Audit Log)
- **Tác nhân chính:** `SystemAdministrator`, `InternshipCoordinator`.
- **Tiền điều kiện:** Đã đăng nhập với quyền phù hợp.
- **Luồng chính:** Người dùng gọi `GET /api/v1/audit-logs` với bộ lọc (`entityType`, `entityId`, `actorId`, `fromUtc`, `toUtc`, phân trang) để đối chiếu lịch sử thao tác.
- **Hậu điều kiện:** Trả về danh sách nhật ký chỉ đọc theo thứ tự thời gian mới nhất trước.
