using System.Globalization;

namespace TIW.Crm.Web.Infrastructure;

/// <summary>Một chuỗi số liệu trên biểu đồ cột (tên hiển thị ở chú giải + lớp CSS màu).</summary>
public sealed record ChuoiCot(string Ten, string LopMau);

/// <summary>
/// Biểu đồ cột theo tháng (SVG vẽ phía máy chủ). Nhiều chuỗi thì xếp chồng; mỗi cột có chú thích khi rê chuột
/// và bảng số liệu đi kèm. Một biểu đồ chỉ dùng một trục giá trị.
/// </summary>
public sealed record BieuDoCot(string TieuDe, IReadOnlyList<string> Nhan, IReadOnlyList<ChuoiCot> Chuoi, IReadOnlyList<decimal[]> GiaTri,
    string DonVi, string? GhiChu = null)
{
    public decimal Tong(int i) => GiaTri[i].Sum();

    private decimal LonNhat => Nhan.Select((_, i) => Tong(i)).DefaultIfEmpty(0).Max();

    /// <summary>Khoảng cách giữa hai vạch lưới: mốc dễ đọc (1, 2, 2.5, 5 × 10^n) sao cho trục có tối đa khoảng 4-5 vạch.</summary>
    public decimal BuocTruc
    {
        get
        {
            var tho = LonNhat / 4;
            if (tho <= 0) return 1;
            var mu = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)tho)));
            foreach (var b in new[] { 1m, 2m, 2.5m, 5m, 10m })
                if (b * mu >= tho) return b * mu;
            return 10 * mu;
        }
    }

    /// <summary>Đỉnh trục: bội số nhỏ nhất của bước lưới không thấp hơn giá trị lớn nhất (102 -> 150 thay vì 200).</summary>
    public decimal TranTruc => LonNhat <= 0 ? 4 : Math.Ceiling(LonNhat / BuocTruc) * BuocTruc;

    /// <summary>Số khoảng lưới trên trục.</summary>
    public int SoVachLuoi => LonNhat <= 0 ? 4 : (int)(TranTruc / BuocTruc);

    /// <summary>Thẻ &lt;text&gt; của SVG (trùng tên thẻ đặc biệt của Razor nên dựng ở C#, nội dung được mã hóa HTML).</summary>
    public static Microsoft.AspNetCore.Html.IHtmlContent Chu(double x, double y, string anchor, string noiDung, string? lop = null)
    {
        static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
        var cls = lop != null ? $" class=\"{lop}\"" : "";
        return new Microsoft.AspNetCore.Html.HtmlString(
            $"<text{cls} x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\">{System.Net.WebUtility.HtmlEncode(noiDung)}</text>");
    }

    public static string So(decimal v) => v == Math.Floor(v) ? v.ToString("#,0", Vi) : v.ToString("#,0.0", Vi);

    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
}

/// <summary>Một dòng của biểu đồ thanh ngang: nhãn, giá trị, và (tùy chọn) dòng phụ như "đã chuyển đổi 12 · 18,5%".</summary>
public sealed record ThanhNgang(string Nhan, decimal GiaTri, string? Phu = null);

public sealed record BieuDoNgang(IReadOnlyList<ThanhNgang> Dong, string DonVi, string? LopMau = null, string RongRong = "Chưa có dữ liệu trong kỳ.")
{
    public decimal Max => Dong.Select(d => d.GiaTri).DefaultIfEmpty(0).Max();
}
