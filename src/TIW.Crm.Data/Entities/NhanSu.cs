namespace TIW.Crm.Data.Entities;

/// <summary>Bảng 3.15 - VaiTro: danh mục vai trò (BGD, QLCS, TVV, CSKH).</summary>
public class VaiTro
{
    public string MaVaiTro { get; set; } = "";
    public string TenVaiTro { get; set; } = "";
    public ICollection<NguoiDung> NguoiDungs { get; set; } = new List<NguoiDung>();
}

/// <summary>Bảng 3.24 - CoSo: cơ sở (chi nhánh) của hệ thống.</summary>
public class CoSo
{
    public string MaCoSo { get; set; } = "";
    public string TenCoSo { get; set; } = "";
    public string DiaChi { get; set; } = "";
}

/// <summary>Bảng 3.16 - NguoiDung: tài khoản nhân sự nội bộ.</summary>
public class NguoiDung
{
    public string MaNguoiDung { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string GioiTinh { get; set; } = "";
    public DateTime NgaySinh { get; set; }
    public string TaiKhoan { get; set; } = "";
    /// <summary>Mật khẩu đã băm (PBKDF2 + salt), không lưu nguyên văn.</summary>
    public string MatKhau { get; set; } = "";
    public string CCCD { get; set; } = "";
    public string SDT { get; set; } = "";
    public string DiaChi { get; set; } = "";
    public string MaVaiTro { get; set; } = "";
    public string MaCoSo { get; set; } = "";
    public string TrangThai { get; set; } = "";
    /// <summary>Bổ sung theo UC_03: buộc đổi mật khẩu ở lần đăng nhập đầu tiên.</summary>
    public bool BatBuocDoiMatKhau { get; set; }

    public VaiTro? VaiTro { get; set; }
    public CoSo? CoSo { get; set; }
}
