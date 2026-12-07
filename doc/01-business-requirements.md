# Đặc tả nghiệp vụ

**Trạng thái:** Bản đề xuất cho đồ án; cần đối chiếu quy định thực tập của trường.

## 1. Tổng quan hệ thống (Hệ thống là gì?)

**Hệ thống Quản lý Thực tập Sinh viên** là phần mềm hỗ trợ nhà trường tổ chức, vận hành và theo dõi toàn bộ vòng đời thực tập của sinh viên trên một nguồn dữ liệu thống nhất — từ lúc mở **Kỳ thực tập** và công bố **Vị trí thực tập**, tiếp nhận và xét duyệt **Hồ sơ ứng tuyển**, cho đến khi hình thành **Đợt thực tập**, ghi nhận **Nhật ký tiến độ**, lập **Phiếu đánh giá** và chốt kết quả cuối kỳ.

Hệ thống thay thế quy trình quản lý rời rạc bằng giấy tờ, bảng tính và trao đổi thủ công, giúp:
- **Sinh viên** chủ động tìm vị trí phù hợp, nộp và theo dõi trạng thái hồ sơ minh bạch, cập nhật tiến độ thực tập và xem kết quả đúng hạn.
- **Cán bộ điều phối** kiểm soát tập trung thời hạn, chỉ tiêu, tiến độ xét duyệt, phân công hướng dẫn và tổng hợp báo cáo toàn kỳ.
- **Người hướng dẫn** theo dõi đúng danh sách sinh viên được phân công, phản hồi nhật ký kịp thời và gửi đánh giá theo biểu mẫu thống nhất.
- **Quản trị hệ thống** đảm bảo tài khoản, phân quyền và nhật ký vận hành an toàn, có thể truy vết khi cần đối chiếu.

### 1.1. Các thành phần nghiệp vụ cốt lõi trong hệ thống

Từ mô tả trên, toàn bộ dữ liệu và chức năng của hệ thống xoay quanh 7 khái niệm chính (thống nhất theo [GLOSSARY.md](../GLOSSARY.md)):

| Thành phần | Ý nghĩa trong hệ thống |
|---|---|
| **Kỳ thực tập** | Khoảng thời gian do nhà trường mở để tổ chức thực tập, quy định ngày bắt đầu, ngày kết thúc, hạn nộp hồ sơ và điều kiện tham gia. |
| **Vị trí thực tập** | Một suất/vị trí cụ thể do doanh nghiệp hoặc nhà trường công bố trong một **Kỳ thực tập**, kèm mô tả công việc, yêu cầu và chỉ tiêu tiếp nhận. |
| **Hồ sơ ứng tuyển** | Đề nghị đăng ký của một sinh viên cho một **Vị trí thực tập**, đi qua các **Trạng thái hồ sơ** rõ ràng từ lúc lưu nháp đến khi có kết quả xét duyệt. |
| **Đợt thực tập** | Quá trình thực tập chính thức của từng sinh viên sau khi **Hồ sơ ứng tuyển** được chấp nhận, gắn sinh viên với đơn vị tiếp nhận và **Người hướng dẫn**. |
| **Nhật ký tiến độ** | Các mục cập nhật định kỳ do sinh viên gửi trong **Đợt thực tập** để ghi nhận công việc, thời gian và minh chứng; **Người hướng dẫn** có thể phản hồi trực tiếp. |
| **Phiếu đánh giá** | Biểu mẫu đánh giá cuối kỳ theo tiêu chí và thang điểm thống nhất do người có thẩm quyền gửi cho **Đợt thực tập** để tổng hợp kết quả. |
| **Nhật ký nghiệp vụ** | Lịch sử ghi nhận tự động các thao tác quan trọng (ai thực hiện, khi nào, lý do) nhằm minh bạch hóa quy trình và hỗ trợ xử lý tranh chấp. |

## 2. Đối tượng sử dụng và phân quyền chi tiết (Ai làm được gì?)

Bảng dưới đây giúp lọc nhanh phạm vi chức năng và giới hạn quyền của từng vai trò trong hệ thống:

