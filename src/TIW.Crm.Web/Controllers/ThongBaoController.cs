using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>Thông báo gửi riêng cho người dùng: điều chuyển lead/yêu cầu (UC_15), học viên mới sau chuyển đổi.</summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class ThongBaoController(ThongBaoService thongBao) : CrmController
{
    public async Task<IActionResult> Index()
    {
        ViewBag.ChuaDoc = await thongBao.DemChuaDocAsync(U);
        return View(await thongBao.MoiNhatAsync(U, 100));
    }

    /// <summary>Mở thông báo: đánh dấu đã đọc rồi chuyển tới trang liên quan.</summary>
    public async Task<IActionResult> Mo(string id)
    {
        var lienKet = await thongBao.MoAsync(U, id);
        return !string.IsNullOrEmpty(lienKet) && Url.IsLocalUrl(lienKet) ? Redirect(lienKet) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DocTatCa()
    {
        var n = await thongBao.DocTatCaAsync(U);
        ThongBao(n > 0 ? $"Đã đánh dấu {n} thông báo là đã đọc." : "Không còn thông báo chưa đọc.");
        return QuayLai(Url.Action(nameof(Index))!);
    }
}
