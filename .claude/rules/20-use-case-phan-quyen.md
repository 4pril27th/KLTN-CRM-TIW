# Use case, tác nhân và phân quyền
(Khóa luận mục 3.1.2, 3.1.3a, 3.2.1–3.2.4; Hình 3.1–3.7; Bảng 3.1–3.16. Bản khóa luận đã chỉnh sửa: bỏ khoảng trống đánh số cũ, thêm sơ đồ hoạt động Hình 3.5, UC_15, UC_16)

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
  - Sửa hồ sơ: sửa được cả **tên tài khoản** (lưu vào `NguoiDung.TaiKhoan`): 3–20 ký tự gồm chữ không dấu, số, dấu chấm hoặc gạch dưới, lưu chữ thường, không trùng tài khoản khác; sai hoặc trùng thì báo lỗi tại ô, không lưu. Đổi tên thì người đó đăng nhập bằng tên mới, tên cũ không còn dùng được.
  - "Xóa" là **vô hiệu hóa** (khóa) sau khi người dùng xác nhận, không xóa vật lý; lịch sử chăm sóc của người đó được giữ nguyên.
  - Nhân viên còn lead đang xử lý hoặc yêu cầu hỗ trợ chưa giải quyết: **bắt buộc chọn người nhận thay** (đang hoạt động, cùng cơ sở, đúng vai trò, không phải chính người đó). Chưa chọn hoặc chọn sai thì báo lỗi tại ô chọn, tài khoản giữ nguyên. Hợp lệ thì trong một giao dịch: chuyển việc, gửi `ThongBao` cho người nhận, đổi trạng thái (Hình 3.7, UAT_33).
  - Đổi vai trò có hiệu lực ở lần đăng nhập sau; chức năng của vai trò cũ không còn truy cập được (UAT_32).
- **UC_04 Quản lý cơ sở** (chỉ BGD): xem, thêm, sửa tên và địa chỉ cơ sở.
- **UC_05 Quản lý khóa học** (BGD/QLCS): thêm, sửa tên khóa học và học phí.
- **UC_06 Chính sách tri ân** (BGD/QLCS)
  - Thêm hoặc sửa chương trình: tên, điều kiện áp dụng, mô tả, trạng thái.
  - Chương trình là căn cứ để CSKH áp dụng. CSKH và TVV có mục "Chương trình tri ân" trên thanh điều hướng để **xem** danh mục (không thêm/sửa; gửi thẳng form lưu bị chặn). TVV không mở được lịch sử tri ân (`/TriAn`).
