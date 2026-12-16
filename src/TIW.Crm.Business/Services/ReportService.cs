using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

/// <summary>Kỳ báo cáo/phân tích: từ ngày <see cref="Tu"/> đến hết ngày <see cref="DenNgay"/> (<see cref="Den"/> là mốc không lấy).
/// Kỳ trọn một tháng hiển thị "Tháng m/yyyy"; kỳ chọn tự do hiển thị "Từ ngày ... đến ngày ...".</summary>
public sealed record KyBaoCao
{
    public DateTime Tu { get; }
    public DateTime Den { get; }

    public KyBaoCao(DateTime tu, DateTime den)
    {
        tu = tu.Date; den = den.Date;
        if (den <= tu) den = tu.AddDays(1);
        Tu = tu; Den = den;
    }

    public KyBaoCao(int thang, int nam) : this(new DateTime(nam, thang, 1), new DateTime(nam, thang, 1).AddMonths(1)) { }

    /// <summary>Kỳ từ ngày đến ngày (cả hai ngày đều tính).</summary>
    public static KyBaoCao TuNgay(DateTime tuNgay, DateTime denNgay) =>
        denNgay.Date < tuNgay.Date ? new(denNgay, tuNgay.AddDays(1)) : new(tuNgay, denNgay.AddDays(1));

    public DateTime DenNgay => Den.AddDays(-1);
    public bool TronThang => Tu.Day == 1 && Den == Tu.AddMonths(1);
    public int Thang => DenNgay.Month;
    public int Nam => DenNgay.Year;
    public int SoNgay => (int)(Den - Tu).TotalDays;

    /// <summary>Kỳ liền trước có cùng độ dài (kỳ trọn tháng thì là tháng trước).</summary>
    public KyBaoCao Truoc => TronThang ? new(Tu.AddMonths(-1), Tu) : new(Tu.AddDays(-SoNgay), Tu);

    public string Ten => TronThang ? $"Tháng {Tu.Month}/{Tu.Year}" : $"Từ ngày {Tu:dd/MM/yyyy} đến ngày {DenNgay:dd/MM/yyyy}";
    /// <summary>Nhãn ngắn cho tiêu đề cột: "Tháng 11/2026" hoặc "01/11 - 15/11/2026".</summary>
    public string TenNgan => TronThang ? $"Tháng {Tu.Month}/{Tu.Year}"
        : Tu.Year == DenNgay.Year ? $"{Tu:dd/MM} - {DenNgay:dd/MM/yyyy}" : $"{Tu:dd/MM/yyyy} - {DenNgay:dd/MM/yyyy}";
    public bool Chua(DateTime d) => d >= Tu && d < Den;
}

public sealed record DongSo(string Ten, string MaSo, decimal KyNay, decimal KyTruoc, bool Dam = false, bool PhanTram = false);
public sealed record BaoCao01(KyBaoCao Ky, string TenDonVi, List<DongSo> TiepNhan, List<DongSo> TrangThai, List<DongSo> HieuQua, DateTime NgayLap);
public sealed record DongTuVan(int Stt, string MaNguoiDung, string HoTen, int LeadDuocPhan, int SoLanTuongTac, int DaChuyenDoi, decimal TyLe, decimal TyLeKyTruoc, int QuaHan);
public sealed record BaoCao02(KyBaoCao Ky, string TenDonVi, List<DongTuVan> Dong, DongTuVan Tong, int SoNgayQuaHan, DateTime NgayLap);
public sealed record DongMucDiem(string Ten, string MaSo, int SoLead, int DaChuyenDoi, decimal? TyLeThucTe);
public sealed record BaoCao03(KyBaoCao Ky, string TenDonVi, List<DongMucDiem> PhanBo, DongMucDiem Tong, int CaoDangTheoDoi, int CaoRoiBo,
    int CaoQuaHan, string? PhienBanModel, DateTime? CapNhatGanNhat, string LichCapNhat, decimal NguongCao, decimal NguongThap, DateTime NgayLap);
