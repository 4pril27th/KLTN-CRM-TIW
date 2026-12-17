# Giao diện và báo cáo
(Khóa luận mục 3.5.1.3–3.5.1.4; Hình 3.21–3.31)

## Màn hình chính phải có (khóa luận minh họa 8 màn hình ở Hình 3.21–3.28; các màn hình không có hình riêng vẫn phải có)
- **Đăng nhập** (3.21): ô tài khoản và mật khẩu, nút "Đăng nhập", liên kết "Quên mật khẩu". Không có "Ghi nhớ đăng nhập" (xem UC_01 trong `20-use-case-phan-quyen.md`).
- **Tổng quan TVV** (3.22):
  - phễu theo trạng thái;
  - "Lead ưu tiên liên hệ hôm nay (N)" hiển thị **toàn bộ** lead đang xử lý chưa được liên hệ trong hôm nay (không cắt bớt; bảng cuộn, tiêu đề cột cố định):
    - xếp theo cột "Chưa liên hệ" (số ngày từ lần tương tác gần nhất, hoặc từ ngày tạo nếu chưa liên hệ lần nào) giảm dần, cùng số ngày thì theo điểm dự đoán giảm dần; từ 3 ngày trở lên tô cảnh báo;
    - dưới tên lead hiển thị SĐT dạng che (có nút xem) và kênh tiếp cận, để TVV liên hệ nhanh; cột tương tác ghi "Chưa liên hệ · Tạo …" với lead chưa từng liên hệ;
  - lead cần tái liên hệ (quá 3 ngày hoặc "Cần gọi lại").
- **Lead của tôi** (3.23):
  - thẻ trạng thái kèm số lượng;
  - lọc theo nguồn và mức điểm; ô tìm kiếm (tên, một phần SĐT);
  - mặc định sắp theo điểm giảm dần;
  - bấm **tên lead** mở trang chi tiết lead (`/Lead/ChiTiet/{ma}`); bấm vùng khác của dòng mở khung thông tin bên phải (`?chon=`);
  - phân trang dạng `« ‹ 1 2 3 … n-1 n › »`.
- **Tạo lead mới** (3.24) — mở bằng nút "Tạo lead mới" trên trang "Lead của tôi" (thanh điều hướng không có mục riêng):
  - lựa chọn "Người liên hệ là phụ huynh";
  - họ tên và ngày sinh học viên;
  - nguồn, kênh, đối tượng, band hiện tại, band mục tiêu, thời hạn thi;
  - ô "Khách hàng quay lại" bị khóa, tự tick khi họ tên + SĐT trùng khách hàng/lead cũ (kèm dòng mô tả khách hàng trùng); chỉ trùng SĐT (khác họ tên) thì hiện cảnh báo trùng số điện thoại dưới ô SĐT;
  - mục "Khóa học và lớp học dự kiến": khóa học bắt buộc; ô lớp chỉ hiện lớp của khóa đã chọn, mỗi lớp ghi "(sĩ số x/y)", lớp kín chỗ bị khóa;
  - cảnh báo khi học viên dưới 18 tuổi;
  - lỗi hiển thị **tại từng trường**, dữ liệu đã nhập ở các trường khác được giữ nguyên.
- **Chi tiết lead**: dòng "Khách hàng quay lại" ghi bằng chữ **Có / Không**, không hiện ô tick (ô tick khóa chỉ có ở form tạo lead).
- **Sửa người dùng** (BGD/QLCS): có ô "Tên tài khoản" điền sẵn tên hiện tại, sửa được; trùng hoặc sai định dạng thì báo lỗi tại ô.
- **Xem điểm dự đoán** (3.25): xem `40-mo-hinh-du-doan.md`.
- **Yêu cầu hỗ trợ** (3.27):
  - ba cột Mới, Đang xử lý, Đã giải quyết;
  - chỉ số tổng hợp, có "Quá hạn 3 ngày";
  - mỗi thẻ hiển thị mã, thời điểm ghi nhận, học viên, nội dung, người xử lý;
  - lọc theo người xử lý;
  - nhãn quá hạn kèm số ngày;
  - yêu cầu đã giải quyết hiển thị thời gian xử lý (số ngày).
- **Hoạt động tri ân**:
  - "Hoạt động đã thực hiện", lọc theo loại;
  - chỉ số hoạt động trong tháng;
  - khung "Cần tri ân sắp tới" ưu tiên ngày gần nhất; nút "Ghi nhận" mở form với khách hàng đã chọn sẵn.
