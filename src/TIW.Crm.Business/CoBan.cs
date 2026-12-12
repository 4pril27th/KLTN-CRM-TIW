namespace TIW.Crm.Business;

/// <summary>Người dùng đang thao tác và phạm vi dữ liệu được phép (RBAC, mục 2.2.7).</summary>
public sealed record UserScope(string MaNguoiDung, string HoTen, string VaiTro, string MaCoSo)
{
    public bool LaBGD => VaiTro == VaiTroMa.BanGiamDoc;
    public bool LaQLCS => VaiTro == VaiTroMa.QuanLyCoSo;
    public bool LaTVV => VaiTro == VaiTroMa.TuVanVien;
    public bool LaCSKH => VaiTro == VaiTroMa.Cskh;
    public bool LaQuanLy => LaBGD || LaQLCS;
    /// <summary>Ban Giám đốc xem toàn hệ thống; các vai trò khác chỉ trong cơ sở của mình.</summary>
    public bool ThayCoSo(string maCoSo) => LaBGD || maCoSo == MaCoSo;
}

public interface IClock
{
    DateTime Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

/// <summary>Lỗi nghiệp vụ hiển thị được cho người dùng (dữ liệu không hợp lệ, vi phạm quy tắc...).</summary>
public class NghiepVuException(string message, string? truong = null) : Exception(message)
{
    public string? Truong { get; } = truong;
}

/// <summary>Nhiều trường không hợp lệ cùng lúc: báo lỗi tại từng trường (UAT_09).</summary>
public sealed class LoiDuLieuException(IReadOnlyList<KeyValuePair<string, string>> loi)
    : NghiepVuException(loi.Count == 1 ? loi[0].Value : $"Có {loi.Count} trường chưa hợp lệ, vui lòng kiểm tra các ô được đánh dấu.", loi.Count == 1 ? loi[0].Key : null)
{
    public IReadOnlyList<KeyValuePair<string, string>> Loi { get; } = loi;
}

/// <summary>Người dùng không có quyền với bản ghi (khác cơ sở, không phải lead mình phụ trách...).</summary>
public class KhongCoQuyenException(string message = "Bạn không có quyền truy cập dữ liệu này.") : Exception(message);

public class KhongTimThayException(string message = "Không tìm thấy dữ liệu.") : Exception(message);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    public int From => Total == 0 ? 0 : (Page - 1) * PageSize + 1;
    public int To => Math.Min(Total, Page * PageSize);
}

public sealed class DuDoanOptions
{
    public string BaseUrl { get; set; } = "http://127.0.0.1:8000";
    /// <summary>Yêu cầu phi chức năng: gọi API dự đoán và nhận kết quả dưới 3 giây.</summary>
    public double TimeoutGiay { get; set; } = 3;
    /// <summary>Mức điểm (thang 0 - 1): Cao từ NguongCao, Thấp dưới NguongThap (BC_03).</summary>
    public decimal NguongCao { get; set; } = 0.70m;
    public decimal NguongThap { get; set; } = 0.40m;
    /// <summary>Giờ chấm lại điểm hằng ngày cho toàn bộ lead đang xử lý.</summary>
    public string GioCapNhatHangNgay { get; set; } = "06:00";
    public bool BatChamDiemHangNgay { get; set; } = true;

    public TimeSpan GioCapNhat => TimeSpan.TryParse(GioCapNhatHangNgay, out var t) ? t : new TimeSpan(6, 0, 0);
}

public sealed class NghiepVuOptions
{
    public int SoNgayQuaHanTuongTac { get; set; } = 3;
    public int SoNgayQuaHanYeuCau { get; set; } = 3;
    /// <summary>Thời lượng một khóa học (ngày) để ước tính ngày kết thúc lớp - dùng cho dịp tri ân "Hoàn thành khóa học".</summary>
    public int ThoiLuongKhoaHocNgay { get; set; } = 84;
    public int SoNgayCanhBaoTriAn { get; set; } = 7;
    public int SoLanDangNhapSaiToiDa { get; set; } = 5;
    public int PhutKhoaDangNhap { get; set; } = 15;
    public int SoKhoaHangThanThiet { get; set; } = 2;
    public int SoKhoaHangVip { get; set; } = 3;
}

public enum MucDiem { ChuaCo, Thap, TrungBinh, Cao }

public static class MucDiemHelper
{
    public static MucDiem Tinh(decimal? diem, DuDoanOptions o) =>
        diem is null ? MucDiem.ChuaCo : diem >= o.NguongCao ? MucDiem.Cao : diem < o.NguongThap ? MucDiem.Thap : MucDiem.TrungBinh;

    public static string Ten(MucDiem m) => m switch
    {
        MucDiem.Cao => "Cao",
        MucDiem.TrungBinh => "Trung bình",
        MucDiem.Thap => "Thấp",
        _ => "Chưa có",
    };
}