- **UC_07 Quản lý lead** (TVV)
  - Danh sách lead được phân kèm điểm dự đoán, mặc định **sắp theo điểm giảm dần**.
  - Lọc theo trạng thái, nguồn, mức điểm; tìm theo tên hoặc một phần SĐT.
  - Tạo mới:
    - ghi đồng thời `Lead` và `ChiTietLead` trong một giao dịch;
    - trạng thái ban đầu "Mới";
    - gán cho TVV đang đăng nhập và cơ sở của TVV;
    - bắt buộc chọn **khóa học dự kiến** (`Lead.MaKhoaHoc`); **lớp học dự kiến** (`Lead.MaLopHoc`) tùy chọn, phải là lớp sắp khai giảng của khóa đó tại cơ sở, lớp kín chỗ không chọn được.
  - Trùng SĐT với lead **đang xử lý**: không tạo bản ghi, hiện thông tin lead trùng và TVV đang phụ trách.
  - **Khách hàng quay lại:** họ tên + SĐT trùng khách hàng cũ hoặc lead đã kết thúc thì hệ thống tự tick ô "Khách hàng quay lại", lưu `ChiTietLead.KhachHangQuayLai` = 1 (đặc trưng của mô hình) và gán `Lead.MaKhachHang` nếu trùng khách hàng. Ô này bị khóa, người dùng không tự tick được; trùng SĐT nhưng khác họ tên thì không tính và hiện **cảnh báo trùng số điện thoại** (số thuộc khách hàng/lead cũ nào) để TVV kiểm tra lại.
  - Học viên dưới 18 tuổi: hiện cảnh báo.
  - Cập nhật: kiểm tra dữ liệu, tính lại các đặc trưng dẫn xuất.
  - Chuyển đổi (sơ đồ hoạt động Hình 3.5):
    1. Kiểm tra trạng thái cho phép: chỉ "Đang tư vấn" và "Đã hẹn test". Lead "Đã chuyển đổi" hoặc "Rời bỏ" bị từ chối và không phát sinh học viên.
    2. Xác nhận khóa học và lớp (điền sẵn từ khóa học, lớp dự kiến), bổ sung thông tin.
    3. Học viên **từ đủ 18 tuổi**: chính học viên là khách hàng, quan hệ "Bản thân".
    4. Học viên **dưới 18 tuổi**: bắt buộc có người bảo hộ (Cha, Mẹ hoặc Người giám hộ) từ đủ 18 tuổi làm khách hàng.
    5. **Thanh toán học phí:** ô tick "Đã thanh toán toàn bộ học phí" bắt buộc (thu toàn bộ học phí; không có thanh toán một phần, không có trạng thái "Chưa thanh toán"). Chưa tick thì **không cho chuyển đổi**, báo lỗi tại ô thanh toán, không phát sinh dữ liệu.
    6. Lớp đã kín chỗ: không cho chuyển đổi, gợi ý lớp khác cùng khóa còn chỗ.
    7. Trong một giao dịch: tạo hoặc liên kết `KhachHang`, tạo `HocVien` liên kết lead gốc (band hiện tại lấy từ lead), tạo `GhiDanh` vào lớp đã chọn với trạng thái "Đã thanh toán", tăng `LopHoc.SiSo`, rồi đặt lead "Đã chuyển đổi".
    8. Chốt đặc trưng (giữ `NgayCapNhat`); hai đặc trưng liên lạc không tính lần tương tác chốt kết quả.
    9. **Thông báo cho CSKH** của cơ sở (bảng `ThongBao`); học viên xuất hiện trong danh sách "Học viên mới (7 ngày)" và khung "Học viên mới ghi danh" ở Tổng quan CSKH.
- **UC_08 Ghi nhận lịch sử chăm sóc** (TVV)
  - Hình thức: Gọi điện, Nhắn tin hoặc Gặp trực tiếp. Kết quả chọn từ danh sách gợi ý.
  - Các trường bắt buộc phải đủ mới được lưu.
  - Trong cùng giao dịch:
    - thêm bản ghi lịch sử;
    - chuyển trạng thái nếu kết quả làm lead đổi giai đoạn ("Mới" → "Đang tư vấn"; kết quả "Đã hẹn test" → "Đã hẹn test");
    - tính lại `SoLanTuongTac`, `SoNgayTuLanTuongTacGanNhat`, `SoNgayTuLanLienLacDuocGanNhat`, `SoLanKhongNgheMayLienTiep`, `NgayCapNhat` (kết quả "Không nghe máy", "Không liên lạc được" là liên lạc không thành công).
- **UC_09 Tra cứu** học viên, khách hàng, khóa học (TVV): chỉ đọc. Không có kết quả thì hiện đúng câu **"Không tìm thấy kết quả phù hợp"**.
  - Danh mục khách hàng của TVV xem được số điện thoại: hiện dạng che, bấm biểu tượng mắt để hiện đủ (`/KhachHang/Sdt/{ma}`, trong phạm vi khách hàng của cơ sở).
- **UC_10 Quản lý khách hàng** (CSKH)
  - Danh sách theo cơ sở, xem chi tiết, sửa thông tin.
  - Luồng phụ tri ân:
    1. Hệ thống gợi ý khách hàng đủ điều kiện kèm chương trình phù hợp.
    2. CSKH ghi nhận việc tri ân.
    3. Khi hoàn thành, trạng thái là "Hoàn thành".
