using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http.Extensions;
using TIW.Crm.Business;

namespace TIW.Crm.Web.Infrastructure;

public sealed record PagerModel(int Page, int TotalPages, int From, int To, int Total, string DonVi)
{
    public static PagerModel Tu<T>(PagedResult<T> p, string donVi) => new(p.Page, p.TotalPages, p.From, p.To, p.Total, donVi);
}

/// <summary>Các mảnh giao diện dùng lại: ô điểm dự đoán, URL phân trang giữ bộ lọc.</summary>
public static class Ui
{
    public static IHtmlContent Diem(decimal? diem, DuDoanOptions o, bool khaDung = true)
    {
        if (!khaDung) return new HtmlString("<span class='muted' title='Điểm dự đoán tạm thời chưa khả dụng'>—</span>");
        if (diem is null) return new HtmlString("<span class='muted'>Chưa có</span>");
        var m = MucDiemHelper.Tinh(diem, o);
        var css = Fmt.MucCss(m);
        var pct = Math.Round(diem.Value * 100);
        return new HtmlString($"<div class='score'><span class='pct'>{pct:0}%</span><span class='track'><span class='fill {css}' style='width:{pct:0}%'></span></span>" +
                              $"<span class='badge badge-{css}'>{MucDiemHelper.Ten(m)}</span></div>");
    }

    /// <summary>Ô chỉ số (trang Phân tích): giá trị kỳ này, kèm mức thay đổi so với tháng trước (mũi tên + chữ, không chỉ dựa vào màu).</summary>
    /// <summary>Thẻ chỉ số; có <paramref name="href"/> thì cả thẻ là liên kết mở danh sách tương ứng.</summary>
    public static IHtmlContent Kpi(string nhan, string giaTri, TIW.Crm.Business.Services.ChiSo? ss = null, string? phu = null, bool tangLaTot = true, bool noiBat = false,
        string? href = null)
    {
        static string E(string s) => System.Net.WebUtility.HtmlEncode(s);
        var dong = "";
        if (ss?.ThayDoi is { } d)
        {
            var lop = d == 0 ? "flat" : (d > 0) == tangLaTot ? "up" : "down";
            dong = $"<div class='sub'><span class='delta {lop}'>{(d > 0 ? "▲ " : d < 0 ? "▼ " : "")}{Fmt.Pt(Math.Abs(d))}%</span> so với kỳ trước</div>";
        }
        else if (ss != null)
            dong = $"<div class='sub'>{(ss.KyNay > 0 ? "Kỳ trước chưa phát sinh" : "Chưa phát sinh trong kỳ")}</div>";
        var phuHtml = phu != null ? $"<div class='sub'>{E(phu)}</div>" : "";
        var than = $"<div class='lbl'>{E(nhan)}</div><div class='val'>{E(giaTri)}</div>{dong}{phuHtml}";
        var css = $"kpi{(noiBat ? " hl" : "")}";
        return new HtmlString(href != null ? $"<a class='{css}' href='{E(href)}'>{than}</a>" : $"<div class='{css}'>{than}</div>");
    }

    public static IHtmlContent MucBadge(decimal? diem, DuDoanOptions o)
    {
        var m = MucDiemHelper.Tinh(diem, o);
        return new HtmlString($"<span class='badge badge-{Fmt.MucCss(m)}'>{(m == MucDiem.ChuaCo ? "Chưa có điểm" : "Mức " + MucDiemHelper.Ten(m).ToLower())}</span>");
    }

    /// <summary>Số điện thoại lead dạng che kèm nút hiện nhanh: số đầy đủ chỉ tải khi bấm (GET /Lead/Sdt/{ma}, kiểm tra phạm vi xem lead).</summary>
    public static IHtmlContent SdtChe(string maLead, string? sdt) => SdtCheUrl("/Lead/Sdt/" + Uri.EscapeDataString(maLead), sdt);

    /// <summary>Số điện thoại khách hàng dạng che kèm nút hiện nhanh (GET /KhachHang/Sdt/{ma}: mọi vai trò, trong phạm vi khách hàng được xem).</summary>
    public static IHtmlContent SdtCheKhachHang(string maKhachHang, string? sdt) => SdtCheUrl("/KhachHang/Sdt/" + Uri.EscapeDataString(maKhachHang), sdt);

    private static IHtmlContent SdtCheUrl(string url, string? sdt) =>
        new HtmlString($"<span class='sdt' data-sdt-url='{System.Net.WebUtility.HtmlEncode(url)}'><span class='so'>{System.Net.WebUtility.HtmlEncode(Fmt.MaskSdt(sdt))}</span>" +
                       $"<button type='button' class='sdt-btn' data-sdt-toggle title='Hiện số điện thoại' aria-label='Hiện số điện thoại'>{Icon.Svg("eye", 15, "hien")}{Icon.Svg("eye-off", 15, "an")}</button></span>");

    public static string PageUrl(HttpRequest req, int page, string key = "Page")
    {
        var q = QueryHelpers(req, key);
        q.Add(key, page.ToString());
        return req.Path + q.ToQueryString();
    }

    public static string Url(HttpRequest req, params (string Key, string? Value)[] set)
    {
        var q = QueryHelpers(req, set.Select(s => s.Key).Concat(["Page", "page", "chon"]).ToArray());
        foreach (var (k, v) in set) if (!string.IsNullOrEmpty(v)) q.Add(k, v);
        return req.Path + q.ToQueryString();
    }

    private static QueryBuilder QueryHelpers(HttpRequest req, params string[] bo)
    {
        var qb = new QueryBuilder();
        foreach (var kv in req.Query)
            if (!bo.Contains(kv.Key, StringComparer.OrdinalIgnoreCase))
                foreach (var v in kv.Value) if (!string.IsNullOrEmpty(v)) qb.Add(kv.Key, v!);
        return qb;
    }
}

/// <summary>Cấu hình hiển thị của bộ lọc chung (_BoLocChung): nhãn ô nhân viên (null = không lọc theo nhân viên) và có lọc theo khoảng ngày hay không.</summary>
public sealed record BoLocChungVm(string? NhanNv = null, string? NhanNgay = null);

/// <summary>Ô chọn khoảng ngày "Từ ngày ... đến ngày ..." (tham số tu/den, gửi dạng yyyy-MM-dd).</summary>
public sealed record KhoangNgayVm(DateTime? Tu, DateTime? Den, string? Nhan = null)
{
    public static KhoangNgayVm TuKy(TIW.Crm.Business.Services.KyBaoCao ky, string? nhan = null) => new(ky.Tu, ky.DenNgay, nhan);
}

public static class KyQs
{
    /// <summary>Tham số đường dẫn của một kỳ: "tu=yyyy-MM-dd&amp;den=yyyy-MM-dd" (đến ngày được tính).</summary>
    public static string Of(TIW.Crm.Business.Services.KyBaoCao ky) => $"tu={ky.Tu:yyyy-MM-dd}&den={ky.DenNgay:yyyy-MM-dd}";
}