| Vai trò | Mô tả vai trò | Chức năng được phép thực hiện | Giới hạn / Không được phép | Mã FR liên quan |
|---|---|---|---|---|
| **Sinh viên** | Người tham gia kỳ thực tập của nhà trường. | - Đăng nhập, xem thông tin cá nhân, đăng xuất.<br>- Xem danh sách **Kỳ thực tập** đang mở; tìm kiếm, lọc và xem chi tiết **Vị trí thực tập**.<br>- Tạo nháp, chỉnh sửa, nộp, xem trạng thái/lịch sử phản hồi và rút **Hồ sơ ứng tuyển** của mình.<br>- Xác nhận **Đợt thực tập** khi được nhận; tạo/cập nhật **Nhật ký tiến độ** và minh chứng.<br>- Xem phản hồi của người hướng dẫn, xem **Phiếu đánh giá**/kết quả cuối kỳ và nhận thông báo. | - Không xem hoặc sửa hồ sơ, nhật ký, kết quả của sinh viên khác.<br>- Không tạo/sửa kỳ, vị trí thực tập, không tự duyệt hồ sơ hay tự sửa điểm đánh giá.<br>- Không nộp hồ sơ khi kỳ đã đóng, quá hạn hoặc nộp trùng vị trí đang hiệu lực. | FR-01, FR-03, FR-04, FR-06, FR-07, FR-08 |
| **Cán bộ điều phối** | Nhân sự thuộc nhà trường phụ trách tổ chức, điều hành và tổng kết thực tập. | - Tạo, chỉnh sửa, công bố và đóng **Kỳ thực tập**; cấu hình thời hạn và điều kiện.<br>- Tạo, cập nhật, công bố hoặc ngừng nhận hồ sơ cho **Vị trí thực tập** và quản lý chỉ tiêu.<br>- Xem danh sách **Hồ sơ ứng tuyển**, chuyển đang xét, chấp nhận hoặc từ chối (kèm lý do) và khởi tạo **Đợt thực tập**.<br>- Phân công **Người hướng dẫn**, theo dõi **Nhật ký tiến độ**, nhắc nhở sinh viên.<br>- Thu nhận **Phiếu đánh giá**, xác nhận chốt kết quả cuối kỳ, xem báo cáo thống kê và tra cứu **Nhật ký nghiệp vụ** thuộc phạm vi phụ trách. | - Chỉ quản lý dữ liệu thuộc khoa/chương trình được phân quyền.<br>- Không sửa hoặc xóa **Nhật ký nghiệp vụ**.<br>- Không duyệt vượt quá chỉ tiêu của vị trí thực tập; không từ chối hồ sơ mà thiếu lý do. | FR-01, FR-02, FR-03, FR-05, FR-06, FR-07, FR-08, FR-09, FR-10 |
| **Người hướng dẫn** | Người tại doanh nghiệp (hoặc giảng viên) được phân công trực tiếp hướng dẫn và đánh giá sinh viên. | - Đăng nhập và xem danh sách sinh viên / **Đợt thực tập** được phân công.<br>- Xem **Hồ sơ ứng tuyển** liên quan (nếu tham gia duyệt tiếp nhận).<br>- Đọc và phản hồi **Nhật ký tiến độ**, yêu cầu sinh viên bổ sung minh chứng.<br>- Điền và gửi **Phiếu đánh giá** cuối kỳ theo tiêu chí đã thống nhất. | - Chỉ xem và thao tác trên sinh viên/đợt thực tập được phân công.<br>- Không quản lý **Kỳ thực tập**, không xem báo cáo toàn trường hay dữ liệu sinh viên ngoài phạm vi phụ trách.<br>- Không tự ý thay đổi kết quả sau khi cán bộ điều phối đã chốt hoàn tất. | FR-01, FR-05, FR-06, FR-07, FR-08 |
| **Quản trị hệ thống** | Người phụ trách quản trị tài khoản, cấu hình và giám sát vận hành hệ thống. | - Tạo, cập nhật, phân vai trò, khóa hoặc vô hiệu hóa tài khoản người dùng.<br>- Quản lý cấu hình vận hành chung của hệ thống.<br>- Tra cứu toàn bộ **Nhật ký nghiệp vụ** và số liệu giám sát để hỗ trợ xử lý sự cố/tranh chấp. | - Không mặc định can thiệp trực tiếp vào kết quả học tập/đánh giá nghiệp vụ của sinh viên (mọi thao tác ngoại lệ, nếu có, bắt buộc phải ghi nhận vào nhật ký).<br>- Không xóa hay làm sai lệch lịch sử truy vết. | FR-01, FR-09, FR-10 |