- **UC_11 Quản lý học viên** (CSKH): danh sách theo cơ sở, có cột **band điểm hiện tại** (`HocVien.BandDiemHienTai`); cập nhật thông tin, band và trạng thái học (Đang học, Đã hoàn thành, Bảo lưu).
- **UC_12 Quản lý ghi danh** (CSKH)
  - Lần ghi danh đầu tiên diễn ra ngay khi chuyển đổi (UC_07). CSKH ghi danh thêm khi học viên học tiếp khóa sau hoặc chuyển lớp.
  - **Chuyển lớp cùng khóa** (học viên "Đang học" hoặc "Bảo lưu", từ trang chi tiết học viên): chọn lớp khác cùng khóa, chưa kết thúc, còn chỗ, chưa từng ghi danh. Lượt ghi danh hiện tại được chuyển sang lớp mới (sửa `GhiDanh.MaLopHoc`, giữ học phí đã thu, không tính doanh thu lần nữa); sĩ số lớp cũ giảm 1, lớp mới tăng 1.
  - **Ghi danh lớp mới** (học viên "Đã hoàn thành"): chọn khóa học trước rồi mới chọn lớp sắp khai giảng của khóa đó. Học viên đang học một lớp chưa kết thúc của cùng khóa thì phải dùng chuyển lớp.
  - **"Ghi danh mới" ở danh mục ghi danh:** gõ tên học viên, hệ thống gợi ý các học viên trùng tên kèm mã học viên, SĐT, trạng thái, lớp hiện tại (`/HocVien/GoiY`); chọn khóa học trước rồi lớp.
  - Ghi danh: kiểm tra sĩ số còn trống (`LopHoc.SiSo` < `SiSoToiDa`); ngày đăng ký là thời điểm tạo; **bắt buộc tick "Đã thanh toán"** (thu toàn bộ học phí), chưa tick thì báo lỗi tại ô, không ghi danh. Không còn trạng thái "Chưa thanh toán" và không có thao tác cập nhật thanh toán.
  - Lớp đủ sĩ số: không cho ghi danh và **gợi ý lớp khác cùng khóa học**.
- **UC_13 Quản lý lớp học** (CSKH): danh sách lớp của cơ sở; tạo và cập nhật lớp, bắt buộc ngày khai giảng và **ngày dự kiến kết thúc** (`LopHoc.NgayKetThucDuKien`, phải sau ngày khai giảng).
- **UC_14 Quản lý yêu cầu hỗ trợ** (CSKH)
  - Trạng thái: Mới → Đang xử lý → Đã giải quyết.
  - CSKH tạo yêu cầu thì **tự là người phụ trách** (`MaNguoiDung` = người tạo, trạng thái "Mới"). Không còn danh sách chung để nhận.
  - Mỗi CSKH chỉ thấy và xử lý yêu cầu của mình; QLCS/BGD thấy toàn bộ và lọc theo người xử lý.
  - "Bắt đầu xử lý" chuyển "Mới" → "Đang xử lý".
  - Mỗi bước ghi `LichSuXuLyYeuCau`.
  - Khi "Đã giải quyết" thì ghi ngay `NgayGiaiQuyet`.
  - Yêu cầu chưa giải quyết từ 3 ngày trở lên được gắn nhãn quá hạn.
- **UC_15 Điều chuyển** (QLCS, trong cơ sở)
  - Điều chuyển lead đang xử lý từ TVV này sang TVV khác (từ trang chi tiết lead hoặc chọn nhiều lead ở "Lead toàn cơ sở"); lịch sử chăm sóc giữ nguyên.
  - Điều chuyển yêu cầu hỗ trợ chưa giải quyết từ CSKH này sang CSKH khác.
  - Mỗi lần điều chuyển gửi thông báo (`ThongBao`) cho **cả người cũ và người mới**; chuông thông báo hiện số chưa đọc.
  - Khóa tài khoản còn lead/yêu cầu đang mở thì chọn người nhận thay.
  - **Ban Giám đốc chỉ xem và tra cứu** lead và yêu cầu hỗ trợ: không tạo lead, phân công hay điều chuyển lead/yêu cầu.
    - "Lead toàn hệ thống" không có nút "Tạo lead & phân công", ô chọn điều chuyển hay cột tick.
    - Gõ URL `/Lead/Tao` hoặc gửi thẳng `/Lead/PhanCong`, `/YeuCau/DieuChuyen` đều bị chặn (controller chỉ cho QLCS, service kiểm tra `LaQLCS`).
