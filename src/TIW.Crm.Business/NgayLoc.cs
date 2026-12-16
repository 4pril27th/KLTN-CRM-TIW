using System.Globalization;

namespace TIW.Crm.Business;

/// <summary>Đọc ngày từ tham số bộ lọc: chấp nhận yyyy-MM-dd (ô ngày gửi lên) và dd/MM/yyyy (đường dẫn dán tay).</summary>
public static class NgayLoc
{
    private static readonly string[] DinhDang = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"];

    public static DateTime? Doc(string? s) =>
        !string.IsNullOrWhiteSpace(s) && DateTime.TryParseExact(s.Trim(), DinhDang, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.Date : null;

    /// <summary>Khoảng [tu, den) từ hai ngày đã chọn (cả ngày cuối được tính); thiếu một đầu thì để mở.</summary>
    public static (DateTime? Tu, DateTime? Den) Khoang(string? tu, string? den)
    {
        var a = Doc(tu);
        var b = Doc(den);
        if (a != null && b != null && b < a) (a, b) = (b, a);
        return (a, b?.AddDays(1));
    }
}

/// <summary>
/// Bộ lọc chung của các danh sách tổng: cơ sở (chỉ Ban Giám đốc chọn được), nhân viên phụ trách (tư vấn viên / nhân viên CSKH tùy danh sách)
/// và khoảng ngày. Tham số trên đường dẫn: coSo, nv, tu, den.
/// </summary>
public sealed class BoLoc
{
    public string? CoSo { get; set; }
    public string? Nv { get; set; }
    public string? Tu { get; set; }
    public string? Den { get; set; }

    /// <summary>Cơ sở được lọc: chỉ Ban Giám đốc chọn cơ sở; các vai trò khác đã bị giới hạn trong cơ sở của mình.</summary>
    public string? CoSoLoc(UserScope u) => u.LaBGD && !string.IsNullOrEmpty(CoSo) ? CoSo : null;
    public string? NvLoc => string.IsNullOrEmpty(Nv) ? null : Nv;
    public (DateTime? Tu, DateTime? Den) Khoang => NgayLoc.Khoang(Tu, Den);
}
