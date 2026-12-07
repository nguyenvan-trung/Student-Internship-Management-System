# Backlog nhóm · Hệ thống Quản lý Thực tập Sinh viên

Mục tiêu demo là theo dõi được một sinh viên từ lúc tìm vị trí thực tập đến lúc xem kết quả cuối kỳ. Backlog xuất phát từ API mẫu WeatherForecast, cửa sổ WPF trống trong `Web/` và solution chưa đăng ký project. Tài liệu đặc tả đã có trong repo. Các dòng dưới đây là công việc dự kiến, trạng thái ban đầu căn cứ trên mã nguồn ngày 07/12/2026.

## Ai nhận việc nào?

TV1–TV4 là mã thành viên theo thứ tự vai trò trong bình chọn. Nhóm điền tên thật khi nhận việc. Vai trò Frontend đang chờ người nhận theo ảnh bình chọn.

| Chủ | Vai trò nhóm | Phần bàn giao | Việc bắt đầu ngay | Số task MVP / mở rộng |
|---|---|---|---|---|
| TV1 | Testing and BA | Quy tắc đã chốt, bộ ca kiểm thử, CI và biên bản nghiệm thu | T-001 | 8 / 5 |
| TV2 | Backend | Domain, use case, quyền truy cập, hợp đồng HTTP và API chạy được | T-002 | 17 / 5 |
| TV3 | CSDL & Database | ERD, EF Core/PostgreSQL, ràng buộc, giao dịch, dữ liệu demo và phục hồi | T-003 | 11 / 4 |
| TV4 | Frontend | Ứng dụng WPF tiếng Việt, ViewModel, typed client và gói chạy Windows | T-004 | 12 / 5 |

## Cách dùng bảng

A–F là các mốc của MVP. G là phần mở rộng theo mục 10 của đặc tả. Nhóm có thể bắt đầu một dòng ngay khi các mã trong cột “Task cần xong trước” đã đạt, kể cả khi mốc trước còn việc khác. Mỗi dòng có một chủ chịu trách nhiệm về một thay đổi có thể review trong một commit. Số task dùng để tìm việc, chưa quy đổi thành ngày công.

Chuyển **Chưa làm → Đang làm → Chờ duyệt → Đã xong**. Khi chuyển sang **Chờ duyệt**, ghi link PR hoặc commit cùng kết quả chạy test, ảnh WPF hay biên bản tương ứng vào cột trạng thái. Nếu bị chặn, ghi mã task hoặc quyết định đang chờ. Chỉ đánh dấu **Đã xong** khi đối chiếu được bằng chứng với cột nghiệm thu.

Căn cứ phạm vi và kỹ thuật: [Yêu cầu FR-01–FR-10](01-business-requirements.md), [Thiết kế WPF](03-ui-ux-design.md), [Hợp đồng API](06-api-contract.md), [ADR-0001](adr/0001-clean-architecture-ddd.md), [Kiểm thử và bàn giao](04-testing-and-delivery.md).

## A · Chuẩn bị và thống nhất phạm vi

