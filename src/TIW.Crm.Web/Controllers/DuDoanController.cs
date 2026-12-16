using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TIW.Crm.Business;
using TIW.Crm.Business.Prediction;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>Xem điểm dự đoán tỉ lệ chuyển đổi (Hình 3.25) - tích hợp dịch vụ dự đoán FastAPI.</summary>
[Authorize(Roles = VaiTroMa.XemLead)]
public class DuDoanController(LeadService leads, ScoringService scoring, IPredictionClient client, IOptions<DuDoanOptions> opt) : CrmController
{
    /// <summary>Tổng quan mô hình + bảng xếp hạng lead đang xử lý theo điểm (tư vấn viên, quản lý cơ sở; Ban Giám đốc không dùng màn hình này).</summary>
    [Authorize(Roles = VaiTroMa.TuVanVien + "," + VaiTroMa.QuanLyCoSo)]
    public async Task<IActionResult> Index(int page = 1)
    {
        var u = U;
        var kq = await leads.LamMoiDiemAsync(u);
        ViewBag.DiemKhaDung = kq.DichVuKhaDung;
        ViewBag.ThongBaoDiem = kq.ThongBao;
        ViewBag.MoHinh = await client.ThongTinMoHinhAsync();
        var dangXuLy = new List<LeadListItem>();
        foreach (var tt in TrangThaiLead.DangXuLy)
            dangXuLy.AddRange((await leads.TimKiemAsync(u, new LeadFilter { TrangThai = tt, PageSize = 2000 })).Items);
        ViewBag.PhanBo = dangXuLy;
        ViewBag.Opt = opt.Value;
        return View(dangXuLy.OrderByDescending(x => x.DiemDuDoan).Skip((Math.Max(1, page) - 1) * 15).Take(15).ToList());
    }

    public async Task<IActionResult> Lead(string id)
    {
        var u = U;
        var lead = await leads.LayAsync(u, id, theoDoi: true);
        var kq = await scoring.ChamDiemAsync([lead], chiLeadDiemCu: true);
        ViewBag.DiemKhaDung = kq.DichVuKhaDung;
        ViewBag.ThongBaoDiem = kq.ThongBao;
        ViewBag.Opt = opt.Value;
        ViewBag.LichSu = await leads.LichSuAsync(id);
        ViewBag.MoHinh = await client.ThongTinMoHinhAsync();
        if (kq.DichVuKhaDung)
        {
            try
            {
                ViewBag.BienDong = await scoring.BienDongDiemAsync(lead, 8);
                ViewBag.GiaiThich = await client.GiaiThichAsync(LeadFeatureDto.Tu(lead.ChiTiet!));
            }
            catch (Exception ex) when (ex is DichVuDuDoanKhongKhaDungException or DuLieuDuDoanKhongHopLeException)
            {
                ViewBag.ThongBaoDiem = ex.Message;
            }
        }
        return View(lead);
    }
}
