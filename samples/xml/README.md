# Bộ tệp mẫu XML & XSD (SSI-04 — S01, S02, S03)

Thư mục này chứa bộ tệp chuẩn phục vụ kiểm thử và bảo vệ đồ án theo yêu cầu mục **II (XML and XSD)** và **V (Required Deliverables)**:

1. `internship-record.xsd` — Lược đồ XSD chuẩn (`urn:sims:internship-record:v1`) kiểm tra định danh sinh viên, chương trình đào tạo, doanh nghiệp, kỳ thực tập, vị trí và 2 người hướng dẫn.
2. `valid-placement.xml` — Tệp XML hợp lệ; khi gửi tới `POST /api/v1/xml/placements/import-file` (hoặc nút **Nhập XML** trên Web), hệ thống xác thực thành công và tạo nguyên tử toàn bộ bản ghi liên quan (`201 Created`).
3. `invalid-xsd-missing-fields.xml` — Tệp XML sai cấu trúc XSD (mã SV sai regex, email sai định dạng, thiếu phần tử bắt buộc) → bị chặn trước khi ghi DB (`400 Bad Request`, `xml_xsd_validation_failed`).
4. `invalid-business-dates.xml` — Tệp XML đúng cấu trúc XSD nhưng sai logic ngày (`StartDateUtc > EndDateUtc`) → bị chặn trước khi ghi DB (`400 Bad Request`, `xml_invalid_dates`, không lưu dở dang).
