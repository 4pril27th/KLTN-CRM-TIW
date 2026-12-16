using System.Globalization;
using TIW.Crm.Business;

namespace TIW.Crm.Web.Infrastructure;

/// <summary>Định dạng hiển thị (tiếng Việt) và che dữ liệu cá nhân trên danh sách (Luật BVDLCN 91/2025/QH15).</summary>
public static class Fmt
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>Tên cơ sở rút gọn cho cột "Cơ sở" của danh sách tổng (bỏ tiền tố tên thương hiệu).</summary>
    public static string TenCoSoNgan(string? ten) =>
        string.IsNullOrEmpty(ten) ? "—" : ten.StartsWith("The IELTS Workshop ", StringComparison.Ordinal) ? ten["The IELTS Workshop ".Length..] : ten;

    public static string MaskSdt(string? s) => string.IsNullOrEmpty(s) || s.Length < 7 ? s ?? "" : $"{s[..4]} ••• {s[^3..]}";
    public static string Sdt(string? s) => string.IsNullOrEmpty(s) || s.Length != 10 ? s ?? "" : $"{s[..4]} {s[4..7]} {s[7..]}";
    public static string Ngay(DateTime? d) => d?.ToString("dd/MM/yyyy") ?? "—";
    public static string NgayGio(DateTime? d) => d?.ToString("dd/MM/yyyy, HH:mm") ?? "—";
    public static string NgayNgan(DateTime? d) => d?.ToString("dd/MM/yyyy HH:mm") ?? "—";
    public static string Iso(DateTime? d) => d?.ToString("yyyy-MM-dd") ?? "";
    public static string Tien(decimal v) => v.ToString("#,##0", Vi) + "đ";
    public static string So(decimal v, int le = 1) => v.ToString(le == 0 ? "#,##0" : "#,##0." + new string('#', le), Vi);
    /// <summary>Phần trăm luôn có 1 chữ số thập phân (ví dụ 25,0).</summary>
    public static string Pt(decimal v) => v.ToString("#,##0.0", Vi);
    public static string Band(decimal? b) => b?.ToString("0.0", CultureInfo.InvariantCulture) ?? "Chưa có";
    public static string PhanTram(decimal? d) => d is null ? "—" : $"{Math.Round(d.Value * 100):0}%";

    public static string TuongDoi(DateTime? d, DateTime now)
    {
        if (d is null) return "Chưa liên hệ";
        var n = (int)(now.Date - d.Value.Date).TotalDays;
        return n <= 0 ? "Hôm nay" : n == 1 ? "Hôm qua" : $"{n} ngày trước";
    }

    public static int SoNgay(DateTime? d, DateTime now) => d is null ? int.MaxValue : (int)(now.Date - d.Value.Date).TotalDays;

    public static string Initials(string? hoTen)
    {
        var p = (hoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length == 0 ? "?" : p.Length == 1 ? p[0][..1].ToUpper() : (p[^2][..1] + p[^1][..1]).ToUpper();
    }

    public static string TenNgan(string? hoTen)
    {
        var p = (hoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return p.Length >= 2 ? $"{p[^2]} {p[^1]}" : hoTen ?? "";
    }

    public static string MucCss(MucDiem m) => m switch { MucDiem.Cao => "cao", MucDiem.TrungBinh => "tb", MucDiem.Thap => "thap", _ => "thap" };

    public static string BadgeTrangThai(string s) => s switch
    {
        TrangThaiLead.DaChuyenDoi or "Đã thanh toán" or "Đã giải quyết" or "Đang hoạt động" or "Đang áp dụng" or "Đã hoàn thành" => "badge badge-ok",
        TrangThaiLead.RoiBo or "Chưa thanh toán" or "Đã khóa" or "Ngừng hoạt động" => "badge badge-danger",
        "Đang xử lý" or "Bảo lưu" or "Tạm dừng" => "badge badge-warn",
        "VIP" => "badge badge-vip",
        "Thân thiết" => "badge badge-ok",
        _ => "badge badge-outline",
    };

    public static string TenVaiTro(string ma) => ma switch
    {
        VaiTroMa.BanGiamDoc => "Ban Giám đốc",
        VaiTroMa.QuanLyCoSo => "Quản lý cơ sở",
        VaiTroMa.TuVanVien => "Tư vấn viên",
        VaiTroMa.Cskh => "CSKH & quản lý lớp học",
        _ => ma,
    };
}