Các vai trò **Người hướng dẫn** đăng nhập riêng và quy trình duyệt nhiều cấp là đề xuất mở rộng; có thể giản lược ở giai đoạn MVP nếu phạm vi đồ án chỉ cần **Sinh viên** và **Cán bộ điều phối** (cán bộ nhập kết quả đánh giá thay cho doanh nghiệp).

## 3. Quy trình nghiệp vụ đề xuất

1. Cán bộ điều phối tạo kỳ thực tập, thời hạn, điều kiện và danh sách vị trí thực tập.
2. Sinh viên cập nhật thông tin, xem vị trí thực tập và lưu nháp hoặc nộp hồ sơ trước hạn.
3. Cán bộ điều phối hoặc doanh nghiệp xem hồ sơ, chấp nhận/từ chối và ghi lý do.
4. Khi hồ sơ được chấp nhận, hệ thống tạo **Đợt thực tập** (`Placement`); sinh viên xác nhận nơi thực tập và được gắn người hướng dẫn.
5. Trong đợt thực tập, sinh viên cập nhật nhật ký tiến độ và tải minh chứng theo yêu cầu.
6. Người hướng dẫn và cán bộ điều phối theo dõi, phản hồi hoặc yêu cầu bổ sung.
7. Cuối kỳ, các bên gửi phiếu đánh giá; cán bộ điều phối xác nhận kết quả và hoàn tất đợt thực tập.

### Vòng đời trạng thái đề xuất

Hệ thống tách rõ 2 máy trạng thái độc lập tương ứng với 2 aggregate:

- **Trạng thái hồ sơ ứng tuyển (`ApplicationStatus`)**: `Draft` → `Submitted` → `UnderReview` → `Accepted` hoặc `Rejected`. Trạng thái `Withdrawn` áp dụng khi sinh viên rút hồ sơ (từ `Draft`/`Submitted`/`UnderReview` khi quy định cho phép).
- **Trạng thái đợt thực tập (`PlacementStatus`)** *(khởi tạo khi hồ sơ đạt `Accepted`)*: `InProgress` → `AwaitingEvaluation` → `Completed` (có thể thêm `Cancelled` nếu hủy giữa chừng theo quy định).

Chỉ vai trò có quyền mới được chuyển trạng thái; mọi chuyển đổi trạng thái quan trọng phải lưu người thực hiện, thời điểm và lý do (bắt buộc khi từ chối hoặc hủy).

## 4. Bảng mô tả chi tiết yêu cầu chức năng (SRS)

