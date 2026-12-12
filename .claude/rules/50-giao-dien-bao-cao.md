# Giao diện và báo cáo
(Khóa luận mục 3.5.1.3–3.5.1.4; Hình 3.21–3.30)

## Màn hình chính phải có (Hình 3.21–3.27)
- **Đăng nhập** (3.21): ô tài khoản và mật khẩu, nút "Đăng nhập", liên kết "Quên mật khẩu". Không có "Ghi nhớ đăng nhập" (xem UC_01 trong `20-use-case-phan-quyen.md`).
- **Tổng quan TVV** (3.22):
  - phễu theo trạng thái;
  - "Lead ưu tiên liên hệ hôm nay" gồm các lead đang xử lý chưa được liên hệ trong hôm nay:
    - lead mới tạo chưa từng liên hệ luôn đứng đầu, lead chờ lâu nhất trước (tối đa 10 dòng, còn nữa thì có dòng "Còn N lead mới chưa liên hệ khác" dẫn tới danh sách lọc "Chưa liên hệ");
    - sau đó là lead đã từng liên hệ, xếp theo điểm dự đoán giảm dần (6 dòng);
    - dưới tên lead hiển thị SĐT dạng che (có nút xem) và kênh tiếp cận, để TVV liên hệ nhanh; cột tương tác ghi "Chưa liên hệ · Tạo …" với lead chưa từng liên hệ;
  - lead cần tái liên hệ (quá 3 ngày hoặc "Cần gọi lại").
- **Lead của tôi** (3.23):
  - thẻ trạng thái kèm số lượng;
  - lọc theo nguồn và mức điểm; ô tìm kiếm (tên, một phần SĐT);
  - mặc định sắp theo điểm giảm dần;
  - phân trang dạng `« ‹ 1 2 3 … n-1 n › »`.
- **Tạo lead mới** (3.24):
  - lựa chọn "Người liên hệ là phụ huynh";
  - họ tên và ngày sinh học viên;
  - nguồn, kênh, đối tượng, band hiện tại, band mục tiêu, thời hạn thi;
  - cảnh báo khi học viên dưới 18 tuổi;
  - lỗi hiển thị **tại từng trường**, dữ liệu đã nhập ở các trường khác được giữ nguyên.
- **Xem điểm dự đoán** (3.25): xem `40-mo-hinh-du-doan.md`.
- **Yêu cầu hỗ trợ** (3.26):
  - ba cột Mới, Đang xử lý, Đã giải quyết;
  - chỉ số tổng hợp, có "Quá hạn 3 ngày";
  - mỗi thẻ hiển thị mã, thời điểm ghi nhận, học viên, nội dung, người xử lý;
  - lọc theo người xử lý;
  - nhãn quá hạn kèm số ngày;
  - yêu cầu đã giải quyết hiển thị thời gian xử lý (số ngày).
- **Hoạt động tri ân** (3.27):
  - "Hoạt động đã thực hiện", lọc theo loại;
  - chỉ số hoạt động trong tháng;
  - khung "Cần tri ân sắp tới" ưu tiên ngày gần nhất; nút "Ghi nhận" mở form với khách hàng đã chọn sẵn.
- Tổng quan quản lý có chỉ số kinh doanh (doanh thu, số khóa học bán được) theo tháng.

## Quy ước chung
- Thanh điều hướng hiển thị họ tên và vai trò người dùng (UAT_01).
- Số điện thoại hiển thị dạng che (`09xx xxx 123`), có nút hình con mắt để xem đủ.
  - Lead: TVV phụ trách và quản lý được xem.
  - Khách hàng: CSKH và quản lý được xem. TVV luôn thấy dạng che.
- Ngày theo `dd/MM/yyyy`, kể cả ô nhập ngày.
- Danh sách rỗng hiển thị một dòng thông báo. Với tra cứu thì dùng câu "Không tìm thấy kết quả phù hợp".