public sealed record BaoCao04(KyBaoCao Ky, string TenDonVi, List<DongSo> TheoKhoaHoc, List<DongSo> TheoThanhToan, List<DongSo> ChiTieuKhac, DateTime NgayLap);
public sealed record DongCoSoBaoCao(int Stt, string MaCoSo, string TenCoSo, int LeadTiepNhan, int DaChuyenDoi, decimal TyLe, int LuotGhiDanh,
    decimal DoanhThu, decimal DoanhThuKyTruoc, decimal? TangGiam, decimal TyTrong, int HocVienDangHoc);
public sealed record BaoCao05(KyBaoCao Ky, string TenDonVi, List<DongCoSoBaoCao> Dong, DongCoSoBaoCao Tong, DateTime NgayLap);
public sealed record BaoCao06(KyBaoCao Ky, string TenDonVi, List<DongSo> YeuCau, List<DongSo> XuLy, List<DongSo> TriAn, List<DongSo> KhachHang,
    int SoNgayQuaHan, DateTime NgayLap);

/// <summary>Báo cáo - thống kê (mục 3.5.1.4): BC_01 tiếp nhận & chuyển đổi lead, BC_02 kết quả tư vấn viên, BC_03 dự đoán theo mức điểm;
/// bổ sung cho Ban Giám đốc: BC_04 doanh thu, BC_05 kết quả kinh doanh theo cơ sở, BC_06 chăm sóc khách hàng.</summary>
public sealed class ReportService(CrmDbContext db, IClock clock, IOptions<DuDoanOptions> du, IOptions<NghiepVuOptions> nv)
{
    private static decimal TyLe(decimal x, decimal n) => n == 0 ? 0 : Math.Round(100m * x / n, 1);

