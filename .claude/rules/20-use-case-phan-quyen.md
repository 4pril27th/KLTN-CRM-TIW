# Use case, tác nhân và phân quyền
(Khóa luận mục 3.1.2, 3.1.3a, 3.2.2–3.2.4; Hình 3.2–3.7; Bảng 3.1–3.14)

## Tác nhân → vai trò trong hệ thống
| Tác nhân trong sơ đồ UC | Mã vai trò | Ghi chú |
|---|---|---|
| Ban Giám đốc | `BGD` | toàn hệ thống; riêng UC_04 Quản lý cơ sở, quản lý danh mục nguồn lead (UAT_34) |
| Quản lý cơ sở | `QLCS` | giới hạn trong cơ sở của mình |
| Tư vấn viên | `TVV` | chỉ lead mình phụ trách |
| Nhân viên CSKH & quản lý lớp học | `CSKH` | khách hàng, học viên, ghi danh, lớp học, yêu cầu hỗ trợ, tri ân của cơ sở mình |

- Quyền phải kiểm tra ở **cả hai nơi**:
  - controller, bằng `[Authorize(Roles = ...)]`;
  - service, bằng phạm vi dữ liệu `UserScope`.
- Gõ thẳng URL của chức năng không thuộc vai trò phải bị chặn (UAT_03).
- Thanh điều hướng chỉ hiện các mục của vai trò đang đăng nhập.

## Đặc tả UC phải giữ đúng
- **UC_01 Đăng nhập** (Bảng 3.1)
  - Sau khi đăng nhập, xác định vai trò và cơ sở rồi chuyển tới màn hình của vai trò đó.
  - Sai tài khoản hoặc mật khẩu: báo chung "Đăng nhập không thành công", không nói rõ sai phần nào, và không tạo phiên.
  - Giới hạn số lần nhập sai (mặc định 5 lần, khóa tạm thời).
  - Không ghi nhớ đăng nhập; mỗi lần mở lại app đều phải đăng nhập lại:
    - cookie đăng nhập là cookie phiên (đóng trình duyệt là mất);
    - phiên cấp trước lần khởi động server hiện tại bị từ chối (claim `tiw:khoidong`);
    - `Mo-TIW-CRM.cmd` mở `/TaiKhoan/DangNhap?moLai=1`, bỏ phiên cũ còn sót trong trình duyệt.
  - Luồng phụ 1 — Quên mật khẩu: nhập SĐT đã đăng ký, nhận liên kết đặt lại, nhập mật khẩu mới và xác nhận.
  - Luồng phụ 2 — Đổi mật khẩu:
    - bắt buộc ở lần đăng nhập đầu tiên, hoặc tự mở từ trang cá nhân;
    - kiểm tra mật khẩu hiện tại đúng;
    - mật khẩu mới **≥ 8 ký tự, có cả chữ và số**, và khớp ô xác nhận.
- **UC_02 Đăng xuất:** hủy phiên rồi về trang đăng nhập.
- **UC_03 Quản lý người dùng** (BGD toàn hệ thống, QLCS trong cơ sở)
  - Tạo tài khoản: hệ thống sinh tài khoản và mật khẩu tạm, đặt cờ `BatBuocDoiMatKhau`.
  - Trùng SĐT, tên tài khoản hoặc CCCD thì báo lỗi.
  - "Xóa" là **vô hiệu hóa** (khóa) sau khi người dùng xác nhận, không xóa vật lý; lead và lịch sử chăm sóc của người đó được giữ nguyên.
  - Đổi vai trò có hiệu lực ở lần đăng nhập sau; chức năng của vai trò cũ không còn truy cập được (UAT_32).
- **UC_04 Quản lý cơ sở** (chỉ BGD): xem, thêm, sửa tên và địa chỉ cơ sở.
- **UC_05 Quản lý khóa học** (BGD/QLCS): thêm, sửa tên khóa học và học phí.
- **UC_06 Chính sách tri ân** (BGD/QLCS)
  - Thêm hoặc sửa chương trình: tên, điều kiện áp dụng, mô tả, trạng thái.
  - Chương trình là căn cứ để CSKH áp dụng.
- **UC_07 Quản lý lead** (TVV)
  - Danh sách lead được phân kèm điểm dự đoán, mặc định **sắp theo điểm giảm dần**.
  - Lọc theo trạng thái, nguồn, mức điểm; tìm theo tên hoặc một phần SĐT.
  - Tạo mới:
    - ghi đồng thời `Lead` và `ChiTietLead` trong một giao dịch;
    - trạng thái ban đầu "Mới";
    - gán cho TVV đang đăng nhập và cơ sở của TVV.
  - Trùng SĐT: không tạo bản ghi, hiện thông tin lead trùng và TVV đang phụ trách.
  - Học viên dưới 18 tuổi: hiện cảnh báo.
  - Cập nhật: kiểm tra dữ liệu, tính lại các đặc trưng dẫn xuất.
  - Chuyển đổi (Hình 3.7):
    1. Kiểm tra trạng thái cho phép: chỉ "Đang tư vấn" và "Đã hẹn test". Lead "Đã chuyển đổi" hoặc "Rời bỏ" bị từ chối và không phát sinh học viên.
    2. Xác nhận khóa học và bổ sung thông tin.
    3. Học viên **từ đủ 18 tuổi**: chính học viên là khách hàng, quan hệ "Bản thân".
    4. Học viên **dưới 18 tuổi**: bắt buộc có người bảo hộ (Cha, Mẹ hoặc Người giám hộ) từ đủ 18 tuổi làm khách hàng.
    5. Tạo hoặc liên kết `KhachHang`, tạo `HocVien` liên kết lead gốc, rồi đặt lead "Đã chuyển đổi".
    6. Chốt đặc trưng (giữ `NgayCapNhat`).
    7. **Thông báo cho CSKH**: học viên mới xuất hiện trong danh sách "Học viên mới chờ xếp lớp".