| Mã | Tên chức năng | Tác nhân chính | Mô tả chi tiết nghiệp vụ | Điều kiện & Ràng buộc |
|---|---|---|---|---|
| **FR-01** | **Tài khoản và phân quyền** | Tất cả người dùng, Quản trị hệ thống | Cho phép người dùng đăng nhập bằng tài khoản được cấp, duy trì phiên làm việc, tự làm mới phiên khi cần và đăng xuất chủ động. Hệ thống phân quyền thao tác và phạm vi dữ liệu theo đúng vai trò. Quản trị hệ thống có thể tạo, cập nhật, khóa hoặc vô hiệu hóa tài khoản khi cần thiết. | Tài khoản bị khóa hoặc vô hiệu hóa không thể tiếp tục đăng nhập hoặc thực hiện thao tác; mọi quyền truy cập đều phải được kiểm tra độc lập ở phía xử lý trung tâm. |
| **FR-02** | **Quản lý kỳ thực tập** | Cán bộ điều phối | Cho phép tạo mới, chỉnh sửa thông tin, công bố mở đăng ký và đóng kỳ thực tập. Mỗi kỳ quy định rõ tên kỳ, thời gian bắt đầu, thời gian kết thúc, hạn chót nộp hồ sơ và các điều kiện áp dụng cho sinh viên. | Thời gian bắt đầu phải trước thời gian kết thúc; hạn nộp hồ sơ phải hợp lệ trong phạm vi kỳ; khi kỳ đã đóng thì không tiếp nhận hồ sơ mới theo luồng thông thường. |
| **FR-03** | **Quản lý và tra cứu vị trí thực tập** | Cán bộ điều phối, Sinh viên | Cán bộ điều phối tạo, cập nhật, công bố hoặc ngừng nhận hồ sơ cho từng vị trí thực tập thuộc một kỳ cụ thể (gồm đơn vị tiếp nhận, mô tả công việc, yêu cầu và chỉ tiêu). Sinh viên có thể tìm kiếm theo từ khóa, lọc theo kỳ/địa điểm/lĩnh vực, sắp xếp và xem chi tiết từng vị trí. | Mỗi vị trí phải gắn với một kỳ thực tập hợp lệ và có chỉ tiêu dương; danh sách lớn phải hỗ trợ phân trang và thể hiện rõ vị trí còn hay hết nhận hồ sơ. |
| **FR-04** | **Hồ sơ ứng tuyển** | Sinh viên | Cho phép sinh viên chọn một vị trí thực tập để khởi tạo hồ sơ ở trạng thái nháp, bổ sung thông tin giới thiệu và tài liệu theo yêu cầu, rà soát lại trước khi chính thức nộp. Sau khi nộp, sinh viên có thể theo dõi trạng thái hiện tại, lịch sử phản hồi và rút hồ sơ nếu quy định cho phép. | Không cho nộp vào kỳ đã đóng hoặc quá hạn; không cho nộp trùng cùng một vị trí khi đã có hồ sơ đang hiệu lực; mỗi hồ sơ chỉ thuộc một sinh viên và một vị trí duy nhất. |
| **FR-05** | **Phê duyệt hồ sơ và khởi tạo đợt thực tập** | Cán bộ điều phối, Người hướng dẫn (nếu có) | Cho phép người có thẩm quyền xem danh sách hồ sơ theo kỳ/vị trí, chuyển hồ sơ sang trạng thái đang xét, sau đó đưa ra quyết định chấp nhận hoặc từ chối kèm ghi chú phản hồi. Khi hồ sơ được chấp nhận, hệ thống khởi tạo tương ứng một đợt thực tập cho sinh viên. | Chỉ được chuyển trạng thái theo luồng hợp lệ; thao tác từ chối bắt buộc có lý do; không được chấp nhận vượt quá chỉ tiêu còn lại của vị trí (kể cả khi nhiều người duyệt cùng lúc). |
| **FR-06** | **Theo dõi đợt thực tập và nhật ký tiến độ** | Sinh viên, Cán bộ điều phối, Người hướng dẫn | Sau khi đợt thực tập được hình thành, cán bộ điều phối phân công người hướng dẫn phụ trách. Trong suốt thời gian thực tập, sinh viên tạo và cập nhật các mục nhật ký tiến độ định kỳ kèm minh chứng (nếu có); người hướng dẫn và cán bộ điều phối xem, nhận xét hoặc yêu cầu bổ sung. | Sinh viên chỉ được xem và cập nhật nhật ký thuộc đợt thực tập của chính mình; người hướng dẫn chỉ thao tác trên các đợt thực tập được phân công. |
| **FR-07** | **Đánh giá cuối kỳ và tổng hợp kết quả** | Người hướng dẫn, Cán bộ điều phối, Sinh viên | Cho phép người có thẩm quyền điền phiếu đánh giá theo các tiêu chí và thang điểm thống nhất cho từng đợt thực tập, kèm nhận xét tổng kết. Sau khi cán bộ điều phối xác nhận kết quả cuối cùng, đợt thực tập được chuyển sang trạng thái hoàn tất và sinh viên có thể xem kết quả của mình. | Phiếu đánh giá chỉ được gửi cho đợt thực tập đang ở giai đoạn chờ đánh giá; sau khi đã chốt hoàn tất, mọi chỉnh sửa (nếu cho phép) phải có thẩm quyền cao hơn và được ghi nhận lịch sử. |
| **FR-08** | **Thông báo nghiệp vụ** | Tất cả người dùng | Hệ thống tự động tạo thông báo khi có các sự kiện quan trọng như: mở kỳ thực tập mới, sắp hết hạn nộp hồ sơ, hồ sơ thay đổi trạng thái duyệt, có nhận xét nhật ký tiến độ hoặc đã có kết quả đánh giá. Người dùng có thể xem lại danh sách thông báo và đánh dấu đã đọc. | Chỉ gửi thông báo đúng đối tượng liên quan; nội dung thông báo không làm lộ thông tin riêng tư của người khác. |
| **FR-09** | **Báo cáo và thống kê** | Cán bộ điều phối, Quản trị hệ thống | Cho phép lọc và tổng hợp số liệu theo kỳ thực tập, trạng thái hồ sơ, trạng thái đợt thực tập, đơn vị tiếp nhận và kết quả đánh giá cuối kỳ nhằm phục vụ theo dõi tiến độ chung và tổng kết cuối đợt. | Số liệu báo cáo phải phản ánh đúng dữ liệu hiện hành và giới hạn phạm vi theo quyền quản lý của từng cán bộ. |
| **FR-10** | **Nhật ký nghiệp vụ và truy vết** | Hệ thống, Quản trị hệ thống, Cán bộ điều phối | Tự động ghi nhận lịch sử các thao tác nghiệp vụ quan trọng (tạo/đóng kỳ, nộp/rút hồ sơ, duyệt/từ chối, phân công hướng dẫn, chốt kết quả đánh giá, khóa tài khoản) gồm người thực hiện, thời điểm và lý do. | Nhật ký nghiệp vụ chỉ cho phép đọc theo quyền, không cho chỉnh sửa hay xóa tùy tiện nhằm đảm bảo khả năng đối chiếu khi có tranh chấp. |

