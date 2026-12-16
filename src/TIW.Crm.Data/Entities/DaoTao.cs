namespace TIW.Crm.Data.Entities;

/// <summary>Bảng 3.25 - KhoaHoc.</summary>
public class KhoaHoc
{
    public string MaKhoaHoc { get; set; } = "";
    public string TenKhoaHoc { get; set; } = "";
    public decimal DonGia { get; set; }
    public ICollection<LopHoc> LopHocs { get; set; } = new List<LopHoc>();
}

/// <summary>Bảng 3.27 - LopHoc: từng đợt mở lớp cụ thể của một khóa học.</summary>
public class LopHoc
{
    public string MaLopHoc { get; set; } = "";
    public string? CaHoc { get; set; }
    public string? NgayTrongTuan { get; set; }
    public DateTime? NgayBatDau { get; set; }
    /// <summary>Ngày dự kiến kết thúc khóa học của lớp (sau ngày khai giảng).</summary>
    public DateTime? NgayKetThucDuKien { get; set; }
    /// <summary>Sĩ số hiện tại: số học viên đã ghi danh, tăng 1 mỗi lần ghi danh (UC_12).</summary>
    public int SiSo { get; set; }
    /// <summary>Sĩ số tối đa của lớp; SiSo = SiSoToiDa là lớp kín chỗ.</summary>
    public int SiSoToiDa { get; set; } = 20;
    public string MaKhoaHoc { get; set; } = "";
    public string MaCoSo { get; set; } = "";

    public KhoaHoc? KhoaHoc { get; set; }
    public CoSo? CoSo { get; set; }
    public ICollection<GhiDanh> GhiDanhs { get; set; } = new List<GhiDanh>();
}

/// <summary>Bảng 3.28 - GhiDanh: học viên tham gia một lớp cụ thể (bảng trung gian HocVien - LopHoc).</summary>
public class GhiDanh
{
    public string MaGhiDanh { get; set; } = "";
    public DateTime NgayDangKy { get; set; }
    public string TrangThaiThanhToan { get; set; } = "";
    public string MaHocVien { get; set; } = "";
    public string MaLopHoc { get; set; } = "";

    public HocVien? HocVien { get; set; }
    public LopHoc? LopHoc { get; set; }
}

/// <summary>Bảng 3.29 - KhachHang: người ra quyết định và chi trả học phí.</summary>
public class KhachHang
{
    public string MaKhachHang { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string GioiTinh { get; set; } = "";
    public string SDT { get; set; } = "";
    public string CCCD { get; set; } = "";
    public string? QuanHeVoiHocVien { get; set; }
    /// <summary>Lead gốc. NULL với khách hàng nhập từ dữ liệu cũ trước khi có CRM (không có bản ghi lead).</summary>
    public string? MaLead { get; set; }
    public DateTime NgayDangKyLanDau { get; set; }
    public int SoKhoaHocDaDK { get; set; }
    public string HangThanhVien { get; set; } = "";
    public string? DiaChi { get; set; }

    public Lead? Lead { get; set; }
    public ICollection<HocVien> HocViens { get; set; } = new List<HocVien>();
}

/// <summary>Bảng 3.30 - HocVien.</summary>
public class HocVien
{
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string GioiTinh { get; set; } = "";
    public DateTime NgaySinh { get; set; }
    public string MaKhachHang { get; set; } = "";
    public string MaCoSo { get; set; } = "";
    /// <summary>Lớp đang theo học (khi vừa chuyển đổi: lớp dự kiến, chờ CSKH ghi danh).</summary>
    public string MaLopHoc { get; set; } = "";
    public int SoKhoaDaHoc { get; set; }
    /// <summary>Band điểm IELTS hiện tại của học viên (0 - 9, bước 0,5); lấy từ hồ sơ lead khi chuyển đổi, CSKH cập nhật sau mỗi khóa.</summary>
    public decimal? BandDiemHienTai { get; set; }
    /// <summary>Bổ sung theo UC_11: Đang học / Đã hoàn thành / Bảo lưu.</summary>
    public string TrangThai { get; set; } = "";
    /// <summary>Bổ sung theo mục 3.3.2 & UAT_15: lead gốc của học viên (1 lead sinh tối đa 1 học viên).</summary>
    public string? MaLead { get; set; }

    public KhachHang? KhachHang { get; set; }
    public CoSo? CoSo { get; set; }
    public LopHoc? LopHoc { get; set; }
    public Lead? Lead { get; set; }
    public ICollection<GhiDanh> GhiDanhs { get; set; } = new List<GhiDanh>();
}