- Tổng quan quản lý có chỉ số kinh doanh (doanh thu, số khóa học bán được) theo tháng.
- **Chuyển đổi lead** (3.26): mục "Thanh toán học phí" (học phí khóa học, ô tick bắt buộc "Đã thanh toán toàn bộ học phí"); nút "Xác nhận thanh toán và chuyển đổi".
- **Chi tiết học viên** (CSKH): học viên đang học / bảo lưu có form "Chuyển lớp cùng khóa"; học viên đã hoàn thành có form "Ghi danh lớp mới" (chọn khóa học rồi lớp, ô tick "Đã thanh toán", hiện học phí).
- **Ghi danh** (CSKH): nút "Ghi danh mới" mở hộp thoại gõ tên học viên có gợi ý (tên · mã học viên · SĐT · trạng thái, lớp), chọn khóa học rồi lớp, ô tick "Đã thanh toán". Danh sách chỉ hiện nhãn thanh toán, không còn bộ lọc hay ô đổi tình trạng thanh toán.
- **Chương trình tri ân** (CSKH, TVV): mục riêng trên thanh điều hướng, danh mục chỉ để xem (không có nút sửa, form thêm).
- **Tổng quan CSKH**: yêu cầu hỗ trợ của chính nhân viên đó và khung "Học viên mới ghi danh" (band, lớp, thanh toán). Danh sách học viên có thẻ "Học viên mới (7 ngày)" và cột band hiện tại.
- **Thông báo**: chuông trên thanh trên cùng hiện số chưa đọc, danh sách thông báo mới nhất, "Đánh dấu đã đọc", "Xem tất cả" (`/ThongBao`), phần "Việc cần làm".
- **Điều chuyển** (QLCS, 3.28): nút "Điều chuyển tư vấn viên" trên chi tiết lead (hộp thoại chọn TVV); bảng "Điều chuyển xử lý yêu cầu" dưới bảng yêu cầu hỗ trợ; ô chọn CSKH trên chi tiết yêu cầu. Ban Giám đốc không có các mục này: "Lead toàn hệ thống" và "Yêu cầu hỗ trợ" chỉ để xem và tra cứu (không có nút "Tạo lead & phân công").
- **Phân tích** (`/PhanTich`, UC_16): KPI có so sánh kỳ trước (▲/▼ %), biểu đồ cột 6 tháng (SVG, một trục, chú giải khi ≥ 2 chuỗi, rê chuột xem số, "Xem bảng số liệu"), thanh ngang phân bổ. Màu chuỗi `#00897b` / `#d28e05` (đã kiểm tra mù màu).
- Logo The IELTS Workshop (`wwwroot/img/logo-tiw.svg`, `logo-tiw-mark.svg`) ở thanh điều hướng, trang đăng nhập và favicon.

## Danh sách tổng, bộ lọc chung, chọn kỳ, thẻ chỉ số
- **Danh sách tổng** của Ban Giám đốc (lead toàn hệ thống, khách hàng, học viên, lớp học, ghi danh, yêu cầu hỗ trợ, tri ân, người dùng) có **cột "Cơ sở"**.
- Các danh sách này dùng **một bộ lọc chung** `Views/Shared/_BoLocChung.cshtml` (tham số `coSo`, `nv`, `tu`, `den`; lớp `BoLoc`): cơ sở (chỉ BGD), nhân viên phụ trách (TVV cho lead/khách hàng/học viên/ghi danh, CSKH cho yêu cầu hỗ trợ/tri ân), khoảng ngày. Đổi cơ sở thì xóa lựa chọn nhân viên; BGD chưa chọn cơ sở thì nhân viên nhóm theo cơ sở.
- **Phân tích giữa các cơ sở không tính Văn phòng Trung tâm** (`db.CoSoKinhDoanh()`): tổng quan "Theo cơ sở", phân tích công ty, BC_05, ô chọn cơ sở của báo cáo/phân tích/bộ lọc. Danh sách người dùng vẫn lọc được Văn phòng Trung tâm.
- **Chọn kỳ theo dạng "Từ ngày … đến ngày …"** (`_KhoangNgay`, tham số `tu`/`den`, cả hai ngày đều tính; đường dẫn cũ `thang`/`nam` vẫn nhận). Mặc định tháng hiện tại. Kỳ so sánh là kỳ liền trước cùng số ngày, chọn trọn tháng thì so với tháng trước. Tiêu đề cột dùng `KyBaoCao.TenNgan` ("Tháng 11/2026" hoặc "01/11 - 15/11/2026").
- **Mọi thẻ chỉ số (KPI) bấm được** và mở danh sách tương ứng đã lọc (`Ui.Kpi(..., href:)` hoặc `<a class="kpi">`), ví dụ lead đang xử lý → `/Lead?TrangThai=dangxuly`, cần liên hệ hôm nay → `TuongTac=chuahomnay`, chuyển đổi → `TrangThai=Đã chuyển đổi&TheoNgay=chot&tu&den`, doanh thu → `/GhiDanh?tu&den`, yêu cầu mở → `/YeuCau?tt=mo`.
- Ban Giám đốc **không có mục "Điểm dự đoán"** (`/DuDoan` chỉ cho TVV, QLCS); điểm vẫn hiện trong danh sách lead và BC_03.

## Quy ước chung
- Thanh điều hướng hiển thị họ tên và vai trò người dùng (UAT_01).
- Số điện thoại hiển thị dạng che (`09xx xxx 123`), có nút hình con mắt để xem đủ.
  - Lead: TVV phụ trách và quản lý được xem.
  - Khách hàng: mọi vai trò được bấm xem trong phạm vi khách hàng được xem (TVV, CSKH, QLCS: khách hàng của cơ sở; BGD: toàn bộ).