- **UC_16 Phân tích, báo cáo** (mọi vai trò, mục "Phân tích" trên thanh điều hướng, chọn kỳ "từ ngày … đến ngày …")
  - TVV: số liệu cá nhân (lead mới, tương tác, chuyển đổi, tỷ lệ, doanh thu, xu hướng 6 tháng) và hồ sơ khách hàng đang phụ trách.
  - CSKH: yêu cầu tiếp nhận/giải quyết, thời gian xử lý, tri ân; tình hình khách hàng, học viên, lớp sắp khai giảng của cơ sở.
  - QLCS: số liệu cơ sở, bảng từng TVV và CSKH, khóa học và lớp (sĩ số, kín chỗ), hiệu quả nguồn lead.
  - BGD: toàn công ty, bảng từng cơ sở, đi sâu vào một cơ sở. QLCS chỉ xem cơ sở mình; TVV/CSKH không mở được trang cơ sở.

## Pipeline lead (3.1.3a)
`Mới → Đang tư vấn → Đã hẹn test → Đã chuyển đổi | Rời bỏ`
- "Đã chuyển đổi" và "Rời bỏ" là trạng thái kết thúc.
- "Đã chuyển đổi" chỉ đạt được qua luồng chuyển đổi (UC_07 luồng phụ 3), không chọn trực tiếp.
- Khi lead kết thúc, `ChiTietLead.NgayCapNhat` được giữ cố định (dữ liệu huấn luyện).

## Yêu cầu chức năng bổ sung (3.1.3a)
- Nhắc lịch tái liên hệ: lead đang xử lý quá 3 ngày chưa tương tác, hoặc có kết quả "Cần gọi lại", được nhắc trên Tổng quan của TVV.
- Danh sách ưu tiên liên hệ của TVV: **toàn bộ** lead đang xử lý chưa được chăm sóc trong hôm nay, xếp theo số ngày chưa liên hệ giảm dần (tính từ lần tương tác gần nhất, hoặc từ ngày tạo nếu chưa liên hệ lần nào), cùng số ngày thì theo điểm dự đoán giảm dần.
- Báo cáo - thống kê:
  - số lead và tỷ lệ chuyển đổi theo kênh, theo TVV, theo thời gian (BC_01–03);
  - chỉ số kinh doanh (doanh thu, số khóa học bán được) trong tháng hoặc kỳ, hiển thị trên Tổng quan của quản lý;
  - báo cáo bổ sung cho Ban Giám đốc, chỉ có trong ứng dụng: BC_04 doanh thu, BC_05 kết quả kinh doanh so sánh giữa các cơ sở (chỉ BGD), BC_06 chăm sóc khách hàng (xem `50-giao-dien-bao-cao.md`).

## Sơ đồ tuần tự (mục 3.2.4)
### Hình 3.6 — Tiếp nhận và xử lý yêu cầu hỗ trợ (CSKH)
1. CSKH chọn khách hàng, nhập nội dung, gửi.
2. Business kiểm tra nội dung bắt buộc và khách hàng thuộc cơ sở; sai thì báo lỗi tại ô, không tạo bản ghi.
3. Lưu `YeuCauHoTro` trạng thái "Mới", người phụ trách = người tạo; thẻ hiện ở cột "Mới".
4. Lặp đến khi "Đã giải quyết": kiểm tra người phụ trách và trạng thái → thêm `LichSuXuLyYeuCau` + cập nhật trạng thái (và `NgayGiaiQuyet`) trong một giao dịch.
5. Tính số ngày xử lý, nhãn quá hạn (chưa giải quyết ≥ 3 ngày); thẻ chuyển cột.

### Hình 3.7 — Xóa tài khoản nhân viên còn công việc đang xử lý (BGD/QLCS)
1. Mở hồ sơ: Business đếm lead đang xử lý, yêu cầu chưa giải quyết, lấy danh sách người nhận hợp lệ.
2. Giao diện hiện số việc đang mở và ô chọn người nhận (bắt buộc khi còn việc); chọn khóa hoặc vô hiệu hóa, xác nhận.
3. Business kiểm tra người nhận (đang hoạt động, cùng cơ sở, đúng vai trò).
4. Không hợp lệ: báo lỗi tại ô chọn, tài khoản giữ nguyên.
5. Hợp lệ, một giao dịch: chuyển lead/yêu cầu, tạo `ThongBao` cho người nhận, đổi trạng thái tài khoản. Lịch sử chăm sóc giữ nguyên.

Luồng chấm điểm khi mở danh sách lead (trước đây là Hình 3.6) nay mô tả ở mục 3.4.7.3; xem `40-mo-hinh-du-doan.md`.
