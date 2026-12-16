# Thiết kế cơ sở dữ liệu
(Khóa luận mục 3.3; sơ đồ DSD; bảng mô tả CSDL; mục 3.3.3. Bản đã chỉnh sửa có thêm cột `Lead.MaKhoaHoc`, `Lead.MaLopHoc`, `LopHoc.SiSo`, `HocVien.BandDiemHienTai` và bảng `ThongBao`)

## Bảng
Bảng, cột, kiểu dữ liệu, PK/FK phải đúng theo khóa luận:
- `VaiTro`, `NguoiDung`, `CoSo`
- `Lead`, `ChiTietLead` (1–1 với Lead), `LichSuChamSoc`
- `KhoaHoc`, `LopHoc`, `GhiDanh`
- `KhachHang`, `HocVien` (1–1 với Lead gốc)
- `YeuCauHoTro`, `LichSuXuLyYeuCau`
- `HoatDongTriAn`, `LichSuTriAn`
- `ThongBao` (thông báo điều chuyển lead, điều chuyển yêu cầu, học viên mới: `MaThongBao`, `MaNguoiDung`, `NoiDung`, `LienKet`, `NgayTao`, `DaDoc`)

Khóa chính là `VARCHAR(10)`, sinh bằng SEQUENCE (ví dụ `LD00001`). Khóa ngoại dùng `NO ACTION`.

## Ràng buộc bắt buộc
- `Lead.SDT` là UNIQUE **trong các lead đang xử lý** (chỉ mục có lọc `TrangThai IN ('Mới','Đang tư vấn','Đã hẹn test')`), để khách hàng cũ đăng ký lại được tạo lead mới cùng SĐT.
- `Lead.MaKhoaHoc` → `KhoaHoc`, `Lead.MaLopHoc` → `LopHoc` (khóa học, lớp dự kiến; lớp cho phép NULL).
- `LopHoc.SiSo` ≥ 0 và ≤ `SiSoToiDa` (`CK_LopHoc_SiSoHienTai`); tăng khi ghi danh.
- `LopHoc.NgayKetThucDuKien` (DATE) NULL hoặc sau `NgayBatDau` (`CK_LopHoc_NgayKetThuc`).
- `HocVien.BandDiemHienTai` trong khoảng 0–9 (`CK_HocVien_Band`).
- `YeuCauHoTro.MaNguoiDung` NOT NULL: người tạo yêu cầu là người phụ trách.
- `LichSuChamSoc.HinhThuc IN ('Gọi điện','Nhắn tin','Gặp trực tiếp')`.
- `ChiTietLead.DoiTuong IN ('Học sinh','Sinh viên','Người đi làm')`.
- `BandDiemHienTai` và `MucTieuBandDiem` nằm trong khoảng 0–9. `Tuoi >= 0`.
- `ChiTietLead.SoNgayTuLanLienLacDuocGanNhat >= 0`, `SoLanKhongNgheMayLienTiep >= 0` (`CK_ChiTietLead_LienLac`); `KhachHangQuayLai` BIT mặc định 0.
- `ChiTietLead.NguonLead` lấy từ danh mục cố định (Website, Fanpage, Ads, Giới thiệu, cùng các nguồn BGD thêm); không nhập tự do.
- `ChiTietLead.KenhTiepCan` thuộc danh sách: Trực tiếp, Hotline, Zalo, Messenger, Form website.
- `YeuCauHoTro.TrangThai IN ('Mới','Đang xử lý','Đã giải quyết')`, mặc định 'Mới'; `NgayGiaiQuyet >= NgayTao`.
- `LichSuXuLyYeuCau.TrangThaiMoi IN ('Đang xử lý','Đã giải quyết')`.
- `GhiDanh.TrangThaiThanhToan` chỉ nhận 'Đã thanh toán' (mặc định 'Đã thanh toán'): đã bỏ "Thanh toán một phần" (migration `BoThanhToanMotPhan`) và "Chưa thanh toán" (migration `BoSungDacTrungLienLacVaBoChuaThanhToan`), dữ liệu cũ được chuyển sang "Đã thanh toán".
- `KhachHang.QuanHeVoiHocVien` thuộc: Bản thân, Cha, Mẹ, Người giám hộ.
- `HocVien.TrangThai` thuộc: Đang học, Đã hoàn thành, Bảo lưu.
- Hạng thành viên: Thường, Thân thiết, VIP.
- `NguoiDung.TrangThai`: Đang hoạt động hoặc Đã khóa.
- Chỉ mục: `(MaLead, NgayTuongTac)`, `(MaYeuCau, NgayXuLy)`, `(MaKhachHang, NgayThucHien)`.

## Cột dẫn xuất của ChiTietLead (Bảng 3.21)
Các cột này do lớp Business tính, người dùng **không nhập**:

| Cột | Cách tính |
|---|---|
| `DaTungLaKhachHang` | 1 nếu `Lead.MaKhachHang` khác NULL |
| `Tuoi` | số năm tròn từ `NgaySinhHocVien` đến `NgayCapNhat` |
| `SoNgayDenHanThi` | số ngày từ `NgayTao` đến `ThoiHanThi` |
| `SoLanTuongTac` | số bản ghi lịch sử có `NgayTuongTac <= NgayCapNhat` |
| `SoNgayTuLanTuongTacGanNhat` | số ngày từ lần tương tác gần nhất đến `NgayCapNhat` |
| `SoNgayTuKhiTaoLead` | số ngày từ `NgayTao` đến `NgayCapNhat` (chỉ để hiển thị, không gửi sang dịch vụ dự đoán) |
| `KhachHangQuayLai` | 1 nếu `Lead.MaKhachHang` khác NULL, hoặc lúc tạo lead họ tên + SĐT trùng lead cũ đã kết thúc |
| `SoNgayTuLanLienLacDuocGanNhat` | số ngày từ lần tương tác có kết quả liên lạc được (khác "Không nghe máy", "Không liên lạc được") gần nhất đến `NgayCapNhat`; chưa liên lạc được lần nào thì tính từ `NgayTao` |
| `SoLanKhongNgheMayLienTiep` | số lần "Không nghe máy" / "Không liên lạc được" liên tiếp tính từ lần tương tác gần nhất trở về trước |

