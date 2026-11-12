using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Data;

namespace TIW.Crm.Web.Infrastructure;

public sealed record MucThongBao(string NoiDung, string Url, int So);

/// <summary>Chuông thông báo theo vai trò (lead quá hạn chăm sóc, học viên chờ xếp lớp, yêu cầu quá hạn...).</summary>
public sealed class ThongBaoViewComponent(LeadService leads, DaoTaoService daoTao, CrmDbContext db, IClock clock, IOptions<NghiepVuOptions> nv) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var u = ((System.Security.Claims.ClaimsPrincipal)User).ToScope();
        var ds = new List<MucThongBao>();
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        if (u.LaTVV || u.LaQLCS)
        {
            var dang = leads.PhamVi(u).Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai));
            var quaHan = await dang.CountAsync(l => l.LichSuChamSocs.Any() && l.LichSuChamSocs.Max(x => x.NgayTuongTac) < moc);
            var chuaLh = await dang.CountAsync(l => !l.LichSuChamSocs.Any());
            if (quaHan > 0) ds.Add(new($"{quaHan} lead quá {nv.Value.SoNgayQuaHanTuongTac} ngày chưa tương tác", "/Lead?TuongTac=quahan", quaHan));
            if (chuaLh > 0) ds.Add(new($"{chuaLh} lead chưa được liên hệ lần nào", "/Lead?TuongTac=chua", chuaLh));
        }
        if (u.LaCSKH || u.LaQLCS)
        {
            var cho = await daoTao.DemChoXepLopAsync(u);
            if (cho > 0 && u.LaCSKH) ds.Add(new($"{cho} học viên mới chờ xếp lớp", "/HocVien?cho=true", cho));
            var mocYc = clock.Now.AddDays(-nv.Value.SoNgayQuaHanYeuCau);
            var kh = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
            var yc = db.YeuCauHoTros.Where(y => kh.Contains(y.MaKhachHang) && y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet);
            var moi = await yc.CountAsync(y => y.TrangThai == TrangThaiYeuCau.Moi);
            var qh = await yc.CountAsync(y => y.NgayTao <= mocYc);
            if (moi > 0 && u.LaCSKH) ds.Add(new($"{moi} yêu cầu hỗ trợ mới chưa có người nhận", "/YeuCau", moi));
            if (qh > 0) ds.Add(new($"{qh} yêu cầu hỗ trợ quá {nv.Value.SoNgayQuaHanYeuCau} ngày chưa giải quyết", "/YeuCau", qh));
        }
        return View(ds);
    }
}