- Ngày theo `dd/MM/yyyy`, kể cả ô nhập ngày.
- Danh sách rỗng hiển thị một dòng thông báo. Với tra cứu thì dùng câu "Không tìm thấy kết quả phù hợp".

## Báo cáo (Hình 3.29–3.31)
- Chỉ BGD và QLCS xem được. QLCS bị giới hạn trong cơ sở của mình; BGD chọn được cơ sở hoặc toàn hệ thống.
- Ba báo cáo trong khóa luận (BC_01–BC_03) và ba báo cáo bổ sung cho Ban Giám đốc, chỉ có trong ứng dụng (BC_04–BC_06, không thêm vào khóa luận).
- Kỳ báo cáo chọn theo dạng "từ ngày … đến ngày …" (xem mục trên).
- Báo cáo chừa khoảng trắng dưới mỗi chức danh để ký (`.report .sign > div` cao tối thiểu 120px, không ngắt trang giữa phần ký).
- BC_05 (11 cột) dùng khổ rộng `.report-rong`, chữ nhỏ hơn và in khổ A4 ngang, không tràn khỏi trang.
- Mỗi báo cáo có:
  - phần đầu: đơn vị, địa chỉ, "Mẫu số BC-0x – CRM", tiêu đề, kỳ, đơn vị tính;
  - phần ký tên: Người lập biểu, Trưởng bộ phận tuyển sinh (BC_04, BC_05: Kế toán trưởng; BC_06: Trưởng bộ phận CSKH), Ban giám đốc;
  - ghi chú;
  - nút **Tải PDF** (`data-tai-pdf`, dựng PDF ngay trong trình duyệt bằng `wwwroot/lib/html2pdf`, tải về mục Tải xuống của trình duyệt với tên `BC-0x_<cơ sở>_<dd-MM-yyyy>_<dd-MM-yyyy>.pdf`; BC_05 khổ ngang) và nút **In** (`data-in-trang`).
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

### BC_04 — Doanh thu (bổ sung)
- Doanh thu = học phí (`KhoaHoc.DonGia`) của các lượt ghi danh có ngày đăng ký trong kỳ, tại lớp thuộc cơ sở báo cáo. Cột kỳ này / kỳ trước.
- I. Theo khóa học 110, 120… → **100**. II. Theo loại ghi danh 210 (học viên mới ghi danh lần đầu - chuyển đổi lead), 220 (học viên cũ học tiếp khóa mới) → **200 = 100** (mọi lượt ghi danh đều đã thanh toán toàn bộ).
- III. 310 lượt ghi danh = 311 (học viên mới ghi danh lần đầu) + 312 (học viên cũ học tiếp khóa mới); 320 doanh thu bình quân = 100 / 310. Chuyển lớp cùng khóa không tạo lượt ghi danh mới nên không được tính lại.

### BC_05 — Kết quả kinh doanh theo cơ sở (bổ sung, chỉ BGD)
- Mỗi cơ sở kinh doanh một dòng (không tính văn phòng trung tâm): lead tiếp nhận, đã chuyển đổi, tỷ lệ, lượt ghi danh, doanh thu kỳ này / kỳ trước, tăng giảm %, tỷ trọng doanh thu, học viên đang học.
- **Dòng TỔNG CỘNG = tổng các dòng**; tỷ trọng cộng lại 100%. QLCS mở báo cáo này bị chặn.

### BC_06 — Chăm sóc khách hàng (bổ sung)
- Theo khách hàng của cơ sở (có học viên hoặc lead tại cơ sở).
- I. Yêu cầu tiếp nhận trong kỳ theo trạng thái hiện tại 110/120/130 → **100**. II. 210 giải quyết trong kỳ, 220 thời gian xử lý trung bình, 230 tỷ lệ giải quyết trong 3 ngày, 240 tồn cuối kỳ, 241 trong đó quá hạn.
- III. Lượt tri ân theo hoạt động 310… → **300**. IV. 410 khách hàng mới, 420 khách hàng được tri ân, 430 khách hàng gửi yêu cầu.

## Cảnh báo, xác nhận và lỗi nhập liệu
- Không dùng `confirm()`, `alert()`, `prompt()` hay bong bóng kiểm tra mặc định của trình duyệt ("Please fill out this field").
- **Mọi thao tác thêm, sửa, xóa (vô hiệu hóa) hoặc đổi trạng thái bản ghi phải hỏi xác nhận trước khi gửi** (form tạo/sửa lead, ghi nhận tương tác, chuyển đổi, ghi danh, thanh toán, khách hàng, học viên, lớp, khóa học, cơ sở, nguồn lead, người dùng, yêu cầu hỗ trợ, tri ân, chương trình tri ân). Hộp xác nhận nêu rõ bản ghi bị tác động.
- **Xác nhận thao tác:** khai báo bằng thuộc tính, `wwwroot/js/site.js` tự dựng hộp xác nhận riêng (chạy sau bước kiểm tra lỗi nhập liệu phía trình duyệt):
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
