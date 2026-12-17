# Kiểm thử
(Khóa luận mục 3.5.2; Bảng 3.47–3.54)

## Ba cấp độ, đều phải có và phải đạt
- **Đơn vị** (xUnit, `tests/TIW.Crm.Tests/KiemThuDonVi.cs`):
  - UT_01: học viên 20 tuổi chính là khách hàng ("Bản thân");
  - UT_02: học viên 15 tuổi thì người liên hệ (phụ huynh) là khách hàng;
  - UT_03: chuyển "Đang tư vấn" → "Đã chuyển đổi" (đã chọn lớp, đã thanh toán) sinh `HocVien`, `KhachHang`, `GhiDanh`; CSKH nhận thông báo;
  - UT_04: chưa tick "Đã thanh toán" bị từ chối tại ô thanh toán, không sinh dữ liệu; tick "Đã thanh toán" thì chuyển đổi được, ghi danh "Đã thanh toán";
  - UT_05: lớp kín chỗ bị từ chối khi chuyển đổi (gợi ý lớp cùng khóa còn chỗ); tạo lead thiếu khóa học hoặc chọn lớp kín chỗ báo lỗi tại ô;
  - UT_06: danh sách ưu tiên liên hệ gồm toàn bộ lead chưa liên hệ hôm nay, theo số ngày chưa liên hệ giảm dần rồi theo điểm;
  - UT_07: trùng họ tên + SĐT với lead cũ thì đánh dấu khách hàng quay lại (`ChiTietLead.KhachHangQuayLai`); khác họ tên thì không nhưng có cảnh báo trùng SĐT; mã khách hàng do trình duyệt gửi bị bỏ qua;
  - UT_08: QLCS điều chuyển lead và yêu cầu hỗ trợ: người mới phụ trách, người cũ mất quyền, cả hai nhận thông báo; chuyển cho chính người đang phụ trách bị báo lỗi.
  - Bổ sung (UC_03, Hình 3.7): khóa tài khoản còn lead đang xử lý mà chưa chọn người nhận thì bị chặn; chọn sai vai trò bị từ chối; chọn đúng thì lead mở được chuyển, lead đã kết thúc giữ nguyên, người nhận có thông báo.
  - Bổ sung (UC_03): sửa tên tài khoản trùng người khác hoặc sai định dạng bị từ chối tại ô `TaiKhoan`, tên cũ giữ nguyên; tên hợp lệ được lưu chữ thường; giữ nguyên tên của chính mình không bị coi là trùng.
  - Bổ sung (đặc trưng liên lạc): `DacTrungLienLac` khớp công thức Python (bỏ lần tương tác chốt, đếm không nghe máy liên tiếp, đặt lại khi liên lạc được).
  - Bổ sung (UC_15): Ban Giám đốc không điều chuyển lead, yêu cầu hỗ trợ và không tạo lead (bị từ chối, không đổi dữ liệu, không phát sinh thông báo), vẫn xem được lead.
  - Bổ sung (UC_12): chuyển lớp cùng khóa (sĩ số lớp cũ − 1, lớp mới + 1, không thêm lượt ghi danh; khác khóa bị từ chối); ghi danh chưa tick "Đã thanh toán" bị từ chối.
  - Bổ sung (báo cáo của Ban Giám đốc): BC_04 doanh thu (100 = 200 = 210 + 220 theo loại ghi danh, 310 = 311 + 312, QLCS chỉ thấy cơ sở mình), BC_05 so sánh cơ sở (chỉ BGD, dòng tổng, tỷ trọng 100%), BC_06 chăm sóc khách hàng (100 = 110 + 120 + 130, thời gian xử lý, tồn quá hạn).
- **Tích hợp** (xUnit, `KiemThuTichHop.cs`):
  - IT_01: dữ liệu đủ → xác suất 0–100, lưu `DiemDuDoan` và `NgayDuDoan`;
  - IT_02: thiếu trường bắt buộc → mã lỗi, thông báo cho TVV;
  - IT_03: dịch vụ timeout → xử lý graceful.
- **UAT** (tự động hóa trong `tests/e2e/kiem_thu_e2e.py`, chạy trên app thật cùng dịch vụ dự đoán): mã `UAT_xx` phải trùng với khóa luận.

## Danh sách UAT (không được bỏ ca nào)
Ưu tiên: C = Cao, TB = Trung bình, T = Thấp.

