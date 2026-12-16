using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;

namespace TIW.Crm.Web.Infrastructure;

public sealed record MucThongBao(string NoiDung, string Url, int So);

/// <summary>Nội dung chuông thông báo: thông báo gửi riêng cho người dùng (bảng ThongBao) và các việc cần làm tính theo vai trò.</summary>
public sealed record ChuongThongBao(List<ThongBaoItem> TinNhan, int ChuaDoc, List<MucThongBao> ViecCanLam);

/// <summary>
/// Chuông thông báo: điều chuyển lead/yêu cầu, học viên mới sau chuyển đổi (lưu trong bảng ThongBao), kèm nhắc việc theo vai trò
/// (lead quá hạn chăm sóc, học viên mới, yêu cầu quá hạn...).
/// </summary>
public sealed class ThongBaoViewComponent(LeadService leads, DaoTaoService daoTao, YeuCauService yeuCau, ThongBaoService thongBao,
    IClock clock, IOptions<NghiepVuOptions> nv) : ViewComponent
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
            var moi = await daoTao.DemHocVienMoiAsync(u);
            if (moi > 0 && u.LaCSKH) ds.Add(new($"{moi} học viên mới ghi danh trong {DaoTaoService.SoNgayHocVienMoi} ngày", "/HocVien?moi=true", moi));
            var cs = await yeuCau.ChiSoAsync(u, new KyBaoCao(clock.Now.Month, clock.Now.Year));
            if (cs.Moi > 0 && u.LaCSKH) ds.Add(new($"{cs.Moi} yêu cầu hỗ trợ của bạn chưa bắt đầu xử lý", "/YeuCau", cs.Moi));
            if (cs.QuaHan > 0) ds.Add(new($"{cs.QuaHan} yêu cầu hỗ trợ quá {nv.Value.SoNgayQuaHanYeuCau} ngày chưa giải quyết", "/YeuCau", cs.QuaHan));
        }
        var tin = await thongBao.MoiNhatAsync(u, 6);
        var chuaDoc = await thongBao.DemChuaDocAsync(u);
        return View(new ChuongThongBao(tin, chuaDoc, ds));
    }
}
