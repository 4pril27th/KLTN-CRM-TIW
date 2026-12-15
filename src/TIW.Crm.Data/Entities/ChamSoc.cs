namespace TIW.Crm.Data.Entities;

/// <summary>Bảng 3.31 - YeuCauHoTro: thắc mắc / khiếu nại của khách hàng, học viên.</summary>
public class YeuCauHoTro
{
    public string MaYeuCau { get; set; } = "";
    public string MaKhachHang { get; set; } = "";
    /// <summary>Nhân viên CSKH phụ trách: chính người ghi nhận yêu cầu; Quản lý cơ sở có thể điều chuyển cho nhân viên khác.</summary>
    public string MaNguoiDung { get; set; } = "";
    public DateTime NgayTao { get; set; }
    public string? NoiDung { get; set; }
    public string TrangThai { get; set; } = "";
    public DateTime? NgayGiaiQuyet { get; set; }

    public KhachHang? KhachHang { get; set; }
    public NguoiDung? NguoiDung { get; set; }
    public ICollection<LichSuXuLyYeuCau> LichSuXuLys { get; set; } = new List<LichSuXuLyYeuCau>();
}

/// <summary>Bảng 3.32 - LichSuXuLyYeuCau: nhật ký các bước xử lý (chỉ thêm, không sửa/xóa).</summary>
public class LichSuXuLyYeuCau
{
    public string MaLichSuXuLyYeuCau { get; set; } = "";
    public string MaYeuCau { get; set; } = "";
    public string MaNguoiDung { get; set; } = "";
    public DateTime NgayXuLy { get; set; }
    public string TrangThaiMoi { get; set; } = "";
    public string? NoiDung { get; set; }

    public YeuCauHoTro? YeuCau { get; set; }
    public NguoiDung? NguoiDung { get; set; }
}

/// <summary>Bảng 3.33 - ThongBao: thông báo gửi tới từng người dùng (điều chuyển lead, điều chuyển yêu cầu, học viên mới ghi danh...).</summary>
public class ThongBao
{
    public string MaThongBao { get; set; } = "";
    public string MaNguoiDung { get; set; } = "";
    public string NoiDung { get; set; } = "";
    /// <summary>Đường dẫn tới màn hình liên quan (chi tiết lead, yêu cầu, học viên...).</summary>
    public string? LienKet { get; set; }
    public DateTime NgayTao { get; set; }
    public bool DaDoc { get; set; }

    public NguoiDung? NguoiDung { get; set; }
}

/// <summary>Bảng 3.23 - HoatDongTriAn: danh mục chương trình tri ân.</summary>
public class HoatDongTriAn
{
    public string MaHoatDong { get; set; } = "";
    public string TenHoatDong { get; set; } = "";
    /// <summary>Dạng chuẩn: "Hạng {Thường|Thân thiết|VIP} trở lên; {Sinh nhật học viên|Hoàn thành khóa học|Định kỳ N ngày}".</summary>
    public string DieuKienApDung { get; set; } = "";
    public string? MoTa { get; set; }
    /// <summary>Bổ sung theo sơ đồ UC 3.3 (Cập nhật trạng thái): Đang áp dụng / Tạm dừng.</summary>
    public string TrangThai { get; set; } = "";
}

/// <summary>Bảng 3.24 - LichSuTriAn: nhật ký các lần tri ân đã thực hiện.</summary>
public class LichSuTriAn
{
    public string MaLichSuTriAn { get; set; } = "";
    public string MaKhachHang { get; set; } = "";
    public string MaHoatDong { get; set; } = "";
    public string MaNguoiDung { get; set; } = "";
    public DateTime NgayThucHien { get; set; }
    public string? NoiDung { get; set; }

    public KhachHang? KhachHang { get; set; }
    public HoatDongTriAn? HoatDong { get; set; }
    public NguoiDung? NguoiDung { get; set; }
}