| Mã | Kịch bản | Kết quả mong đợi chính | Ưu tiên |
|---|---|---|---|
| 01 | Đăng nhập hợp lệ (TVV) | về Tổng quan TVV; họ tên và vai trò đúng trên thanh điều hướng | C |
| 02 | Sai mật khẩu | báo chung, ở lại trang đăng nhập, không tạo phiên | C |
| 03 | Phân quyền: CSKH | menu chỉ có mục CSKH; gõ URL "Lead của tôi" bị chặn | C |
| 04 | Đổi mật khẩu | sai mật khẩu hiện tại bị từ chối; mật khẩu mới (≥ 8 ký tự, có chữ và số) dùng được, mật khẩu cũ hết hiệu lực | TB |
| 05 | Tạo lead: chọn khóa học, lớp học dự kiến | ô lớp chỉ hiện lớp của khóa đã chọn, kèm sĩ số; lớp kín chỗ bị khóa; gửi lớp kín chỗ thì báo lỗi tại ô; lưu đúng khóa học và lớp dự kiến | C |
| 06 | Danh sách lead được phân | chỉ lead của mình; số ở thẻ trạng thái đúng; lọc theo nguồn, mức, SĐT đúng; mặc định điểm giảm dần | C |
| 07 | Tạo lead hợp lệ (học viên 14 tuổi) | cảnh báo dưới 18; trạng thái "Mới", gán TVV và cơ sở; có cả `Lead` và `ChiTietLead`; xuất hiện trong "Lead của tôi" | C |
| 08 | Trùng SĐT | báo trùng, hiện TVV phụ trách, không tạo bản ghi | C |
| 09 | Thiếu hoặc sai dữ liệu | không lưu; lỗi tại từng trường; giữ dữ liệu đã nhập | TB |
| 10 | Cập nhật lead | lưu; tính lại `SoNgayDenHanThi` | TB |
| 11 | Ghi nhận tương tác | đứng đầu lịch sử, có thời điểm và người thực hiện; số lần và lần gần nhất được cập nhật | C |
| 12 | Đổi sang "Đã hẹn test" | đổi trạng thái; thẻ và phễu Tổng quan đổi theo | C |
| 13 | Xem chi tiết điểm | %, mức, thời điểm, biểu đồ, bảng đầu vào, mức độ quan trọng; điểm ở danh sách và chi tiết trùng nhau | C |
| 14 | Dịch vụ dự đoán ngừng | danh sách vẫn hiện, không có điểm, có thông báo; tạo lead và ghi chăm sóc vẫn dùng được; lỗi được ghi log | C |
| 15 | Chuyển đổi, học viên ≥ 18 | "Đã chuyển đổi"; học viên liên kết lead; khách hàng "Bản thân"; CSKH nhận thông báo, thấy học viên trong danh sách "Học viên mới" | C |
| 16 | Chuyển đổi, học viên 14 tuổi | thiếu người bảo hộ bị chặn; đủ thông tin thì khách hàng là người bảo hộ | C |
| 17 | Chuyển đổi lead đã kết thúc | bị từ chối, không phát sinh học viên | C |
| 18 | Ghi danh lớp cho học viên (học tiếp, chuyển lớp) | học viên vừa chuyển đổi có trong "Học viên mới" kèm lớp và band; học viên đang học chuyển lớp cùng khóa (lượt ghi danh chuyển sang lớp mới, không thêm lượt); học viên đã hoàn thành ghi danh lớp mới: chưa tick "Đã thanh toán" bị từ chối, tick thì có ngày đăng ký, "Đã thanh toán"; lớp đủ sĩ số thì cảnh báo, không cho ghi danh, gợi ý lớp cùng khóa | C |
| 19 | Bảng yêu cầu hỗ trợ | số ở từng cột khớp chỉ số tổng hợp; thẻ có đủ thông tin; CSKH chỉ thấy yêu cầu của mình; QLCS lọc theo người xử lý đúng | C |
| 20 | Ghi nhận yêu cầu mới | "Mới", thời điểm hiện tại, người tạo là người phụ trách; CSKH khác không thấy; chỉ số tăng 1 | C |
| 21 | Bắt đầu xử lý → giải quyết | "Đang xử lý"; "Đã giải quyết" có `NgayGiaiQuyet` và số ngày xử lý | C |
| 22 | Yêu cầu quá hạn | từ 3 ngày trở lên có nhãn và số ngày, được tính vào "Quá hạn 3 ngày"; yêu cầu mới không có nhãn | TB |
| 23 | Ghi nhận tri ân | xuất hiện trong danh sách đã thực hiện; chỉ số tháng tăng 1; lọc theo loại đúng | TB |
| 24 | Cần tri ân sắp tới | đúng nhóm, ưu tiên ngày gần nhất; "Ghi nhận" chọn sẵn khách hàng | TB |
| 25 | QLCS điều chuyển lead | lead sang TVV mới, mất khỏi danh sách TVV cũ; cả hai TVV nhận thông báo | C |
| 26 | QLCS xem lead cơ sở | tổng theo trạng thái = tổng theo từng TVV | TB |
| 27 | BC_01 | 200 = 100; tỷ lệ = chuyển đổi / tổng; khớp số đếm thủ công | C |
| 28 | BC_02 | các cột đúng; dòng tổng = tổng các dòng | C |
| 29 | BC_03 | ba mức theo ngưỡng; tổng ba mức = tổng lead kỳ; tỷ lệ từng mức đúng | C |
| 30 | Báo cáo kỳ chưa có dữ liệu | thông báo không có dữ liệu, không lỗi, không số liệu sai | T |
| 31 | BGD tạo tài khoản | "Đang hoạt động", đúng vai trò và cơ sở; trùng CCCD bị từ chối; đăng nhập (buộc đổi mật khẩu) thấy đúng chức năng | C |
| 32 | Đổi vai trò TVV → CSKH | đăng nhập lại thì menu và quyền theo vai trò mới; vai trò cũ bị chặn | C |
| 33 | Khóa tài khoản còn công việc đang xử lý | chưa chọn người nhận thay thì bị chặn, tài khoản vẫn "Đang hoạt động"; chọn rồi thì "Đã khóa", lead sang người nhận, người nhận được thông báo; đăng nhập bị từ chối kèm thông báo; lịch sử chăm sóc vẫn giữ | TB |
| 34 | Danh mục nguồn lead | thêm "TikTok"; trùng tên bị từ chối; nguồn mới có trong form tạo lead của TVV (cột "Kết quả mong đợi" trong khóa luận bị chép nhầm từ UAT_28) | C |
| 35 | Hiệu năng "Lead của tôi" | trung bình 5 lần ≤ 3 giây | TB |
| 36 | Dễ sử dụng | người dùng mới tự làm 3 tác vụ (tạo lead, ghi chăm sóc, xem điểm). Tự động hóa chỉ kiểm tra được phần thay thế: 3 tác vụ đi được bằng giao diện, nhãn tiếng Việt. Phần đánh giá thật cần người dùng | TB |
| 37 | Thanh toán khi chuyển đổi | form có ô tick "Đã thanh toán", khóa học/lớp dự kiến điền sẵn, lớp kín chỗ bị khóa; chưa tick thì bị chặn, không phát sinh học viên; tick xong thì ghi danh đúng lớp, "Đã thanh toán" | C |
| 38 | Khách hàng đăng ký lại | trùng họ tên + SĐT với khách hàng cũ thì ô "Khách hàng quay lại" tự tick (khóa, không tự tick được) và `ChiTietLead` lưu "Có"; chỉ trùng SĐT thì không tick, có cảnh báo trùng SĐT | TB |
| 39 | Danh sách ưu tiên liên hệ | toàn bộ lead chưa chăm sóc hôm nay; xếp theo số ngày chưa liên hệ giảm dần rồi theo điểm | C |
| 40 | QLCS điều chuyển yêu cầu hỗ trợ | yêu cầu sang CSKH mới, CSKH cũ không còn thấy/mở được; cả hai nhận thông báo | C |
| 41 | Phân tích theo vai trò | mỗi vai trò có mục "Phân tích" đúng phạm vi (cá nhân / cơ sở / công ty); số liệu TVV khớp giữa các trang; TVV không mở được trang cơ sở | TB |