    /// <summary>Cơ sở của báo cáo: Ban Giám đốc chọn (rỗng = toàn hệ thống), Quản lý cơ sở luôn là cơ sở của mình.</summary>
    private static string? CoSoBaoCao(UserScope u, string? maCoSo)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        return string.IsNullOrEmpty(cs) ? null : cs;
    }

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
            new("1. Tỷ lệ chuyển đổi (%) (310 = 240 / 100 x 100)", "310", TyLe(a.TT.GetValueOrDefault(TrangThaiLead.DaChuyenDoi), a.Tong), TyLe(b.TT.GetValueOrDefault(TrangThaiLead.DaChuyenDoi), b.Tong), PhanTram: true),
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

    /// <summary>BC_04 - Doanh thu: học phí (đơn giá khóa học) của các lượt ghi danh trong kỳ, theo khóa học và tình trạng thanh toán.</summary>
    public async Task<BaoCao04> BaoCao04Async(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var cs = CoSoBaoCao(u, maCoSo);
        var truoc = ky.Truoc;
        var gd = await db.GhiDanhs.AsNoTracking()
            .Where(g => g.NgayDangKy >= truoc.Tu && g.NgayDangKy < ky.Den && (cs == null || g.LopHoc!.MaCoSo == cs))
            .Select(g => new
            {
                g.NgayDangKy, g.TrangThaiThanhToan, g.LopHoc!.MaKhoaHoc, g.LopHoc.KhoaHoc!.DonGia,
                // ghi danh lần đầu của học viên (lượt chuyển đổi lead mới) hay học tiếp / chuyển lớp
                LanDau = !db.GhiDanhs.Any(x => x.MaHocVien == g.MaHocVien
                                              && (x.NgayDangKy < g.NgayDangKy || (x.NgayDangKy == g.NgayDangKy && string.Compare(x.MaGhiDanh, g.MaGhiDanh) < 0))),
            }).ToListAsync(ct);
        var a = gd.Where(g => g.NgayDangKy >= ky.Tu).ToList();
        var b = gd.Where(g => g.NgayDangKy < ky.Tu).ToList();
        var khoa = await db.KhoaHocs.AsNoTracking().OrderBy(k => k.MaKhoaHoc).ToListAsync(ct);
        var theoKhoa = khoa.Select((k, i) => new DongSo($"{i + 1}. {k.TenKhoaHoc}", (110 + i * 10).ToString(),
            a.Where(g => g.MaKhoaHoc == k.MaKhoaHoc).Sum(g => g.DonGia), b.Where(g => g.MaKhoaHoc == k.MaKhoaHoc).Sum(g => g.DonGia))).ToList();
        theoKhoa.Add(new DongSo($"TỔNG DOANH THU (100 = {string.Join("+", theoKhoa.Select(x => x.MaSo))})", "100", a.Sum(g => g.DonGia), b.Sum(g => g.DonGia), true));
        string[] thuTuTt = [TrangThaiThanhToan.DaThanhToan, TrangThaiThanhToan.ChuaThanhToan];
        var theoTt = thuTuTt.Select((t, i) => new DongSo($"{i + 1}. {t}", (210 + i * 10).ToString(),
            a.Where(g => g.TrangThaiThanhToan == t).Sum(g => g.DonGia), b.Where(g => g.TrangThaiThanhToan == t).Sum(g => g.DonGia))).ToList();
        theoTt.Add(new DongSo("TỔNG THEO TÌNH TRẠNG THANH TOÁN (200 = 210+220)", "200", theoTt.Sum(x => x.KyNay), theoTt.Sum(x => x.KyTruoc), true));
        var khac = new List<DongSo>
        {
            new("1. Số lượt ghi danh - khóa học bán được (310 = 311+312)", "310", a.Count, b.Count, true),
            new("   - Học viên mới ghi danh lần đầu", "311", a.Count(g => g.LanDau), b.Count(g => g.LanDau)),
            new("   - Học viên cũ học tiếp, chuyển lớp", "312", a.Count(g => !g.LanDau), b.Count(g => !g.LanDau)),
            new("2. Doanh thu bình quân một lượt ghi danh (320 = 100 / 310)", "320",
                a.Count == 0 ? 0 : Math.Round(a.Sum(g => g.DonGia) / a.Count), b.Count == 0 ? 0 : Math.Round(b.Sum(g => g.DonGia) / b.Count)),
            new("3. Tỷ lệ doanh thu đã thanh toán (%) (330 = 210 / 100 x 100)", "330", TyLe(theoTt[0].KyNay, theoKhoa[^1].KyNay), TyLe(theoTt[0].KyTruoc, theoKhoa[^1].KyTruoc), PhanTram: true),
        };
        return new BaoCao04(ky, await TenDonViAsync(u, maCoSo, ct), theoKhoa, theoTt, khac, clock.Now);
    }

    /// <summary>BC_05 - Kết quả kinh doanh so sánh giữa các cơ sở (chỉ Ban Giám đốc).</summary>
    public async Task<BaoCao05> BaoCao05Async(UserScope u, KyBaoCao ky, CancellationToken ct = default)
    {
        if (!u.LaBGD) throw new KhongCoQuyenException();
        var truoc = ky.Truoc;
        // cơ sở kinh doanh (không tính văn phòng trung tâm)
        var coSo = await db.CoSoKinhDoanh().AsNoTracking().OrderBy(c => c.MaCoSo).ToListAsync(ct);
        var lead = await db.Leads.AsNoTracking().Where(l => l.NgayTao >= ky.Tu && l.NgayTao < ky.Den).GroupBy(l => l.MaCoSo)
            .Select(g => new { g.Key, N = g.Count(), CD = g.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi) }).ToDictionaryAsync(x => x.Key, ct);
        var gd = await db.GhiDanhs.AsNoTracking().Where(g => g.NgayDangKy >= truoc.Tu && g.NgayDangKy < ky.Den)
            .Select(g => new { g.NgayDangKy, g.LopHoc!.MaCoSo, g.LopHoc.KhoaHoc!.DonGia }).ToListAsync(ct);
        var hv = await db.HocViens.AsNoTracking().Where(h => h.TrangThai == "Đang học").GroupBy(h => h.MaCoSo)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        decimal Dt(string cs, KyBaoCao k) => gd.Where(g => g.MaCoSo == cs && g.NgayDangKy >= k.Tu && g.NgayDangKy < k.Den).Sum(g => g.DonGia);
        var tongDt = gd.Where(g => g.NgayDangKy >= ky.Tu).Sum(g => g.DonGia);
        static decimal? TangGiam(decimal nay, decimal truoc) => truoc == 0 ? null : Math.Round(100m * (nay - truoc) / truoc, 1);
        var dong = coSo.Select((c, i) =>
        {
            var l = lead.GetValueOrDefault(c.MaCoSo);
            int n = l?.N ?? 0, cd = l?.CD ?? 0;
            decimal dt = Dt(c.MaCoSo, ky), dtTruoc = Dt(c.MaCoSo, truoc);
            return new DongCoSoBaoCao(i + 1, c.MaCoSo, c.TenCoSo, n, cd, TyLe(cd, n),
                gd.Count(g => g.MaCoSo == c.MaCoSo && g.NgayDangKy >= ky.Tu), dt, dtTruoc, TangGiam(dt, dtTruoc), TyLe(dt, tongDt), hv.GetValueOrDefault(c.MaCoSo));
        }).ToList();
        int tn = dong.Sum(d => d.LeadTiepNhan), tcd = dong.Sum(d => d.DaChuyenDoi);
        decimal tdt = dong.Sum(d => d.DoanhThu), tdtTruoc = dong.Sum(d => d.DoanhThuKyTruoc);
        var tong = new DongCoSoBaoCao(0, "", "TỔNG CỘNG", tn, tcd, TyLe(tcd, tn), dong.Sum(d => d.LuotGhiDanh), tdt, tdtTruoc, TangGiam(tdt, tdtTruoc),
            tdt == 0 ? 0 : 100, dong.Sum(d => d.HocVienDangHoc));
        return new BaoCao05(ky, "Toàn hệ thống The IELTS Workshop", dong, tong, clock.Now);
    }

    /// <summary>BC_06 - Chăm sóc khách hàng: yêu cầu hỗ trợ (tiếp nhận, xử lý, tồn quá hạn), tri ân, khách hàng của cơ sở.</summary>
    public async Task<BaoCao06> BaoCao06Async(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        var cs = CoSoBaoCao(u, maCoSo);
        var truoc = ky.Truoc;
        var quaHan = nv.Value.SoNgayQuaHanYeuCau;
        var kh = cs == null ? db.KhachHangs : db.KhachHangs.Where(k => k.HocViens.Any(h => h.MaCoSo == cs) || (k.Lead != null && k.Lead.MaCoSo == cs));
        var maKh = kh.Select(k => k.MaKhachHang);
        var yc = await db.YeuCauHoTros.AsNoTracking().Where(y => maKh.Contains(y.MaKhachHang) && y.NgayTao < ky.Den)
            .Select(y => new { y.MaKhachHang, y.NgayTao, y.NgayGiaiQuyet, y.TrangThai }).ToListAsync(ct);
        var triAn = await db.LichSuTriAns.AsNoTracking().Where(t => maKh.Contains(t.MaKhachHang) && t.NgayThucHien >= truoc.Tu && t.NgayThucHien < ky.Den)
            .Select(t => new { t.MaKhachHang, t.MaHoatDong, t.NgayThucHien }).ToListAsync(ct);
        var khMoi = await kh.Where(k => k.NgayDangKyLanDau >= truoc.Tu && k.NgayDangKyLanDau < ky.Den).Select(k => k.NgayDangKyLanDau).ToListAsync(ct);
        var hoatDong = await db.HoatDongTriAns.AsNoTracking().OrderBy(h => h.MaHoatDong).ToListAsync(ct);
        bool Trong(DateTime d, KyBaoCao k) => d >= k.Tu && d < k.Den;

        DongSo Dem(string ten, string ma, Func<KyBaoCao, decimal> f, bool dam = false, bool pt = false) => new(ten, ma, f(ky), f(truoc), dam, pt);
        var tiepNhan = new List<DongSo>
        {
            Dem("1. Đã giải quyết", "110", k => yc.Count(y => Trong(y.NgayTao, k) && y.TrangThai == TrangThaiYeuCau.DaGiaiQuyet)),
            Dem("2. Đang xử lý", "120", k => yc.Count(y => Trong(y.NgayTao, k) && y.TrangThai == TrangThaiYeuCau.DangXuLy)),
            Dem("3. Mới (chưa bắt đầu xử lý)", "130", k => yc.Count(y => Trong(y.NgayTao, k) && y.TrangThai == TrangThaiYeuCau.Moi)),
        };
        tiepNhan.Add(Dem("TỔNG YÊU CẦU TIẾP NHẬN (100 = 110+120+130)", "100", k => yc.Count(y => Trong(y.NgayTao, k)), true));

        // yêu cầu tồn tại cuối kỳ (kỳ hiện tại: tại thời điểm lập báo cáo)
        DateTime CuoiKy(KyBaoCao k) => k.Den < clock.Now ? k.Den : clock.Now;
        bool Ton(DateTime tao, DateTime? gq, KyBaoCao k) => tao < CuoiKy(k) && (gq == null || gq >= CuoiKy(k));
        decimal SoNgayTb(KyBaoCao k)
        {
            var x = yc.Where(y => y.NgayGiaiQuyet is { } d && Trong(d, k)).Select(y => (y.NgayGiaiQuyet!.Value - y.NgayTao).TotalDays).ToList();
            return x.Count == 0 ? 0 : Math.Round((decimal)x.Average(), 1);
        }
        decimal DungHan(KyBaoCao k)
        {
            var x = yc.Where(y => y.NgayGiaiQuyet is { } d && Trong(d, k)).ToList();
            return TyLe(x.Count(y => (y.NgayGiaiQuyet!.Value - y.NgayTao).TotalDays < quaHan), x.Count);
        }
        var xuLy = new List<DongSo>
        {
            Dem("1. Yêu cầu được giải quyết trong kỳ (theo ngày giải quyết)", "210", k => yc.Count(y => y.NgayGiaiQuyet is { } d && Trong(d, k))),
            Dem("2. Thời gian xử lý trung bình (ngày)", "220", SoNgayTb),
            Dem($"3. Tỷ lệ giải quyết trong vòng {quaHan} ngày (%)", "230", DungHan, pt: true),
            Dem("4. Yêu cầu chưa giải quyết tại cuối kỳ", "240", k => yc.Count(y => Ton(y.NgayTao, y.NgayGiaiQuyet, k))),
            Dem($"   - Trong đó: quá hạn từ {quaHan} ngày", "241", k => yc.Count(y => Ton(y.NgayTao, y.NgayGiaiQuyet, k) && (CuoiKy(k) - y.NgayTao).TotalDays >= quaHan)),
        };
        var triAnDong = hoatDong.Select((h, i) => Dem($"{i + 1}. {h.TenHoatDong}", (310 + i * 10).ToString(),
            k => triAn.Count(t => t.MaHoatDong == h.MaHoatDong && Trong(t.NgayThucHien, k)))).ToList();
        triAnDong.Add(Dem($"TỔNG LƯỢT TRI ÂN (300 = {string.Join("+", triAnDong.Select(x => x.MaSo))})", "300", k => triAn.Count(t => Trong(t.NgayThucHien, k)), true));
        var khachHang = new List<DongSo>
        {
            Dem("1. Khách hàng mới (đăng ký lần đầu trong kỳ)", "410", k => khMoi.Count(d => Trong(d, k))),
            Dem("2. Khách hàng được tri ân", "420", k => triAn.Where(t => Trong(t.NgayThucHien, k)).Select(t => t.MaKhachHang).Distinct().Count()),
            Dem("3. Khách hàng gửi yêu cầu hỗ trợ", "430", k => yc.Where(y => Trong(y.NgayTao, k)).Select(y => y.MaKhachHang).Distinct().Count()),
        };
        return new BaoCao06(ky, await TenDonViAsync(u, maCoSo, ct), tiepNhan, xuLy, triAnDong, khachHang, quaHan, clock.Now);
    }
}
