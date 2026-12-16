using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>
/// UC_16 - Phân tích, báo cáo theo vai trò: tư vấn viên và CSKH xem số liệu cá nhân và khách hàng mình phục vụ;
/// Quản lý cơ sở xem cơ sở và từng nhân viên; Ban Giám đốc xem toàn công ty và đi sâu vào từng cơ sở.
/// </summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class PhanTichController(PhanTichService phanTich, DanhMucService danhMuc) : CrmController
{
    public async Task<IActionResult> Index(string? tu, string? den, int? thang, int? nam)
    {
        var u = U;
        var ky = ChonKy(tu, den, thang, nam);
        if (u.LaTVV) return View("TuVan", await phanTich.TuVanAsync(u, ky));
        if (u.LaCSKH) return View("Cskh", await phanTich.CskhAsync(u, ky));
        if (u.LaQLCS) return View("CoSo", await phanTich.CoSoAsync(u, ky, u.MaCoSo));
        return View("CongTy", await phanTich.CongTyAsync(u, ky));
    }

    /// <summary>Phân tích một cơ sở: Quản lý cơ sở chỉ xem cơ sở của mình, Ban Giám đốc chọn cơ sở bất kỳ.</summary>
    [Authorize(Roles = VaiTroMa.QuanLy)]
    public async Task<IActionResult> CoSo(string? id, string? tu, string? den, int? thang, int? nam)
    {
        var ky = ChonKy(tu, den, thang, nam);
        ViewBag.DsCoSo = U.LaBGD ? await danhMuc.CoSoKinhDoanhAsync() : [];
        return View("CoSo", await phanTich.CoSoAsync(U, ky, U.LaBGD ? id : U.MaCoSo));
    }
}
