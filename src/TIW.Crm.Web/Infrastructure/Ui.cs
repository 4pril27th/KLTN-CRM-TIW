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

    public static IHtmlContent MucBadge(decimal? diem, DuDoanOptions o)
    {
        var m = MucDiemHelper.Tinh(diem, o);
        return new HtmlString($"<span class='badge badge-{Fmt.MucCss(m)}'>{(m == MucDiem.ChuaCo ? "Chưa có điểm" : "Mức " + MucDiemHelper.Ten(m).ToLower())}</span>");
    }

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