- **UC_08 Ghi nhận lịch sử chăm sóc** (TVV)
  - Hình thức: Gọi điện, Nhắn tin hoặc Gặp trực tiếp. Kết quả chọn từ danh sách gợi ý.
  - Các trường bắt buộc phải đủ mới được lưu.
  - Trong cùng giao dịch:
    - thêm bản ghi lịch sử;
    - chuyển trạng thái nếu kết quả làm lead đổi giai đoạn ("Mới" → "Đang tư vấn"; kết quả "Đã hẹn test" → "Đã hẹn test");
    - tính lại `SoLanTuongTac`, `SoNgayTuLanTuongTacGanNhat`, `NgayCapNhat`.
- **UC_09 Tra cứu** học viên, khách hàng, khóa học (TVV): chỉ đọc. Không có kết quả thì hiện đúng câu **"Không tìm thấy kết quả phù hợp"**.
- **UC_10 Quản lý khách hàng** (CSKH)
  - Danh sách theo cơ sở, xem chi tiết, sửa thông tin.
  - Luồng phụ tri ân:
    1. Hệ thống gợi ý khách hàng đủ điều kiện kèm chương trình phù hợp.
    2. CSKH ghi nhận việc tri ân.
    3. Khi hoàn thành, trạng thái là "Hoàn thành".
- **UC_11 Quản lý học viên** (CSKH): danh sách theo cơ sở; cập nhật thông tin và trạng thái học (Đang học, Đã hoàn thành, Bảo lưu).
- **UC_12 Quản lý ghi danh** (CSKH)
  - Ghi danh: kiểm tra sĩ số còn trống; ngày đăng ký là thời điểm tạo; trạng thái thanh toán ban đầu "Chưa thanh toán".
  - Cập nhật thanh toán: "Thanh toán một phần" hoặc "Đã thanh toán".
  - Lớp đủ sĩ số: không cho ghi danh và **gợi ý lớp khác cùng khóa học**.
- **UC_13 Quản lý lớp học** (CSKH): danh sách lớp của cơ sở; tạo và cập nhật lớp.
- **UC_14 Quản lý yêu cầu hỗ trợ** (CSKH)
  - Trạng thái: Mới → Đang xử lý → Đã giải quyết.
  - "Nhận xử lý" gán người xử lý.
  - Mỗi bước ghi `LichSuXuLyYeuCau`.
  - Khi "Đã giải quyết" thì ghi ngay `NgayGiaiQuyet`.
  - Yêu cầu chưa giải quyết từ 3 ngày trở lên được gắn nhãn quá hạn.

## Pipeline lead (3.1.3a)
`Mới → Đang tư vấn → Đã hẹn test → Đã chuyển đổi | Rời bỏ`
- "Đã chuyển đổi" và "Rời bỏ" là trạng thái kết thúc.
- "Đã chuyển đổi" chỉ đạt được qua luồng chuyển đổi (UC_07 luồng phụ 3), không chọn trực tiếp.
- Khi lead kết thúc, `ChiTietLead.NgayCapNhat` được giữ cố định (dữ liệu huấn luyện).

## Yêu cầu chức năng bổ sung (3.1.3a)
- Nhắc lịch tái liên hệ: lead đang xử lý quá 3 ngày chưa tương tác, hoặc có kết quả "Cần gọi lại", được nhắc trên Tổng quan của TVV.
- Báo cáo - thống kê:
  - số lead và tỷ lệ chuyển đổi theo kênh, theo TVV, theo thời gian (BC_01–03);
  - chỉ số kinh doanh (doanh thu, số khóa học bán được) trong tháng hoặc kỳ, hiển thị trên Tổng quan của quản lý.

## Sơ đồ tuần tự "Xem điểm dự đoán" (Hình 3.6)
1. TVV mở danh sách lead.
2. Business truy vấn DB.
3. Tổng hợp đặc trưng của lead (tính lại nếu cũ).
4. Gửi tới `POST /predict`.
5. Nhận xác suất (0–100), lưu `DiemDuDoan` và `NgayDuDoan` (ghi đè).
6. Trả danh sách sắp theo điểm.

Luồng ngoại lệ: dịch vụ lỗi → hiển thị danh sách không kèm điểm, kèm thông báo.