Mốc bàn giao là một solution build được trên Windows, một PostgreSQL dùng cho kiểm thử và bộ quyết định đủ để bốn người bắt đầu làm tính năng.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-001 | TV1 | — | Chốt các quy định còn mở với giảng viên hoặc ghi giả định dùng cho demo. | Có bảng điều kiện tham gia, số lựa chọn, thời điểm khóa nộp và múi giờ, quyền rút, mẫu nhật ký, thang điểm, người chốt, Windows hỗ trợ và thời hạn giữ dữ liệu. Mỗi mục ghi người xác nhận hoặc giả định đang dùng. | Đã xong ([bảng giả định demo MVP](01-business-requirements.md#8-quy-định-demo-mvp-t-001)) |
| T-002 | TV2 | — | Đưa API và WPF vào solution, thống nhất SDK và target .NET 10 theo thiết kế đích. | Trên Windows, danh sách project có cả API và WPF, restore và build Release thành công. | Chưa làm |
| T-003 | TV3 | — | Vẽ ERD từ kỳ, vị trí, hồ sơ, đợt đến nhật ký, đánh giá và lịch sử. | Sơ đồ chỉ rõ khóa ngoại, quan hệ một hồ sơ được nhận sinh một đợt, phạm vi khoa và các khóa duy nhất cần bảo vệ. | Chưa làm |
| T-004 | TV4 | — | Dựng khung điều hướng WPF cho sinh viên và cán bộ bằng dữ liệu giả. | Từ cửa sổ chính mở được tổng quan và màn hình công việc của từng vai trò bằng bàn phím. | Chưa làm |
| T-005 | TV1 | T-001 | Lập ma trận FR, quyền và chuyển trạng thái làm dữ liệu nghiệm thu. | Mỗi FR có tác nhân, dữ liệu vào và kết quả mong đợi. Hồ sơ và đợt có hai sơ đồ trạng thái riêng, có ví dụ bị từ chối. | Chưa làm |
| T-006 | TV2 | T-002 | Thiết lập các project Domain, Application, Infrastructure và đăng ký dependency tại API. | Build qua solution. Domain độc lập với EF/HTTP, Application dùng port, WPF chỉ gọi API qua HTTP theo ADR-0001. | Chưa làm |
| T-007 | TV3 | T-003, T-006 | Khởi tạo DbContext, cấu hình Npgsql và quy trình migration local/test. | Từ PostgreSQL trống áp dụng được migration, chạy lại không đổi schema. Hai môi trường dùng CSDL riêng và cấu hình ngoài mã nguồn cho mật khẩu. | Chưa làm |
| T-008 | TV2 | T-005, T-006 | Chốt hợp đồng HTTP mẫu cho danh sách, chuyển trạng thái và lỗi. | Có OpenAPI hoặc fixture theo /api/v1 cho danh sách phân trang, tạo nháp 201, nộp 200 và lỗi 400/401/403/404/409 có traceId. FE đọc được bằng typed client. | Chưa làm |
| T-009 | TV4 | T-004, T-008 | Tạo typed client và trạng thái tải/lỗi/thử lại dùng chung trong ViewModel. | Test bằng phản hồi giả cho danh sách rỗng, lỗi mạng và lỗi theo trường. Thử lại được, form giữ dữ liệu và nút gửi khóa khi đang xử lý. | Chưa làm |
| T-010 | TV1 | T-002 | Thiết lập GitHub Actions build Release trên Windows, lưu artifact WPF và chạy các project test hiện có. | Một PR có log restore/build API và WPF cùng artifact tải được. Workflow phát hiện test mới qua solution, trả trạng thái lỗi khi test trượt. | Chưa làm |

## B · Đăng nhập và phạm vi dữ liệu (FR-01)

Hai tài khoản demo thuộc hai vai trò MVP phải đi được từ WPF đến API thật. Dùng thêm sinh viên và cán bộ khác khoa để kiểm tra giới hạn quyền.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-011 | TV3 | T-007 | Ánh xạ tài khoản, vai trò, khoa và phiên làm mới. Tạo seed danh tính giả. | Seed chạy hai lần giữ nguyên số tài khoản. Có hai khoa, hai sinh viên, cán bộ phụ trách và một tài khoản khóa để test. | Chưa làm |
| T-012 | TV2 | T-008, T-011 | Triển khai login, refresh, logout và thu hồi phiên. | Đăng nhập đúng nhận phiên, sai hoặc bị khóa bị từ chối. Refresh đã thu hồi sau logout không dùng lại được. Log không chứa mật khẩu/token. | Chưa làm |
| T-013 | TV2 | T-012 | Cung cấp users/me, danh tính hiện hành và policy theo vai trò, khoa và chủ sở hữu. | Hai người đăng nhập nhận đúng hồ sơ cá nhân. Request thiếu phiên trả 401, sinh viên gọi chức năng điều phối trả 403, tài khoản bị khóa mất quyền thao tác. | Chưa làm |
| T-014 | TV4 | T-009, T-013 | Nối màn hình đăng nhập, thông tin cá nhân và đăng xuất với phiên thật. | Đăng nhập hai vai trò mở đúng menu. Hết phiên được làm mới hoặc yêu cầu đăng nhập lại, đăng xuất quay về màn hình đăng nhập. | Chưa làm |
| T-015 | TV1 | T-014 | Chạy bộ ca đăng nhập, hết phiên, khóa tài khoản và sai vai trò. | Báo cáo ghi role, trạng thái phiên, HTTP thực nhận và màn hình sau thao tác cho từng ca. | Chưa làm |

## C · Mở kỳ và công bố vị trí (FR-02, FR-03, FR-10)

Cán bộ công bố một vị trí có chỉ tiêu. Sinh viên tìm được vị trí ấy trong đúng kỳ và thấy rõ hạn nộp.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-016 | TV3 | T-007 | Ánh xạ kỳ, vị trí, đơn vị tiếp nhận và lịch sử nghiệp vụ. | Migration trên PostgreSQL từ chối vị trí thiếu kỳ hoặc chỉ tiêu bằng 0. Một bản ghi lịch sử lưu được đối tượng, hành động, người, giờ UTC và lý do. | Chưa làm |
| T-017 | TV2 | T-013, T-016 | Thực hiện tạo, sửa, mở và đóng kỳ trong phạm vi khoa, ghi lịch sử cùng giao dịch. | Ngày đảo ngược hoặc hạn ngoài kỳ trả 400. Đóng kỳ đúng quyền lưu người và giờ, cán bộ khoa khác bị chặn. | Chưa làm |
| T-018 | TV2 | T-017 | Thực hiện tạo, sửa, công bố và ngừng nhận hồ sơ cho vị trí. | Vị trí thuộc đúng kỳ, lưu được mô tả, yêu cầu, nơi làm việc và chỉ tiêu. Vị trí ngừng nhận trả về trạng thái tương ứng. | Chưa làm |
| T-019 | TV3 | T-016 | Viết truy vấn tìm vị trí và phân trang ổn định theo bộ lọc đã chốt. | Bộ dữ liệu hai kỳ có các tên trùng nhau. Lọc kỳ, địa điểm, lĩnh vực, từ khóa và đổi trang cho đúng danh sách ID theo thứ tự. | Chưa làm |
| T-020 | TV2 | T-018, T-019 | Cấp API danh sách kỳ, tìm kiếm và xem chi tiết vị trí cho sinh viên. | Kết quả có tổng số, hạn, đơn vị, chỉ tiêu và tình trạng nhận hồ sơ. Sinh viên không đọc được chi tiết vị trí chưa công bố. | Chưa làm |
| T-021 | TV4 | T-009, T-017 | Làm màn hình cán bộ quản lý kỳ. | Tạo, sửa, mở, đóng một kỳ từ WPF. Form chỉ đúng trường ngày nhập sai và tải lại vẫn hiện trạng thái mới. | Chưa làm |
| T-022 | TV4 | T-009, T-018 | Làm màn hình cán bộ quản lý vị trí theo kỳ. | Tạo và công bố được vị trí một suất, ngừng nhận rồi mở lại màn hình thấy đúng kỳ, chỉ tiêu và trạng thái. | Chưa làm |
| T-023 | TV4 | T-009, T-020 | Làm danh sách, bộ lọc và chi tiết vị trí cho sinh viên. | Gõ từ khóa, đổi kỳ, sắp xếp, sang trang, mở chi tiết được. Vị trí dừng nhận hiển thị lý do khóa thao tác ứng tuyển. | Chưa làm |
| T-024 | TV1 | T-021, T-022, T-023 | Nghiệm thu quy trình công bố và tra cứu bằng hai tài khoản. | Bằng chứng từ WPF và API đối chiếu được cùng ID kỳ/vị trí, gồm ca chưa công bố, danh sách rỗng và kỳ sai ngày. | Chưa làm |

## D · Nộp, xét duyệt và tạo đợt (FR-04, FR-05, FR-10)

Mốc bàn giao là một sinh viên theo dõi được quyết định trên hồ sơ của mình. Khi hai cán bộ cùng duyệt suất cuối, chỉ một đợt thực tập được tạo.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-025 | TV3 | T-011, T-016 | Ánh xạ hồ sơ, đợt và khóa duy nhất cho hồ sơ hiệu lực và đợt theo hồ sơ. | Hai giao dịch nộp trùng sinh viên/vị trí không cùng thành công. Một application ID chỉ liên kết tối đa một placement ID. | Chưa làm |
| T-026 | TV2 | T-020, T-025 | Tạo/sửa nháp, đọc danh sách hồ sơ cá nhân và dòng lịch sử. | POST tạo Draft trả 201, mở lại đọc đúng nội dung. API lấy sinh viên từ phiên và chặn người khác đọc/sửa theo ID. | Chưa làm |
| T-027 | TV2 | T-026 | Thực hiện nộp/rút hồ sơ, kiểm tra thời hạn, điều kiện, trạng thái và ghi lịch sử. | Nháp hợp lệ thành Submitted. Đúng biên hạn theo T-001, quá hạn, kỳ đóng, vị trí dừng nhận, nộp trùng và rút sai trạng thái cho kết quả theo ma trận T-005. | Chưa làm |
| T-028 | TV3 | T-025 | Thiết lập giao dịch giữ suất khi duyệt và tạo đợt với PostgreSQL. | Hai kết nối cùng lấy suất cuối chỉ một giao dịch commit. Lỗi tạo đợt rollback cả suất, quyết định và bản ghi lịch sử. | Chưa làm |
| T-029 | TV2 | T-027, T-028 | Cấp hàng đợi xét duyệt theo kỳ/vị trí và các thao tác đang xét, nhận, từ chối. | Submitted chuyển UnderReview. Từ chối thiếu lý do bị chặn. Chấp nhận tạo một Placement InProgress. Gửi lại hoặc hết suất trả xung đột, không tạo thêm đợt. | Chưa làm |
| T-030 | TV4 | T-009, T-027 | Làm form nháp, xác nhận nộp, rút và dòng lịch sử của sinh viên. | Lưu nháp rồi mở lại, nộp bằng bàn phím, bấm hai lần chỉ gửi một yêu cầu. Trạng thái, giờ và lý do từ chối hiển thị sau khi tải lại. | Chưa làm |
| T-031 | TV4 | T-009, T-029 | Làm hàng đợi và màn hình xét duyệt của cán bộ. | Lọc đúng kỳ/vị trí, xem chi tiết, bắt buộc lý do từ chối. Khi người khác lấy suất cuối, WPF báo xung đột và tải lại chỉ tiêu. | Chưa làm |
| T-032 | TV1 | T-027, T-029 | Tự động kiểm tra biên hạn, truy cập chéo và duyệt đồng thời qua API thật. | Clock giả kiểm được trước/đúng/sau hạn. Hai hồ sơ tranh một suất cho một lần nhận và một lỗi 409, DB có đúng một đợt. Chạy lại trên dữ liệu sạch cho cùng kết quả. | Chưa làm |

## E · Theo dõi tiến độ và chốt kết quả (FR-06, FR-07, FR-10)

Trong MVP, cán bộ ghi nhận người hướng dẫn và nhập đánh giá thay doanh nghiệp. Sinh viên xác nhận nơi thực tập, gửi nhật ký văn bản và xem kết quả đã chốt.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-033 | TV3 | T-025 | Ánh xạ phân công, xác nhận của sinh viên, nhật ký tiến độ và phản hồi. | Một đợt giữ được người hướng dẫn, thời điểm xác nhận, hai mục nhật ký và các phản hồi có tác giả. FK chặn mục mồ côi. | Chưa làm |
| T-034 | TV2 | T-029, T-033 | Cấp danh sách đợt, phân công người hướng dẫn và xác nhận nơi thực tập. | Cán bộ phân công trong khoa, sinh viên xác nhận đợt của mình. Truy cập chéo bị chặn. Có lịch sử phân công. | Chưa làm |
| T-035 | TV2 | T-034 | Cấp API tạo/sửa mục nhật ký văn bản, phản hồi và yêu cầu bổ sung. | Sinh viên sửa mục của mình, cán bộ trả lời trong phạm vi quản lý. Mở lại đợt thấy nội dung mới và đúng người phản hồi. | Chưa làm |
| T-036 | TV4 | T-009, T-035 | Làm màn hình đợt, phân công, xác nhận và nhật ký văn bản. | Cán bộ gán người hướng dẫn, sinh viên xác nhận, gửi mục mới và thấy yêu cầu bổ sung của cán bộ sau khi tải lại. | Chưa làm |
| T-037 | TV3 | T-025, T-001 | Ánh xạ phiếu đánh giá, tiêu chí, nhận xét và kết quả cuối kỳ. | Lưu và đọc lại một phiếu đủ tiêu chí theo mẫu T-001. Phiếu gắn đúng đợt, kết quả chốt giữ được người và thời điểm xác nhận. | Chưa làm |
| T-038 | TV2 | T-034, T-037 | Chuyển đợt sang AwaitingEvaluation và nhận phiếu theo thang điểm. | Đợt InProgress phải chuyển sang chờ đánh giá mới gửi được phiếu. Thiếu tiêu chí, điểm ngoài thang hoặc sai khoa bị từ chối. | Chưa làm |
| T-039 | TV2 | T-038 | Chốt kết quả, khóa chỉnh sửa và cấp truy vấn kết quả cá nhân. | Chốt khi đủ phiếu chuyển đợt sang Completed cùng bản ghi lịch sử. Sửa phiếu sau chốt bị chặn, sinh viên chỉ đọc được kết quả đã chốt của mình. | Chưa làm |
| T-040 | TV4 | T-009, T-039 | Làm phiếu đánh giá, xác nhận chốt và màn hình kết quả sinh viên. | Cán bộ gửi phiếu và xác nhận chốt. Đăng nhập lại bằng sinh viên thấy đúng điểm và nhận xét, form đã chốt ở chế độ chỉ đọc. | Chưa làm |
| T-041 | TV1 | T-036, T-040 | Kiểm tra quyền theo đợt và vòng đời đánh giá. | Có bằng chứng cho ghi nhật ký chéo, phản hồi đúng phạm vi, gửi phiếu sớm, thiếu điểm, chốt thành công và sửa sau chốt. | Chưa làm |

## F · Nghiệm thu và bàn giao MVP

Bản demo chạy local trên Windows với dữ liệu giả. Khi T-048 đạt, nhóm có thể trình diễn trọn vòng đời thực tập và chỉ ra bằng chứng cho từng yêu cầu MVP.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-042 | TV3 | T-033, T-037 | Tạo bộ dữ liệu demo và lệnh reset riêng cho database test. | Hai lần dựng lại cho cùng tập kỳ, vị trí còn một suất, hồ sơ và đợt ở các trạng thái cần demo. Lệnh reset kiểm tra đúng database đích. | Chưa làm |
| T-043 | TV2 | T-017, T-029, T-034, T-039 | Cấp truy vấn lịch sử chỉ đọc theo phạm vi và đối chiếu các thao tác FR-10. | Lọc theo đối tượng trả đúng người, hành động, thời điểm, lý do. Cán bộ khác khoa không xem được. API nghiệp vụ không cung cấp sửa/xóa lịch sử. | Chưa làm |
| T-044 | TV4 | T-014, T-030, T-036, T-040, T-043 | Nối tổng quan với việc đến hạn, hồ sơ gần đây và tra cứu lịch sử của cán bộ. | Từ tổng quan mở đúng hồ sơ/đợt. Tra cứu một lần duyệt và một lần chốt thấy đúng thời gian hiển thị theo múi giờ nhóm chọn. | Chưa làm |
| T-045 | TV3 | T-042 | Bàn giao bản sao lưu dữ liệu giả và cách phục hồi. | Khôi phục sang database trống khác, so số kỳ, hồ sơ, đợt, phiếu và một lịch sử mẫu khớp trước/sau. | Chưa làm |
| T-046 | TV4 | T-021, T-022, T-023, T-031, T-044 | Đóng gói WPF và hướng dẫn cấu hình địa chỉ API trên máy demo. | Tải artifact Release từ CI, mở trên Windows mục tiêu, kết nối được API và đăng nhập. Có hướng dẫn thử lại khi API tắt. | Chưa làm |
| T-047 | TV2 | T-032, T-039, T-043 | Tích hợp test server vào CI với PostgreSQL tách biệt và viết hướng dẫn chạy API. | Từ checkout mới, restore, migrate, seed và chạy API theo hướng dẫn. CI chạy unit, contract và integration, lưu báo cáo gắn commit. | Chưa làm |
| T-048 | TV1 | T-010, T-015, T-024, T-032, T-041, T-045, T-046, T-047 | Chạy nghiệm thu đầu cuối trên Windows và lập biên bản bàn giao. | Ghi commit, môi trường, tài khoản giả, đạt/trượt theo FR và lỗi còn mở. Demo mở kỳ → nộp → nhận → phân công → nhật ký → đánh giá → xem kết quả. Có ca bàn phím, đổi kích thước và mất mạng. | Chưa làm |

## G · Mở rộng sau MVP

Chọn từng nhóm tính năng theo thời lượng. T-049 chốt quyền, dữ liệu và hợp đồng trước khi các nhánh mở rộng triển khai song song.

| Mã | Chủ | Task cần xong trước | Phạm vi một commit | Ca kiểm hoặc bằng chứng đạt | Trạng thái |
|---|---|---|---|---|---|
| T-049 | TV1 | T-048 | Chốt phạm vi mở rộng và ma trận nghiệm thu cho bốn vai trò sử dụng. | Có người nhận từng loại thông báo, quyền người hướng dẫn/quản trị, giới hạn tệp, bộ lọc và số liệu kỳ vọng cho báo cáo, danh sách phần được chọn. | Chưa làm |
| T-050 | TV3 | T-049 | Bổ sung liên kết tài khoản người hướng dẫn với phân công và seed quản trị. | Một người hướng dẫn có hai đợt được giao và một đợt ngoài phạm vi để kiểm tra quyền. Nâng migration từ DB MVP giữ được phân công cũ. | Chưa làm |
| T-051 | TV2 | T-050 | Cho người hướng dẫn đăng nhập, xem danh sách được giao, phản hồi và gửi phiếu. | Cùng một tài khoản thao tác được trên đợt được giao, bị chặn ở đợt khác. Chốt cuối vẫn cần quyền điều phối. | Chưa làm |
| T-052 | TV4 | T-051 | Thêm không gian làm việc cho người hướng dẫn trong WPF. | Đăng nhập thấy danh sách được giao, mở nhật ký, phản hồi rồi gửi phiếu chờ cán bộ chốt. | Chưa làm |
| T-053 | TV2 | T-050 | Cấp API quản trị tài khoản, gán vai trò, khóa và tra cứu lịch sử toàn hệ thống. | Quản trị tạo/sửa/khóa tài khoản, khóa có lịch sử và thu hồi quyền ngay. Tài khoản quản trị đơn thuần bị chặn khi chốt điểm. | Chưa làm |
| T-054 | TV4 | T-053 | Làm màn hình quản trị tài khoản, phân vai và tra cứu lịch sử. | Đổi vai trò, khóa tài khoản thử, tìm lại đúng hành động theo người thực hiện và thời điểm. | Chưa làm |
| T-055 | TV3 | T-049 | Lưu metadata CV/minh chứng gắn với hồ sơ hoặc mục nhật ký. | Truy vấn được chủ sở hữu, tên, kích thước, loại và khóa lưu trữ. Khóa ngoại chặn bản ghi metadata tham chiếu đối tượng đã bị xóa. | Chưa làm |
| T-056 | TV2 | T-055 | Cấp API tải lên/tải về qua storage port, kiểm tra quyền, loại và kích thước. | Tệp hợp lệ trả metadata/ID. Tệp vượt giới hạn, sai loại và tải tệp của người khác bị chặn. Ghi metadata lỗi được xử lý không để tệp vô chủ. | Chưa làm |
| T-057 | TV4 | T-056 | Thêm chọn tệp CV/minh chứng vào hồ sơ và nhật ký. | Thấy tên và dung lượng trước khi gửi, tải lại được tệp hợp lệ. Tệp bị từ chối hiện lý do và giữ nội dung form. | Chưa làm |
| T-058 | TV3 | T-049 | Tạo bảng thông báo theo người nhận và khóa chống trùng sự kiện. | Hai người nhận đánh dấu đọc độc lập. Xử lý lại cùng sự kiện không tạo bản thứ hai cho cùng người. | Chưa làm |
| T-059 | TV2 | T-058 | Sinh thông báo mở kỳ, gần hạn, quyết định hồ sơ, phản hồi và kết quả. Cấp API đọc. | Dữ liệu mẫu kích hoạt đủ năm sự kiện. Chạy bộ nhắc gần hạn hai lần chỉ báo một lần, người khác không đọc/đánh dấu thay được. | Chưa làm |
| T-060 | TV4 | T-059 | Làm danh sách thông báo, bộ đếm chưa đọc và mở đối tượng liên quan. | Đánh dấu đọc làm giảm bộ đếm, đăng nhập lại giữ kết quả, chọn thông báo mở đúng hồ sơ/đợt. | Chưa làm |
| T-061 | TV3 | T-049 | Viết truy vấn tổng hợp theo kỳ, đơn vị, trạng thái hồ sơ/đợt và kết quả. | Bộ số liệu tay có hai khoa và nhiều mục nhật ký cho một đợt. Tổng theo từng bộ lọc khớp, không đếm lặp khi nối bảng. | Chưa làm |
| T-062 | TV2 | T-061 | Cấp API báo cáo giới hạn theo quyền quản lý. | Cùng bộ lọc, cán bộ chỉ nhận số liệu khoa mình, quản trị có số tổng phù hợp, kỳ trống trả tổng bằng 0. | Chưa làm |
| T-063 | TV4 | T-062 | Làm màn hình báo cáo theo kỳ và đơn vị. | Đổi bộ lọc cập nhật tổng và phân bố trạng thái/điểm khớp API. Kỳ trống có thông báo rõ. | Chưa làm |
| T-064 | TV1 | T-052, T-054 | Nghiệm thu quyền người hướng dẫn và quản trị. | Biên bản có ca đổi phân công, tài khoản bị khóa giữa phiên, quản trị xem lịch sử và bị chặn khi sửa điểm. | Chưa làm |
| T-065 | TV1 | T-057 | Nghiệm thu tệp với hai người dùng. | Đính kèm và tải lại đúng nội dung. Ghi kết quả ca sát giới hạn kích thước, sai loại và truy cập chéo. | Chưa làm |
| T-066 | TV1 | T-060 | Nghiệm thu thông báo theo sự kiện và người nhận. | Hai sinh viên và một cán bộ nhận đúng danh sách kỳ vọng. Đọc ở tài khoản thứ nhất giữ nguyên bộ đếm tài khoản thứ hai. | Chưa làm |
| T-067 | TV1 | T-063 | Nghiệm thu số liệu báo cáo theo bộ lọc và khoa. | Đính kèm bảng tính tay, phản hồi API và ảnh WPF cho cùng bộ lọc, gồm kỳ trống và khoa khác. | Chưa làm |
