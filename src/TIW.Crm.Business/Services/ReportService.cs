using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record KyBaoCao(int Thang, int Nam)
{
    public DateTime Tu => new(Nam, Thang, 1);
    public DateTime Den => Tu.AddMonths(1);
    public KyBaoCao Truoc => Tu.AddMonths(-1) is var d ? new(d.Month, d.Year) : this;
    public string Ten => $"Tháng {Thang}/{Nam}";
}

public sealed record DongSo(string Ten, string MaSo, decimal KyNay, decimal KyTruoc, bool Dam = false);
public sealed record BaoCao01(KyBaoCao Ky, string TenDonVi, List<DongSo> TiepNhan, List<DongSo> TrangThai, List<DongSo> HieuQua, DateTime NgayLap);
public sealed record DongTuVan(int Stt, string MaNguoiDung, string HoTen, int LeadDuocPhan, int SoLanTuongTac, int DaChuyenDoi, decimal TyLe, decimal TyLeKyTruoc, int QuaHan);
public sealed record BaoCao02(KyBaoCao Ky, string TenDonVi, List<DongTuVan> Dong, DongTuVan Tong, int SoNgayQuaHan, DateTime NgayLap);
public sealed record DongMucDiem(string Ten, string MaSo, int SoLead, int DaChuyenDoi, decimal? TyLeThucTe);
public sealed record BaoCao03(KyBaoCao Ky, string TenDonVi, List<DongMucDiem> PhanBo, DongMucDiem Tong, int CaoDangTheoDoi, int CaoRoiBo,
    int CaoQuaHan, string? PhienBanModel, DateTime? CapNhatGanNhat, string LichCapNhat, decimal NguongCao, decimal NguongThap, DateTime NgayLap);

