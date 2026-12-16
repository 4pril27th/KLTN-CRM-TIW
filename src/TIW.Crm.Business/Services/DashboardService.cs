using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Data;

namespace TIW.Crm.Business.Services;

public sealed record PheuLead(IReadOnlyDictionary<string, int> TheoTrangThai)
{
    public int Max => TheoTrangThai.Values.DefaultIfEmpty(0).Max();
}

public sealed record TongQuanTuVan(int DangPhuTrach, int Moi, int DangTuVan, int DaHenTest, int CanLienHe, int QuaHan, int ChuaLienHe,
    int DiemCao, int ChuyenDoiThang, int LeadThang, decimal TyLeThang, PheuLead Pheu, List<LeadListItem> UuTien, List<LeadListItem> NhacLich, DateTime? CapNhatDiem);

/// <summary>Chỉ số kinh doanh trong kỳ: lượt ghi danh (khóa học bán được), doanh thu, trong đó số lượt ghi danh lần đầu / học viên cũ học tiếp.</summary>
public sealed record ChiSoKinhDoanh(int SoKhoaBan, decimal DoanhThu, int LanDau, int HocTiep);
public sealed record DongNguon(string Nguon, int SoLead, int DaChuyenDoi);
public sealed record TongQuanQuanLy(int LeadThang, int LeadThangTruoc, int ChuyenDoiThang, decimal TyLe, int DangXuLy, int QuaHan, int YeuCauMo, int YeuCauQuaHan,
    PheuLead Pheu, List<DongTuVan> TuVan, List<DongNguon> Nguon, ChiSoKinhDoanh KinhDoanh, List<(string MaCoSo, string TenCoSo, int Lead, int ChuyenDoi)> CoSo);

/// <summary>Số liệu màn hình Tổng quan theo vai trò.</summary>
public sealed class DashboardService(CrmDbContext db, IClock clock, LeadService leads, ReportService reports, IOptions<DuDoanOptions> du, IOptions<NghiepVuOptions> nv)
{
    /// <summary>Số ngày lead chưa được liên hệ: tính từ lần tương tác gần nhất; lead chưa từng liên hệ thì tính từ ngày tạo.</summary>
    public static int SoNgayChuaLienHe(LeadListItem x, DateTime homNay) => Math.Max(0, (homNay.Date - (x.LanTuongTacCuoi ?? x.NgayTao).Date).Days);