## 5. Quy tắc nghiệp vụ ban đầu

- Không cho nộp hồ sơ vào kỳ đã đóng hoặc quá hạn, trừ khi quản trị viên/điều phối viên có thao tác ngoại lệ được ghi nhật ký.
- Một hồ sơ phải thuộc một sinh viên và một vị trí thực tập cụ thể; không cho nộp trùng cùng một vị trí khi hồ sơ trước đang hiệu lực; giới hạn số vị trí tối đa mỗi sinh viên cần được trường xác nhận.
- Không chấp nhận vượt quá chỉ tiêu của vị trí thực tập (cần kiểm soát tranh chấp khi duyệt đồng thời).
- Chỉ được chuyển trạng thái theo luồng hợp lệ của `ApplicationStatus` và `PlacementStatus`; thao tác từ chối cần có lý do.
- Chỉ sinh viên sở hữu hồ sơ/đợt thực tập và người được phân quyền mới xem được thông tin liên quan.
- Tệp tải lên cần giới hạn định dạng/kích thước theo chính sách được thống nhất; không lưu thông tin nhạy cảm không cần thiết.
- Mọi thời hạn hiển thị theo múi giờ đã chọn thống nhất cho hệ thống (lưu UTC ở server).

## 6. Yêu cầu phi chức năng

- Giao diện tiếng Việt dễ hiểu, dùng được bằng bàn phím và có thông báo lỗi/khôi phục rõ ràng.
- Bảo vệ thông tin cá nhân; xác thực và kiểm tra quyền ở phía máy chủ, không chỉ ẩn nút trên giao diện.
- API trả lỗi nhất quán, ghi log vận hành phù hợp và không ghi mật khẩu/token vào log.
- Có thể sao lưu/khôi phục dữ liệu trước khi dùng với dữ liệu thật.
- Giao diện chính là ứng dụng WPF chạy trên Windows; cần xác định phiên bản Windows tối thiểu, độ phân giải tối thiểu và cách co giãn cửa sổ.

## 7. Tiêu chí chấp nhận cấp hệ thống

- Mỗi vai trò chỉ truy cập được dữ liệu và thao tác đúng phạm vi đã cấp.
- Luồng hồ sơ thể hiện trạng thái hiện tại, lịch sử chuyển trạng thái và lý do cần thiết.
- Hết hạn/kỳ đã đóng thì không thể nộp hồ sơ thông thường.
- Người dùng nhận được chỉ dẫn khi nhập sai, gửi thành công, hết phiên hoặc gặp lỗi máy chủ.
- Có thể truy vết người thực hiện các thao tác duyệt và thay đổi kết quả.

