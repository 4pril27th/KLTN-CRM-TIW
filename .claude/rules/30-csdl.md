# Thiết kế cơ sở dữ liệu
(Khóa luận mục 3.3; Hình 3.9 DSD; Bảng 3.15–3.30; Bảng 3.19; mục 3.3.3)

## Bảng
Bảng, cột, kiểu dữ liệu, PK/FK phải đúng theo khóa luận:
- `VaiTro`, `NguoiDung`, `CoSo`
- `Lead`, `ChiTietLead` (1–1 với Lead), `LichSuChamSoc`
- `KhoaHoc`, `LopHoc`, `GhiDanh`
- `KhachHang`, `HocVien` (1–1 với Lead gốc)
- `YeuCauHoTro`, `LichSuXuLyYeuCau`
- `HoatDongTriAn`, `LichSuTriAn`

Khóa chính là `VARCHAR(10)`, sinh bằng SEQUENCE (ví dụ `LD00001`). Khóa ngoại dùng `NO ACTION`.

## Ràng buộc bắt buộc
- `Lead.SDT` là UNIQUE (chống nhập trùng).
- `LichSuChamSoc.HinhThuc IN ('Gọi điện','Nhắn tin','Gặp trực tiếp')`.
- `ChiTietLead.DoiTuong IN ('Học sinh','Sinh viên','Người đi làm')`.
- `BandDiemHienTai` và `MucTieuBandDiem` nằm trong khoảng 0–9. `Tuoi >= 0`.
- `ChiTietLead.NguonLead` lấy từ danh mục cố định (Website, Fanpage, Ads, Giới thiệu, cùng các nguồn BGD thêm); không nhập tự do.
- `ChiTietLead.KenhTiepCan` thuộc danh sách: Trực tiếp, Hotline, Zalo, Messenger, Form website.
- `YeuCauHoTro.TrangThai IN ('Mới','Đang xử lý','Đã giải quyết')`, mặc định 'Mới'; `NgayGiaiQuyet >= NgayTao`.
- `LichSuXuLyYeuCau.TrangThaiMoi IN ('Đang xử lý','Đã giải quyết')`.
- `GhiDanh.TrangThaiThanhToan` thuộc: Chưa thanh toán, Thanh toán một phần, Đã thanh toán.
- `KhachHang.QuanHeVoiHocVien` thuộc: Bản thân, Cha, Mẹ, Người giám hộ.
- `HocVien.TrangThai` thuộc: Đang học, Đã hoàn thành, Bảo lưu.
- Hạng thành viên: Thường, Thân thiết, VIP.
- `NguoiDung.TrangThai`: Đang hoạt động hoặc Đã khóa.
- Chỉ mục: `(MaLead, NgayTuongTac)`, `(MaYeuCau, NgayXuLy)`, `(MaKhachHang, NgayThucHien)`.

## Cột dẫn xuất của ChiTietLead (Bảng 3.19)
Các cột này do lớp Business tính, người dùng **không nhập**:

| Cột | Cách tính |
|---|---|
| `DaTungLaKhachHang` | 1 nếu `Lead.MaKhachHang` khác NULL |
| `Tuoi` | số năm tròn từ `NgaySinhHocVien` đến `NgayCapNhat` |
| `SoNgayDenHanThi` | số ngày từ `NgayTao` đến `ThoiHanThi` |
| `SoLanTuongTac` | số bản ghi lịch sử có `NgayTuongTac <= NgayCapNhat` |
| `SoNgayTuLanTuongTacGanNhat` | số ngày từ lần tương tác gần nhất đến `NgayCapNhat` |
| `SoNgayTuKhiTaoLead` | số ngày từ `NgayTao` đến `NgayCapNhat` |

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
  - yêu cầu "Mới" chưa có bản ghi xử lý;
  - bản ghi đầu tiên được tạo khi một CSKH "Nhận xử lý";
  - lúc đó gán `YeuCauHoTro.MaNguoiDung` và cập nhật `TrangThai`;
  - khi "Đã giải quyết" thì `NgayGiaiQuyet = NgayXuLy`.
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
- bảng `DanhMucNguonLead`.

Mọi điểm lệch mới phải có lý do gắn với một UC hoặc UAT và được thêm vào bảng đó trong README.