    public async Task<TongQuanTuVan> TuVanVienAsync(UserScope u, CancellationToken ct = default)
    {
        var q = leads.PhamVi(u);
        var dang = q.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai));
        var tt = await dang.GroupBy(l => l.TrangThai).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        var quaHan = await dang.CountAsync(l => l.LichSuChamSocs.Any() && l.LichSuChamSocs.Max(x => x.NgayTuongTac) < moc, ct);
        var chuaLh = await dang.CountAsync(l => !l.LichSuChamSocs.Any(), ct);
        var cao = await dang.CountAsync(l => l.DiemDuDoan >= du.Value.NguongCao, ct);
        var dauThang = new DateTime(clock.Now.Year, clock.Now.Month, 1);
        // kết quả cá nhân trong tháng: lead CHỐT trong tháng (NgayCapNhat của lead đã kết thúc = thời điểm chốt)
        var chotThang = q.Where(l => !TrangThaiLead.DangXuLy.Contains(l.TrangThai) && l.ChiTiet!.NgayCapNhat >= dauThang);
        var leadThang = await chotThang.CountAsync(ct);
        var cdThang = await chotThang.CountAsync(l => l.TrangThai == TrangThaiLead.DaChuyenDoi, ct);
        var pheu = await q.Where(l => l.NgayTao >= dauThang.AddMonths(-2) || TrangThaiLead.DangXuLy.Contains(l.TrangThai))
            .GroupBy(l => l.TrangThai).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        // Lead ưu tiên liên hệ hôm nay: TOÀN BỘ lead đang xử lý chưa được chăm sóc trong hôm nay, xếp theo số ngày chưa liên hệ
        // giảm dần (từ lần tương tác gần nhất; lead mới chưa từng liên hệ thì tính từ ngày tạo), cùng số ngày thì theo điểm dự đoán giảm dần.
        var homNay = clock.Now.Date;
        var chuaChamSoc = await leads.TimKiemAsync(dang.Where(l => !l.LichSuChamSocs.Any(x => x.NgayTuongTac >= homNay)),
            new LeadFilter { PageSize = 100_000 }, ct);
        var dsUuTien = chuaChamSoc.Items.OrderByDescending(x => SoNgayChuaLienHe(x, homNay))
            .ThenBy(x => x.DiemDuDoan == null).ThenByDescending(x => x.DiemDuDoan).ThenBy(x => x.MaLead).ToList();
        var nhac = await leads.NhacLichAsync(u, 5, ct);
        var capNhat = await dang.MaxAsync(l => l.NgayDuDoan, ct);
        return new TongQuanTuVan(tt.Values.Sum(), tt.GetValueOrDefault(TrangThaiLead.Moi), tt.GetValueOrDefault(TrangThaiLead.DangTuVan), tt.GetValueOrDefault(TrangThaiLead.DaHenTest),
            dsUuTien.Count, quaHan, chuaLh, cao, cdThang, leadThang, leadThang == 0 ? 0 : Math.Round(100m * cdThang / leadThang, 1),
            new PheuLead(TrangThaiLead.TatCa.ToDictionary(s => s, s => pheu.GetValueOrDefault(s))), dsUuTien, nhac, capNhat);
    }

    public async Task<TongQuanQuanLy> QuanLyAsync(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        var q = string.IsNullOrEmpty(cs) ? db.Leads.AsQueryable() : db.Leads.Where(l => l.MaCoSo == cs);
        var thang = q.Where(l => l.NgayTao >= ky.Tu && l.NgayTao < ky.Den);
        var leadThang = await thang.CountAsync(ct);
        var leadTruoc = await q.CountAsync(l => l.NgayTao >= ky.Truoc.Tu && l.NgayTao < ky.Truoc.Den, ct);
        var cd = await thang.CountAsync(l => l.TrangThai == TrangThaiLead.DaChuyenDoi, ct);
        var dang = q.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai));
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        var mocYc = clock.Now.AddDays(-nv.Value.SoNgayQuaHanYeuCau);
        var ycQ = string.IsNullOrEmpty(cs) ? db.YeuCauHoTros.AsQueryable()
            : db.YeuCauHoTros.Where(y => y.KhachHang!.HocViens.Any(h => h.MaCoSo == cs));
        var pheu = await thang.GroupBy(l => l.TrangThai).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var nguon = (await thang.GroupBy(l => l.ChiTiet!.NguonLead)
                .Select(g => new { g.Key, N = g.Count(), CD = g.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi) }).ToListAsync(ct))
            .Select(x => new DongNguon(x.Key, x.N, x.CD)).OrderByDescending(x => x.SoLead).ToList();
        var gd = db.GhiDanhs.Where(g => g.NgayDangKy >= ky.Tu && g.NgayDangKy < ky.Den && (string.IsNullOrEmpty(cs) || g.LopHoc!.MaCoSo == cs));
        var soGd = await gd.CountAsync(ct);
        var soLanDau = await gd.CountAsync(g => !db.GhiDanhs.Any(x => x.MaHocVien == g.MaHocVien && (x.NgayDangKy < g.NgayDangKy || (x.NgayDangKy == g.NgayDangKy && string.Compare(x.MaGhiDanh, g.MaGhiDanh) < 0))), ct);
        var kd = new ChiSoKinhDoanh(soGd, await gd.SumAsync(g => (decimal?)g.LopHoc!.KhoaHoc!.DonGia, ct) ?? 0, soLanDau, soGd - soLanDau);
        var coSo = new List<(string, string, int, int)>();
        if (u.LaBGD)
        {
            var theoCs = await db.Leads.Where(l => l.NgayTao >= ky.Tu && l.NgayTao < ky.Den).GroupBy(l => l.MaCoSo)
                .Select(g => new { g.Key, N = g.Count(), CD = g.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi) }).ToListAsync(ct);
            foreach (var c in await db.CoSoKinhDoanh().AsNoTracking().OrderBy(c => c.MaCoSo).ToListAsync(ct))   // không gồm Văn phòng Trung tâm
            {
                var x = theoCs.FirstOrDefault(t => t.Key == c.MaCoSo);
                coSo.Add((c.MaCoSo, c.TenCoSo, x?.N ?? 0, x?.CD ?? 0));
            }
        }
        var bc2 = await reports.BaoCao02Async(u, ky, maCoSo, ct);
        return new TongQuanQuanLy(leadThang, leadTruoc, cd, leadThang == 0 ? 0 : Math.Round(100m * cd / leadThang, 1), await dang.CountAsync(ct),
            await dang.CountAsync(l => l.LichSuChamSocs.Any() && l.LichSuChamSocs.Max(x => x.NgayTuongTac) < moc, ct),
            await ycQ.CountAsync(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet, ct),
            await ycQ.CountAsync(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && y.NgayTao <= mocYc, ct),
            new PheuLead(TrangThaiLead.TatCa.ToDictionary(s => s, s => pheu.GetValueOrDefault(s))), bc2.Dong, nguon, kd, coSo);
    }
}