## 8. Quy định demo MVP (T-001)

Bảng này là căn cứ triển khai và nghiệm thu demo MVP. TV1 phụ trách đối chiếu với giảng viên khi có quy định chính thức. Các mục mang trạng thái **Giả định demo** đều đang chờ giảng viên xác nhận.

| Hạng mục | Quy định áp dụng cho demo MVP | Căn cứ |
|---|---|---|
| Điều kiện tham gia | Sinh viên đăng nhập bằng tài khoản đang hoạt động và thuộc khoa quản lý kỳ thực tập. Khi nộp, hồ sơ phải có nội dung giới thiệu, kỳ đang mở và vị trí đã công bố, còn nhận hồ sơ. Demo dùng hồ sơ văn bản và miễn yêu cầu CV, giấy tờ, số tín chỉ, GPA. | Giả định demo |
| Số lựa chọn | Mỗi sinh viên được nộp đồng thời tối đa **2 hồ sơ có hiệu lực trong một kỳ**, mỗi vị trí tối đa một hồ sơ đã nộp có hiệu lực. Tính `Submitted`, `UnderReview`, `Accepted`. `Draft`, `Withdrawn` và `Rejected` không chiếm lượt nộp. Khi có lượt trống, sinh viên có thể tạo hồ sơ mới cho vị trí từng từ chối hoặc đã rút nếu vẫn đủ điều kiện nộp. API phải giữ giới hạn này cả khi nhận nhiều yêu cầu nộp đồng thời. | Giả định demo |
| Thời điểm khóa nộp và múi giờ | Cán bộ cấu hình hạn đến phút cho từng kỳ. Hạn bắt đầu khóa tại đúng thời điểm đó. API cho nộp khi giờ máy chủ nhỏ hơn hạn và kỳ vẫn mở. Việc đóng kỳ hoặc ngừng nhận ở vị trí chặn nộp ngay cả khi còn thời gian. Demo áp dụng cùng một quy tắc cho mọi hồ sơ. Server lưu và so sánh UTC, WPF hiển thị theo `Asia/Ho_Chi_Minh` (UTC+07:00). | Giả định demo |
| Quyền rút hồ sơ | Sinh viên chỉ được rút hồ sơ của mình. `Draft` được chuyển sang `Withdrawn` bất kể hạn và trạng thái kỳ. `Submitted` chỉ được rút trước hạn khi kỳ còn mở, kể cả khi vị trí đã ngừng nhận. `UnderReview`, `Accepted`, `Rejected` và `Withdrawn` không được rút. Lần rút thành công lưu người thực hiện và giờ UTC vào lịch sử. | Giả định demo |
| Mẫu nhật ký tiến độ | Sinh viên cập nhật bằng văn bản theo tuần trong đợt `InProgress`. Mỗi mục có ngày thực hiện, nội dung công việc và kết quả bắt buộc, cùng khó khăn và kế hoạch tiếp theo tùy chọn. Sinh viên tạo/sửa mục của mình. Cán bộ trong phạm vi phụ trách phản hồi hoặc yêu cầu bổ sung. Hệ thống gắn mục với đợt và ghi tác giả, thời điểm phản hồi. | Giả định demo |
| Mẫu phiếu và thang điểm | Phiếu gắn với một đợt `AwaitingEvaluation`. Bắt buộc có điểm nguyên cho cả bốn tiêu chí và nhận xét tổng kết. Kết quả dùng tổng điểm trên 10 theo bảng bên dưới. | Giả định demo |
| Người nhập và người chốt | Cán bộ điều phối trong phạm vi khoa phụ trách nhập phiếu thay doanh nghiệp và chốt khi phiếu đầy đủ, hợp lệ. Người hướng dẫn được ghi nhận trong phân công. Demo sử dụng tài khoản Sinh viên và Cán bộ điều phối. Khi chốt, đợt chuyển sang `Completed`, lưu người chốt và giờ UTC, khóa chỉnh sửa phiếu và công bố kết quả cho sinh viên sở hữu đợt. | Giả định demo |
| Windows hỗ trợ | Môi trường nghiệm thu WPF mục tiêu là Windows 11 25H2 x64, màn hình từ 1366 × 768 ở tỷ lệ 100%. Demo chạy từ artifact Release trên máy Windows. | Giả định demo |
| Thời hạn giữ dữ liệu | Chỉ dùng dữ liệu giả. Giữ tối đa **30 ngày kể từ ngày nghiệm thu demo** đối với CSDL demo, nhật ký và bản sao lưu hoặc bản xuất chứa dữ liệu demo. Hết hạn, TV3 dọn các bản này trong môi trường demo. Chính sách dữ liệu thật cần được nhà trường xác nhận riêng. | Giả định demo |