/// <summary>Báo cáo - thống kê (mục 3.5.1.4): BC_01 tiếp nhận & chuyển đổi lead, BC_02 kết quả tư vấn viên, BC_03 dự đoán theo mức điểm.</summary>
public sealed class ReportService(CrmDbContext db, IClock clock, IOptions<DuDoanOptions> du, IOptions<NghiepVuOptions> nv)
{
    private IQueryable<Lead> Leads(UserScope u, string? maCoSo)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        return string.IsNullOrEmpty(cs) ? db.Leads : db.Leads.Where(l => l.MaCoSo == cs);
    }

    public async Task<string> TenDonViAsync(UserScope u, string? maCoSo, CancellationToken ct = default)
    {
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        if (string.IsNullOrEmpty(cs)) return "Toàn hệ thống The IELTS Workshop";
        return (await db.CoSos.FindAsync([cs], ct))?.TenCoSo ?? cs;
    }

    public async Task<BaoCao01> BaoCao01Async(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var nguon = await db.DanhMucNguonLeads.AsNoTracking().Select(n => n.TenNguon).ToListAsync(ct);
        async Task<(Dictionary<string, int> Nguon, Dictionary<string, int> TT, int Tong, int TuongTac)> Dem(KyBaoCao k)
        {
            var q = Leads(u, maCoSo).Where(l => l.NgayTao >= k.Tu && l.NgayTao < k.Den);
            var n = await q.GroupBy(l => l.ChiTiet!.NguonLead).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
            var t = await q.GroupBy(l => l.TrangThai).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
            var tt = await q.SumAsync(l => l.LichSuChamSocs.Count(), ct);
            return (n, t, await q.CountAsync(ct), tt);
        }
        var a = await Dem(ky);
        var b = await Dem(ky.Truoc);
        var dsNguon = nguon.Union(a.Nguon.Keys).Union(b.Nguon.Keys).Distinct().ToList();
        var tiepNhan = dsNguon.Select((n, i) => new DongSo($"{i + 1}. Lead từ {n}", (110 + i * 10).ToString(), a.Nguon.GetValueOrDefault(n), b.Nguon.GetValueOrDefault(n))).ToList();
        var maTong = string.Join("+", tiepNhan.Select(x => x.MaSo));
        tiepNhan.Add(new DongSo($"TỔNG LEAD TIẾP NHẬN (100 = {maTong})", "100", a.Tong, b.Tong, true));
        var trangThai = TrangThaiLead.TatCa.Select((s, i) => new DongSo($"{i + 1}. {s}", (210 + i * 10).ToString(), a.TT.GetValueOrDefault(s), b.TT.GetValueOrDefault(s))).ToList();
        trangThai.Add(new DongSo("TỔNG LEAD THEO TRẠNG THÁI (200 = 210+220+230+240+250)", "200", a.TT.Values.Sum(), b.TT.Values.Sum(), true));
        static decimal TyLe(int x, int n) => n == 0 ? 0 : Math.Round(100m * x / n, 1);
        var hieuQua = new List<DongSo>
        {
            new("1. Tỷ lệ chuyển đổi (%) (310 = 240 / 100 x 100)", "310", TyLe(a.TT.GetValueOrDefault(TrangThaiLead.DaChuyenDoi), a.Tong), TyLe(b.TT.GetValueOrDefault(TrangThaiLead.DaChuyenDoi), b.Tong)),
            new("2. Số lần tương tác trung bình trên mỗi lead", "320", a.Tong == 0 ? 0 : Math.Round((decimal)a.TuongTac / a.Tong, 1), b.Tong == 0 ? 0 : Math.Round((decimal)b.TuongTac / b.Tong, 1)),
        };
        return new BaoCao01(ky, await TenDonViAsync(u, maCoSo, ct), tiepNhan, trangThai, hieuQua, clock.Now);
    }

    public async Task<BaoCao02> BaoCao02Async(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        var tuVan = await db.NguoiDungs.AsNoTracking().Where(n => n.MaVaiTro == VaiTroMa.TuVanVien && (cs == null || cs == "" || n.MaCoSo == cs))
            .OrderBy(n => n.MaNguoiDung).ToListAsync(ct);
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        async Task<Dictionary<string, (int Phan, int CD)>> Dem(KyBaoCao k) =>
            (await Leads(u, maCoSo).Where(l => l.NgayTao >= k.Tu && l.NgayTao < k.Den).GroupBy(l => l.MaNguoiDung)
                .Select(g => new { g.Key, N = g.Count(), CD = g.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi) }).ToListAsync(ct))
            .ToDictionary(x => x.Key, x => (x.N, x.CD));
        var a = await Dem(ky);
        var b = await Dem(ky.Truoc);
        var tuongTac = await db.LichSuChamSocs.Where(x => x.NgayTuongTac >= ky.Tu && x.NgayTuongTac < ky.Den && (cs == null || cs == "" || x.Lead!.MaCoSo == cs))
            .GroupBy(x => x.MaNguoiDung).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var quaHan = await Leads(u, maCoSo).Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai) && l.LichSuChamSocs.Any()
                                                        && l.LichSuChamSocs.Max(x => x.NgayTuongTac) < moc)
            .GroupBy(l => l.MaNguoiDung).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        static decimal TyLe(int x, int n) => n == 0 ? 0 : Math.Round(100m * x / n, 1);
        var dong = tuVan.Where(t => t.TrangThai == TrangThaiNguoiDung.HoatDong || a.ContainsKey(t.MaNguoiDung) || tuongTac.ContainsKey(t.MaNguoiDung))
            .Select((t, i) =>
            {
                var x = a.GetValueOrDefault(t.MaNguoiDung);
                var y = b.GetValueOrDefault(t.MaNguoiDung);
                return new DongTuVan(i + 1, t.MaNguoiDung, t.HoTen, x.Phan, tuongTac.GetValueOrDefault(t.MaNguoiDung), x.CD, TyLe(x.CD, x.Phan), TyLe(y.CD, y.Phan), quaHan.GetValueOrDefault(t.MaNguoiDung));
            }).ToList();
        var sumA = (Phan: dong.Sum(d => d.LeadDuocPhan), CD: dong.Sum(d => d.DaChuyenDoi));
        var sumB = (Phan: b.Values.Sum(v => v.Phan), CD: b.Values.Sum(v => v.CD));
        var tong = new DongTuVan(0, "", "TỔNG CỘNG", sumA.Phan, dong.Sum(d => d.SoLanTuongTac), sumA.CD, TyLe(sumA.CD, sumA.Phan), TyLe(sumB.CD, sumB.Phan), dong.Sum(d => d.QuaHan));
        return new BaoCao02(ky, await TenDonViAsync(u, maCoSo, ct), dong, tong, nv.Value.SoNgayQuaHanTuongTac, clock.Now);
    }

    public async Task<BaoCao03> BaoCao03Async(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var o = du.Value;
        var q = Leads(u, maCoSo).Where(l => l.NgayTao >= ky.Tu && l.NgayTao < ky.Den);
        var rows = await q.Select(l => new { l.DiemDuDoan, l.TrangThai, Cuoi = l.LichSuChamSocs.Max(x => (DateTime?)x.NgayTuongTac) }).ToListAsync(ct);
        static decimal? TyLe(int x, int n) => n == 0 ? null : Math.Round(100m * x / n, 1);
        DongMucDiem Dong(string ten, string ma, Func<decimal?, bool> f)
        {
            var nhom = rows.Where(r => f(r.DiemDuDoan)).ToList();
            var cd = nhom.Count(r => r.TrangThai == TrangThaiLead.DaChuyenDoi);
            return new DongMucDiem(ten, ma, nhom.Count, cd, TyLe(cd, nhom.Count));
        }
        var phanBo = new List<DongMucDiem>
        {
            Dong($"1. Mức cao (từ {o.NguongCao:P0})", "110", d => d >= o.NguongCao),
            Dong($"2. Mức trung bình (từ {o.NguongThap:P0} đến dưới {o.NguongCao:P0})", "120", d => d >= o.NguongThap && d < o.NguongCao),
            Dong($"3. Mức thấp (dưới {o.NguongThap:P0})", "130", d => d < o.NguongThap),
        };
        var chuaCo = Dong("4. Chưa có điểm dự đoán", "140", d => d == null);
        if (chuaCo.SoLead > 0) phanBo.Add(chuaCo);
        var tongCd = rows.Count(r => r.TrangThai == TrangThaiLead.DaChuyenDoi);
        var tong = new DongMucDiem($"TỔNG CỘNG (100 = {string.Join("+", phanBo.Select(p => p.MaSo))})", "100", rows.Count, tongCd, TyLe(tongCd, rows.Count));
        var cao = rows.Where(r => r.DiemDuDoan >= o.NguongCao).ToList();
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        var dangXuLy = cao.Where(r => r.TrangThai is TrangThaiLead.DangTuVan or TrangThaiLead.DaHenTest).ToList();
        var model = await Leads(u, maCoSo).Where(l => l.NgayDuDoan != null).OrderByDescending(l => l.NgayDuDoan)
            .Select(l => new { l.PhienBanModel, l.NgayDuDoan }).FirstOrDefaultAsync(ct);
        return new BaoCao03(ky, await TenDonViAsync(u, maCoSo, ct), phanBo, tong, dangXuLy.Count, cao.Count(r => r.TrangThai == TrangThaiLead.RoiBo),
            dangXuLy.Count(r => r.Cuoi == null || r.Cuoi < moc), model?.PhienBanModel, model?.NgayDuDoan,
            $"Mỗi ngày lúc {o.GioCapNhatHangNgay} và khi lead có thay đổi", o.NguongCao, o.NguongThap, clock.Now);
    }
}
