using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>Màn hình chính theo vai trò (Hình 3.22).</summary>
public class TongQuanController(DashboardService dash, LeadService leads, YeuCauService yeuCau, TriAnService triAn,
    DaoTaoService daoTao, IClock clock) : CrmController
{
    public async Task<IActionResult> Index(string? tu, string? den, int? thang, int? nam, string? coSo)
    {
        var u = U;
        if (u.LaTVV)
        {
            var kq = await leads.LamMoiDiemAsync(u);
            ViewBag.DiemKhaDung = kq.DichVuKhaDung;
            ViewBag.ThongBaoDiem = kq.ThongBao;
            return View("TuVan", await dash.TuVanVienAsync(u));
        }
        if (u.LaCSKH)
        {
            var now = clock.Now;
            var thangNay = new KyBaoCao(now.Month, now.Year);
            ViewBag.ChiSo = await yeuCau.ChiSoAsync(u, thangNay);
            ViewBag.YeuCau = (await yeuCau.DanhSachAsync(u, null, null, thangNay))
                .Where(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet).OrderByDescending(y => y.QuaHan).ThenBy(y => y.NgayTao).Take(6).ToList();
            ViewBag.HocVienMoi = await daoTao.HocVienAsync(u, null, null, true, 1, 6);
            ViewBag.CanTriAn = await triAn.CanTriAnSapToiAsync(u, 6);
            ViewBag.ChiSoTriAn = await triAn.ChiSoAsync(u);
            return View("Cskh");
        }
        var ky = ChonKy(tu, den, thang, nam);
        ViewBag.CoSo = coSo;
        return View("QuanLy", await dash.QuanLyAsync(u, ky, coSo));
    }
}