### Ví dụ về hạn nộp và hạn rút

Giả sử hạn là **17:00 ngày 15/01/2027 giờ Việt Nam** (`2027-01-15T10:00:00Z`). Bảng áp dụng cho kỳ đang mở, vị trí đang nhận và hồ sơ đáp ứng các điều kiện còn lại.

| Giờ Việt Nam | Nộp từ `Draft` | Rút từ `Submitted` |
|---|---|---|
| 16:59:59 | Cho phép | Cho phép |
| 17:00:00 | Từ chối | Từ chối |
| 17:00:01 | Từ chối | Từ chối |

### Phiếu đánh giá cuối kỳ

| Tiêu chí | Khoảng điểm |
|---|---|
| Mức độ hoàn thành công việc | 0–3 |
| Chất lượng kết quả | 0–3 |
| Tác phong và tuân thủ | 0–2 |
| Giao tiếp và phối hợp | 0–2 |

Hệ thống cộng bốn điểm thành tổng từ 0 đến 10. Tổng từ 5 trở lên là **Đạt**. Tổng dưới 5 là **Không đạt**. Ví dụ, điểm `2 + 1 + 1 + 1 = 5` cho kết quả **Đạt**.

## 9. Mô hình miền ban đầu (DDD)

Ngôn ngữ nghiệp vụ thống nhất tại [GLOSSARY.md](../GLOSSARY.md). Trong mô hình đề xuất:

- Một **Kỳ thực tập** có thời gian/điều kiện và quản lý việc mở, đóng.
- Một **Vị trí thực tập** thuộc một kỳ và có yêu cầu/chỉ tiêu riêng.
- Một **Hồ sơ ứng tuyển** thuộc một sinh viên và một vị trí; hồ sơ tự bảo vệ các chuyển trạng thái hợp lệ.
- Khi hồ sơ được nhận, tạo **Đợt thực tập** để theo dõi phân công, tiến độ và đánh giá.
- **Nhật ký tiến độ** và **Phiếu đánh giá** tham chiếu đợt thực tập; nhóm có thể quản lý độc lập để không làm aggregate đợt thực tập quá lớn.

Các quy tắc như “không nộp khi kỳ đã đóng” cần được kiểm tra trong use case trước khi gọi hành vi domain. Quy tắc trạng thái nội tại của hồ sơ/đợt thực tập nằm trong domain model; database constraint bảo vệ các giới hạn duy nhất khi có request đồng thời. Đây là mô hình khởi đầu, cần điều chỉnh theo quy định trường.

## 10. Phân kỳ phạm vi đề xuất (MVP vs. Mở rộng)

Để phù hợp thời lượng đồ án và tập trung hoàn thiện chất lượng nghiệp vụ lẫn kiểm thử:

- **Giai đoạn 1 (MVP — phạm vi ưu tiên):** Hoàn thiện đầy đủ các chức năng cốt lõi gồm FR-01 (tài khoản và phân quyền Sinh viên, Cán bộ điều phối), FR-02 (kỳ thực tập), FR-03 (vị trí thực tập), FR-04 (lưu nháp, nộp và rút hồ sơ), FR-05 (duyệt/từ chối và khởi tạo đợt thực tập), FR-06 (nhật ký tiến độ dạng văn bản), FR-07 (phiếu đánh giá cơ bản) và FR-10 (lưu lịch sử chuyển trạng thái).
- **Giai đoạn 2 (Mở rộng khi đủ thời gian):** Bổ sung tài khoản đăng nhập riêng cho người hướng dẫn tại doanh nghiệp, chức năng đính kèm tệp minh chứng/CV, FR-08 (thông báo tự động) và FR-09 (báo cáo thống kê nâng cao).