## Báo cáo (Hình 3.28–3.30)
- Chỉ BGD và QLCS xem được. QLCS bị giới hạn trong cơ sở của mình; BGD chọn được cơ sở hoặc toàn hệ thống.
- Kỳ báo cáo là tháng/năm.
- Mỗi báo cáo có:
  - phần đầu: đơn vị, địa chỉ, "Mẫu số BC-0x – CRM", tiêu đề, kỳ, đơn vị tính;
  - phần ký tên: Người lập biểu, Trưởng bộ phận tuyển sinh, Ban giám đốc;
  - ghi chú;
  - nút In / Lưu PDF.
- **Kỳ chưa phát sinh dữ liệu** (UAT_30): hiển thị thông báo "Không có dữ liệu trong khoảng thời gian đã chọn". Không báo lỗi và không hiển thị bảng số liệu toàn số 0.

### BC_01 — Tình hình tiếp nhận và chuyển đổi lead
- Cột: kỳ này và kỳ trước.
- I. Tiếp nhận lead theo nguồn: mã 110, 120… cộng lại thành **100 = tổng lead tiếp nhận**.
- II. Trạng thái xử lý hiện tại: mã 210… cộng lại thành **200**. Bắt buộc **200 = 100**.
- III. Chỉ số hiệu quả: tỷ lệ chuyển đổi = số đã chuyển đổi / tổng lead × 100.

### BC_02 — Kết quả làm việc của tư vấn viên
- Mỗi TVV một dòng, gồm các cột:
  - lead được phân;
  - số lần tương tác trong kỳ;
  - đã chuyển đổi;
  - tỷ lệ chuyển đổi tháng này và tháng trước;
  - số lead quá 3 ngày chưa tương tác.
- **Dòng TỔNG CỘNG = tổng các dòng.**

### BC_03 — Kết quả dự đoán theo mức điểm
- I. Phân bổ theo mức Cao (110), Trung bình (120), Thấp (130), cộng lại thành **100 = tổng lead trong kỳ**. Mỗi mức có tỷ lệ chuyển đổi thực tế.
- II. Lead mức cao cần theo dõi:
  - 210: đang tư vấn hoặc đã hẹn test;
  - 220: đã rời bỏ;
  - 230: quá 3 ngày chưa tương tác.
- III. Thông tin mô hình:
  - 310: phiên bản;
  - 320: lịch cập nhật (06:00 hằng ngày);
  - 330: thời điểm cập nhật gần nhất.

## Cảnh báo, xác nhận và lỗi nhập liệu
- Không dùng `confirm()`, `alert()`, `prompt()` hay bong bóng kiểm tra mặc định của trình duyệt ("Please fill out this field").
- **Xác nhận thao tác:** khai báo bằng thuộc tính, `wwwroot/js/site.js` tự dựng hộp xác nhận riêng:
  - `data-confirm="nội dung"` trên `<form>` hoặc trên nút submit (nút ưu tiên hơn form);
  - `data-confirm-title`, `data-confirm-ok` (nhãn nút đồng ý), `data-confirm-note` (ghi chú phụ);
  - `data-confirm-tone="danger"` cho thao tác khó hoàn tác (khóa hoặc vô hiệu hóa tài khoản, hủy yêu cầu): biểu tượng và nút đỏ, con trỏ mặc định ở "Quay lại";
  - ô chọn tự gửi form: `<select data-confirm-change="...{gia_tri}...">`, kèm `data-confirm-danger-if="A|B"` và `data-confirm-danger-note` cho các lựa chọn nguy hiểm (ví dụ "Rời bỏ").
  - "Quay lại", phím Esc hoặc bấm ra vùng tối đều là hủy; ô chọn trở về giá trị cũ.
- **Lỗi nhập liệu phía trình duyệt:** form không có `novalidate` được `site.js` tự kiểm tra khi gửi:
  - báo lỗi tiếng Việt ngay dưới từng ô (`.field-error.loi-client`), ô viền đỏ;
  - từ 2 lỗi trở lên thì có khung tổng hợp "Chưa thể <nhãn nút>. Còn N mục cần kiểm tra lại";
  - sửa xong ô nào thì lỗi ô đó tự mất.
- Form có `novalidate` (tạo/sửa lead, chuyển đổi, tạo/sửa người dùng) do máy chủ kiểm tra và báo lỗi từng trường; giữ nguyên dữ liệu đã nhập (UAT_09).