Ngoài danh sách UAT, `kiem_thu_e2e.py` kiểm tra thêm (không mang mã UAT vì không thuộc khóa luận):
- BC_04–BC_06: cộng dồn mã số, dòng tổng, BC_05 chặn QLCS và có đủ 3 cơ sở, kỳ chưa có dữ liệu; nút "Tải PDF" và thư viện html2pdf;
- UC_06: CSKH và TVV chỉ xem danh mục chương trình tri ân (TVV không mở được lịch sử tri ân); UC_07: bấm tên lead ở danh sách mở trang chi tiết, chi tiết lead ghi "Khách hàng quay lại" bằng chữ Có/Không (không còn ô tick); UC_03: quản lý đổi tên tài khoản (trùng hoặc sai định dạng báo lỗi tại ô; đăng nhập được bằng tên mới, tên cũ bị từ chối; đổi lại được); UC_12: hộp "Ghi danh mới" có gợi ý học viên (mã, SĐT), chọn khóa rồi lớp, ô tick "Đã thanh toán";
- UC_15: trang lead của Ban Giám đốc không có nút tạo lead, ô điều chuyển; gõ URL tạo lead hoặc gửi điều chuyển bị chặn, người phụ trách giữ nguyên; trang yêu cầu hỗ trợ không có bảng điều chuyển;
- UC_09: tư vấn viên bấm xem được số điện thoại đầy đủ của khách hàng trong danh mục khách hàng;
- MH_01: hai cuộc gọi "Không nghe máy" liên tiếp làm `SoLanKhongNgheMayLienTiep` = 2 và điểm dự đoán giảm.

## Tiêu chí chấp nhận
- 100% ca ưu tiên Cao đạt.
- Tổng số ca đạt ≥ 90%.
- Không còn lỗi làm sai nghiệp vụ hoặc mất dữ liệu.
- Ca nào lỗi thì sửa app rồi chạy lại, không sửa kỳ vọng của test cho khớp với lỗi.