- `SoNgayTuLanTuongTacGanNhat` vẫn được tính và lưu để nhắc TVV liên hệ (danh sách ưu tiên, cảnh báo quá 3 ngày) nhưng **không đưa vào mô hình** (xem `40-mo-hinh-du-doan.md`).
- Lead vừa kết thúc: hai cột liên lạc **không tính lần tương tác chốt kết quả** (Đã đăng ký khóa học, Chưa có nhu cầu, Từ chối vì học phí, Lịch học không phù hợp, Chọn trung tâm khác, Không liên lạc được), cùng công thức `dac_trung_lien_lac` của `ml-service/app/features.py` và `QuyTac.DacTrungLienLac`.

- Tính lại khi: ghi nhận tương tác, sửa lead, hoặc trước khi gọi dịch vụ dự đoán.
- Lead đã kết thúc (Đã chuyển đổi, Rời bỏ): **giữ cố định `NgayCapNhat`** tại thời điểm chốt.

## Quy ước ghi dữ liệu
- **Điểm dự đoán:**
  - chỉ lưu giá trị mới nhất trên `Lead.DiemDuDoan` (0–1), `NgayDuDoan`, `PhienBanModel`; mỗi lần chấm thì ghi đè;
  - lead chưa chấm để NULL;
  - đây là đầu ra của mô hình, **không bao giờ** dùng làm đặc trưng đầu vào.
- **Nhật ký** (`LichSuChamSoc`, `LichSuXuLyYeuCau`, `LichSuTriAn`):
  - chỉ thêm bản ghi, không sửa hay xóa;
  - ghi trong **cùng một giao dịch** với việc cập nhật bảng chính.
- **Yêu cầu hỗ trợ:**
  - khi tạo: `MaNguoiDung` = CSKH tạo, `TrangThai` = 'Mới', chưa có bản ghi xử lý;
  - "Bắt đầu xử lý" thêm bản ghi `LichSuXuLyYeuCau` đầu tiên và chuyển sang 'Đang xử lý';
  - QLCS điều chuyển thì đổi `MaNguoiDung` (yêu cầu chưa giải quyết) và gửi `ThongBao` cho người cũ, người mới;
  - khi "Đã giải quyết" thì `NgayGiaiQuyet = NgayXuLy`.
- **Chuyển đổi:** `HocVien`, `KhachHang`, `GhiDanh` (`TrangThaiThanhToan` = 'Đã thanh toán') và `LopHoc.SiSo + 1` ghi trong cùng giao dịch với việc đặt lead 'Đã chuyển đổi'.
- **Chuyển lớp cùng khóa:** sửa `GhiDanh.MaLopHoc` của lượt ghi danh hiện tại và `HocVien.MaLopHoc`, `SiSo` lớp cũ − 1, lớp mới + 1 trong một giao dịch (không thêm lượt ghi danh mới).
- **Tri ân:**
  - `LichSuTriAn` có mã riêng, không UNIQUE trên cặp (khách hàng, hoạt động), để một khách hàng có thể nhận cùng một loại tri ân nhiều lần;
  - lần tri ân gần nhất lấy bằng `MAX(NgayThucHien)`.
- **Khách hàng và học viên:**
  - tách hai bảng; một khách hàng (phụ huynh) có thể có nhiều học viên;
  - quy tắc 18 tuổi áp dụng ở lớp Business tại thời điểm chuyển đổi.
- **Tài khoản:** không xóa vật lý; khóa bằng `TrangThai`.

## Điểm lệch đã được chấp nhận
Danh sách nằm trong README mục "Ghi chú thiết kế CSDL":
- `BatBuocDoiMatKhau`;
- `Lead.SDT`, `ThoiHanThi`, `NgayTao`, `MaKhachHang`, `NgayDuDoan`, `PhienBanModel`;
- `ChiTietLead.DaLamTestDauVao`;
- `KhachHang.MaLead` cho phép NULL;
- `HocVien.MaLead`, `HocVien.TrangThai`;
- `LopHoc.SiSoToiDa`;
- `HoatDongTriAn.TrangThai`;
- bảng `DanhMucNguonLead`;
- `Lead.MaKhoaHoc`, `Lead.MaLopHoc`; chỉ mục UNIQUE có lọc trên `Lead.SDT`;
- `LopHoc.SiSo`, `LopHoc.NgayKetThucDuKien`; `HocVien.BandDiemHienTai`; `YeuCauHoTro.MaNguoiDung` NOT NULL;
- bảng `ThongBao`;
- `ChiTietLead.KhachHangQuayLai`, `SoNgayTuLanLienLacDuocGanNhat`, `SoLanKhongNgheMayLienTiep`; `GhiDanh.TrangThaiThanhToan` chỉ còn 'Đã thanh toán'.

Các cột/bảng thêm ở đợt chỉnh sửa khóa luận (khóa học, lớp dự kiến, sĩ số, band học viên, thông báo) đã được đưa vào bảng mô tả CSDL của bản khóa luận chỉnh sửa.

Mọi điểm lệch mới phải có lý do gắn với một UC hoặc UAT và được thêm vào bảng đó trong README.
