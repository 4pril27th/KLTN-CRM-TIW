namespace TIW.Crm.Data.Entities;

/// <summary>Bảng 3.19 - Lead (khách hàng tiềm năng). Bảng trung tâm của phân hệ tuyển sinh.</summary>
public class Lead
{
    public string MaLead { get; set; } = "";
    /// <summary>Họ tên người liên hệ (có thể là phụ huynh).</summary>
    public string HoTen { get; set; } = "";
    public string? GioiTinh { get; set; }
    public string SDT { get; set; } = "";
    public string? HoTenHocVien { get; set; }
    public DateTime? NgaySinhHocVien { get; set; }
    public DateTime? ThoiHanThi { get; set; }
    /// <summary>Điểm dự đoán mới nhất, xác suất 0 - 1 (DECIMAL(4,2)). Đầu ra của mô hình, không dùng làm đặc trưng.</summary>
    public decimal? DiemDuDoan { get; set; }
    public DateTime? NgayDuDoan { get; set; }
    public string? PhienBanModel { get; set; }
    public string TrangThai { get; set; } = "";
    public string MaNguoiDung { get; set; } = "";
    public string MaCoSo { get; set; } = "";
    /// <summary>Lead phát sinh từ một khách hàng đã có (nguồn của đặc trưng DaTungLaKhachHang).</summary>
    public string? MaKhachHang { get; set; }
    public DateTime NgayTao { get; set; }
    /// <summary>Khóa học dự kiến tư vấn viên ghi nhận khi tạo hồ sơ lead.</summary>
    public string? MaKhoaHoc { get; set; }
    /// <summary>Lớp học dự kiến (thuộc khóa học dự kiến); dùng để điền sẵn khi chuyển đổi.</summary>
    public string? MaLopHoc { get; set; }

    public NguoiDung? NguoiDung { get; set; }
    public CoSo? CoSo { get; set; }
    public KhachHang? KhachHang { get; set; }
    public KhoaHoc? KhoaHoc { get; set; }
    public LopHoc? LopHoc { get; set; }
    public ChiTietLead? ChiTiet { get; set; }
    public ICollection<LichSuChamSoc> LichSuChamSocs { get; set; } = new List<LichSuChamSoc>();
}

/// <summary>Bảng 3.20 - ChiTietLead: hồ sơ nhu cầu học + bộ đặc trưng đầu vào của mô hình (quan hệ 1 - 1 với Lead).</summary>
public class ChiTietLead
{
    public string MaLead { get; set; } = "";
    public string NguonLead { get; set; } = "";
    public string? KenhTiepCan { get; set; }
    public bool DaTungLaKhachHang { get; set; }
    /// <summary>Khách hàng quay lại (có/không): họ tên + SĐT trùng khách hàng cũ hoặc lead đã kết thúc (UC_07). Đặc trưng của mô hình v3.0.</summary>
    public bool KhachHangQuayLai { get; set; }
    public bool DaLamTestDauVao { get; set; }
    public decimal? BandDiemHienTai { get; set; }
    public decimal? MucTieuBandDiem { get; set; }
    public string DoiTuong { get; set; } = "";
    public int? Tuoi { get; set; }
    public int? SoNgayDenHanThi { get; set; }
    public int SoLanTuongTac { get; set; }
    /// <summary>Số ngày từ lần tương tác gần nhất (mọi kết quả): dùng để cảnh báo tư vấn viên, không đưa vào mô hình.</summary>
    public int? SoNgayTuLanTuongTacGanNhat { get; set; }
    /// <summary>Số ngày từ lần liên lạc được gần nhất (kết quả khác "Không nghe máy", "Không liên lạc được"); chưa liên lạc được lần nào thì tính từ ngày tạo.</summary>
    public int SoNgayTuLanLienLacDuocGanNhat { get; set; }
    /// <summary>Số lần không liên lạc được liên tiếp tính từ lần tương tác gần nhất trở về trước.</summary>
    public int SoLanKhongNgheMayLienTiep { get; set; }
    public int SoNgayTuKhiTaoLead { get; set; }
    /// <summary>Thời điểm quan sát: lần gần nhất các đặc trưng được tính lại (cố định khi lead đã có kết quả).</summary>
    public DateTime NgayCapNhat { get; set; }

    public Lead? Lead { get; set; }
}

/// <summary>Bảng 3.22 - LichSuChamSoc: nhật ký tương tác của tư vấn viên với lead (chỉ thêm, không sửa/xóa).</summary>
public class LichSuChamSoc
{
    public string MaLichSuChamSoc { get; set; } = "";
    public string MaLead { get; set; } = "";
    public string MaNguoiDung { get; set; } = "";
    public DateTime NgayTuongTac { get; set; }
    public string HinhThuc { get; set; } = "";
    public string? NoiDung { get; set; }
    public string? KetQua { get; set; }

    public Lead? Lead { get; set; }
    public NguoiDung? NguoiDung { get; set; }
}

/// <summary>Bổ sung theo UAT_34: danh mục nguồn lead do Ban Giám đốc quản lý (ChiTietLead.NguonLead chọn từ danh mục này).</summary>
public class DanhMucNguonLead
{
    public string TenNguon { get; set; } = "";
    public bool DangSuDung { get; set; } = true;
}
