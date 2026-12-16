using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Data;

namespace TIW.Crm.Business.Services;

/// <summary>Một điểm trên biểu đồ xu hướng theo tháng (GiaTri2 dùng cho chuỗi thứ hai, ví dụ rời bỏ / đã giải quyết).</summary>
public sealed record DiemThang(string Nhan, decimal GiaTri, decimal GiaTri2 = 0);
public sealed record DongPhanBo(string Ten, int So, int? Phu = null)
{
    /// <summary>Tỷ lệ Phu / So (%), dùng cho dòng "số lead - đã chuyển đổi".</summary>
    public decimal? TyLe => Phu is { } p && So > 0 ? Math.Round(100m * p / So, 1) : null;
}
public sealed record ChiSo(decimal KyNay, decimal KyTruoc)
{
    public decimal? ThayDoi => KyTruoc == 0 ? null : Math.Round(100m * (KyNay - KyTruoc) / KyTruoc, 1);
}

public sealed record PhanTichTuVan(KyBaoCao Ky, string HoTen, ChiSo LeadMoi, ChiSo TuongTac, ChiSo ChuyenDoi, ChiSo TyLe, decimal TyLeCoSo,
    int Chot, double? SoNgayChuyenDoiTb, int DangXuLy, int QuaHan, int ChuaLienHe, ChiSo DoanhThu, List<DiemThang> XuHuong,
    List<DongPhanBo> TheoMucDiem, List<DongPhanBo> TheoNguon, List<DongPhanBo> TheoDoiTuong, List<DongPhanBo> TheoKenh,
    List<DongPhanBo> TheoBand, List<DongPhanBo> TheoKhoaHoc);

public sealed record PhanTichCskh(KyBaoCao Ky, string HoTen, ChiSo TiepNhan, ChiSo DaGiaiQuyet, double? ThoiGianXuLyTb, double? ThoiGianXuLyTbCoSo,
    int DangMo, int QuaHan, ChiSo TriAn, int HocVienMoi, List<DiemThang> XuHuong, List<DongPhanBo> HangThanhVien,
    List<DongPhanBo> TrangThaiHocVien, List<DongPhanBo> LoaiGhiDanh, List<DongPhanBo> LopSapKhaiGiang, List<DongPhanBo> TheoBand);

public sealed record DongNhanVienTuVan(string Ma, string HoTen, string TrangThai, int DangPhuTrach, int LeadMoi, int TuongTac, int Chot, int ChuyenDoi,
    decimal TyLe, int QuaHan, decimal DoanhThu);
public sealed record DongNhanVienCskh(string Ma, string HoTen, string TrangThai, int DangMo, int TiepNhan, int DaGiaiQuyet, double? SoNgayTb,
    int QuaHan, int TriAn);
public sealed record DongKhoaHoc(string Ma, string Ten, int GhiDanh, decimal DoanhThu, int LopSap, int SiSo, int SiSoToiDa, int LopKin, int LopTrong);

public sealed record PhanTichCoSo(KyBaoCao Ky, string MaCoSo, string TenCoSo, ChiSo LeadMoi, ChiSo ChuyenDoi, ChiSo TyLe, ChiSo DoanhThu, int SoKhoaBan,
    int HocVienDangHoc, int YeuCauMo, int YeuCauQuaHan, int LeadDangXuLy, List<DiemThang> XuHuong, List<DongNhanVienTuVan> TuVan,
    List<DongNhanVienCskh> Cskh, List<DongKhoaHoc> KhoaHoc, List<DongPhanBo> TheoNguon);

public sealed record DongCoSo(string Ma, string Ten, string DiaChi, int NhanSu, int LeadMoi, int ChuyenDoi, decimal TyLe, decimal DoanhThu,
    int HocVienDangHoc, int YeuCauMo, int LopSap);

public sealed record PhanTichCongTy(KyBaoCao Ky, ChiSo LeadMoi, ChiSo ChuyenDoi, ChiSo TyLe, ChiSo DoanhThu, int HocVienDangHoc, int KhachHang,
    int NhanSu, List<DiemThang> XuHuong, List<DongCoSo> CoSo, List<DongPhanBo> TheoNguon, List<DongKhoaHoc> KhoaHoc);

/// <summary>
/// UC_16 - Phân tích, báo cáo theo vai trò: tư vấn viên và nhân viên CSKH xem số liệu cá nhân và khách hàng mình phục vụ; Quản lý cơ sở
/// xem số liệu cơ sở và từng nhân viên; Ban Giám đốc xem tình hình toàn công ty và từng cơ sở.
/// Quy ước: lead "chốt" trong kỳ là lead đã có kết quả (chuyển đổi / rời bỏ) với thời điểm chốt (ChiTietLead.NgayCapNhat) nằm trong kỳ;
/// tỷ lệ chốt thành công = chuyển đổi / lead chốt; doanh thu = học phí của các lượt ghi danh có ngày đăng ký trong kỳ.
/// </summary>
public sealed class PhanTichService(CrmDbContext db, IClock clock, DaoTaoService daoTao, IOptions<DuDoanOptions> du, IOptions<NghiepVuOptions> nv)
{
    public const int SoThangXuHuong = 6;

    private sealed record LeadDong(string MaLead, string MaNguoiDung, string MaCoSo, string TrangThai, DateTime NgayTao, DateTime NgayChot,
        string NguonLead, string? KenhTiepCan, string DoiTuong, decimal? Band, decimal? Diem, string? MaKhoaHoc, string? TenKhoaHoc, decimal DonGia,
        DateTime? Cuoi);

    private sealed record GhiDanhDong(DateTime NgayDangKy, string MaCoSo, string MaKhoaHoc, decimal DonGia, string? MaTuVan);

    private static decimal TyLe(int x, int n) => n == 0 ? 0 : Math.Round(100m * x / n, 1);
    private static bool KetThuc(string tt) => TrangThaiLead.DaKetThuc(tt);
    private static bool Trong(DateTime d, KyBaoCao k) => d >= k.Tu && d < k.Den;

    /// <summary>Biểu đồ xu hướng: 6 tháng, kết thúc ở tháng chứa ngày cuối của kỳ đang xem.</summary>
    private static DateTime DauXuHuong(KyBaoCao ky) => new DateTime(ky.DenNgay.Year, ky.DenNgay.Month, 1).AddMonths(-(SoThangXuHuong - 1));

    private static List<KyBaoCao> CacThang(KyBaoCao ky)
    {
        var ds = new List<KyBaoCao>();
        var d = DauXuHuong(ky);
        for (var i = 0; i < SoThangXuHuong; i++, d = d.AddMonths(1)) ds.Add(new KyBaoCao(d.Month, d.Year));
        return ds;
    }

    private static string NhanThang(KyBaoCao k) => $"T{k.Thang}/{k.Nam % 100:00}";

    private Task<List<LeadDong>> LeadAsync(string? maCoSo, string? maTuVan, CancellationToken ct) =>
        db.Leads.AsNoTracking().Where(l => (maCoSo == null || l.MaCoSo == maCoSo) && (maTuVan == null || l.MaNguoiDung == maTuVan))
            .Select(l => new LeadDong(l.MaLead, l.MaNguoiDung, l.MaCoSo, l.TrangThai, l.NgayTao, l.ChiTiet!.NgayCapNhat, l.ChiTiet.NguonLead,
                l.ChiTiet.KenhTiepCan, l.ChiTiet.DoiTuong, l.ChiTiet.BandDiemHienTai, l.DiemDuDoan, l.MaKhoaHoc,
                l.KhoaHoc != null ? l.KhoaHoc.TenKhoaHoc : null, l.KhoaHoc != null ? l.KhoaHoc.DonGia : 0,
                l.LichSuChamSocs.Max(x => (DateTime?)x.NgayTuongTac)))
            .ToListAsync(ct);

    private Task<List<GhiDanhDong>> GhiDanhAsync(string? maCoSo, DateTime tu, CancellationToken ct) =>
        db.GhiDanhs.AsNoTracking().Where(g => g.NgayDangKy >= tu && (maCoSo == null || g.LopHoc!.MaCoSo == maCoSo))
            .Select(g => new GhiDanhDong(g.NgayDangKy, g.LopHoc!.MaCoSo, g.LopHoc.MaKhoaHoc, g.LopHoc.KhoaHoc!.DonGia,
                g.HocVien!.Lead != null ? g.HocVien.Lead.MaNguoiDung : null))
            .ToListAsync(ct);

    private List<DongPhanBo> TheoMucDiem(IEnumerable<LeadDong> ds)
    {
        var o = du.Value;
        var l = ds.ToList();
        return
        [
            new("Cao", l.Count(x => x.Diem >= o.NguongCao)),
            new("Trung bình", l.Count(x => x.Diem >= o.NguongThap && x.Diem < o.NguongCao)),
            new("Thấp", l.Count(x => x.Diem < o.NguongThap)),
            new("Chưa có điểm", l.Count(x => x.Diem == null)),
        ];
    }

    private static string NhomBand(decimal? b) => b switch
    {
        null => "Chưa có band",
        < 4.0m => "Dưới 4.0",
        < 5.5m => "4.0 - 5.0",
        < 6.5m => "5.5 - 6.0",
        _ => "Từ 6.5",
    };

    private static readonly string[] ThuTuBand = ["Dưới 4.0", "4.0 - 5.0", "5.5 - 6.0", "Từ 6.5", "Chưa có band"];

    private static List<DongPhanBo> TheoBand(IEnumerable<decimal?> bands)
    {
        var g = bands.GroupBy(NhomBand).ToDictionary(x => x.Key, x => x.Count());
        return ThuTuBand.Select(t => new DongPhanBo(t, g.GetValueOrDefault(t))).ToList();
    }

    private static List<DongPhanBo> TheoNguonChot(IEnumerable<LeadDong> chot) =>
        chot.GroupBy(x => x.NguonLead).Select(g => new DongPhanBo(g.Key, g.Count(), g.Count(x => x.TrangThai == TrangThaiLead.DaChuyenDoi)))
            .OrderByDescending(x => x.So).ToList();

    // ------------------------------------------------------------------ tư vấn viên: cá nhân + khách hàng phụ trách
    public async Task<PhanTichTuVan> TuVanAsync(UserScope u, KyBaoCao ky, CancellationToken ct = default)
    {
        if (!u.LaTVV) throw new KhongCoQuyenException();
        var coSo = await LeadAsync(u.MaCoSo, null, ct);
        var cua = coSo.Where(l => l.MaNguoiDung == u.MaNguoiDung).ToList();
        var truoc = ky.Truoc;
        var tt = await db.LichSuChamSocs.AsNoTracking().Where(x => x.MaNguoiDung == u.MaNguoiDung && x.NgayTuongTac >= truoc.Tu && x.NgayTuongTac < ky.Den)
            .Select(x => x.NgayTuongTac).ToListAsync(ct);
        List<LeadDong> Chot(IEnumerable<LeadDong> ds, KyBaoCao k) => ds.Where(l => KetThuc(l.TrangThai) && Trong(l.NgayChot, k)).ToList();
        var chot = Chot(cua, ky);
        var chotTruoc = Chot(cua, truoc);
        int Cd(List<LeadDong> ds) => ds.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi);
        var chotCoSo = Chot(coSo, ky);
        var cdKy = chot.Where(l => l.TrangThai == TrangThaiLead.DaChuyenDoi).ToList();
        var dang = cua.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai)).ToList();
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        var xuHuong = CacThang(ky).Select(k =>
        {
            var c = Chot(cua, k);
            return new DiemThang(NhanThang(k), Cd(c), c.Count - Cd(c));
        }).ToList();
        var sauThang = DauXuHuong(ky);
        var chot6 = cua.Where(l => KetThuc(l.TrangThai) && l.NgayChot >= sauThang && l.NgayChot < ky.Den);
        return new PhanTichTuVan(ky, u.HoTen,
            new ChiSo(cua.Count(l => Trong(l.NgayTao, ky)), cua.Count(l => Trong(l.NgayTao, truoc))),
            new ChiSo(tt.Count(d => Trong(d, ky)), tt.Count(d => Trong(d, truoc))),
            new ChiSo(Cd(chot), Cd(chotTruoc)),
            new ChiSo(TyLe(Cd(chot), chot.Count), TyLe(Cd(chotTruoc), chotTruoc.Count)),
            TyLe(Cd(chotCoSo), chotCoSo.Count),
            chot.Count,
            cdKy.Count == 0 ? null : Math.Round(cdKy.Average(l => (l.NgayChot - l.NgayTao).TotalDays), 1),
            dang.Count, dang.Count(l => l.Cuoi != null && l.Cuoi < moc), dang.Count(l => l.Cuoi == null),
            new ChiSo(cdKy.Sum(l => l.DonGia), chotTruoc.Where(l => l.TrangThai == TrangThaiLead.DaChuyenDoi).Sum(l => l.DonGia)),
            xuHuong, TheoMucDiem(dang), TheoNguonChot(chot6),
            DanhMuc.DoiTuong.Select(d => new DongPhanBo(d, dang.Count(l => l.DoiTuong == d))).ToList(),
            DanhMuc.KenhTiepCan.Select(k => new DongPhanBo(k, dang.Count(l => l.KenhTiepCan == k)))
                .Append(new DongPhanBo("Chưa rõ kênh", dang.Count(l => l.KenhTiepCan == null))).Where(x => x.So > 0).ToList(),
            TheoBand(dang.Select(l => l.Band)),
            dang.GroupBy(l => l.TenKhoaHoc ?? "Chưa chọn khóa học").Select(g => new DongPhanBo(g.Key, g.Count())).OrderByDescending(x => x.So).ToList());
    }

    // ------------------------------------------------------------------ nhân viên CSKH: cá nhân + khách hàng của cơ sở
    public async Task<PhanTichCskh> CskhAsync(UserScope u, KyBaoCao ky, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        var truoc = ky.Truoc;
        var khPhamVi = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
        var yc = await db.YeuCauHoTros.AsNoTracking().Where(y => khPhamVi.Contains(y.MaKhachHang))
            .Select(y => new { y.MaNguoiDung, y.TrangThai, y.NgayTao, y.NgayGiaiQuyet }).ToListAsync(ct);
        var cua = yc.Where(y => y.MaNguoiDung == u.MaNguoiDung).ToList();
        var mocQh = clock.Now.AddDays(-nv.Value.SoNgayQuaHanYeuCau);
        static double? Tb(IEnumerable<(DateTime Tao, DateTime? Gq)> ds)
        {
            var x = ds.Where(d => d.Gq != null).Select(d => (d.Gq!.Value - d.Tao).TotalDays).ToList();
            return x.Count == 0 ? null : Math.Round(x.Average(), 1);
        }
        var gqKy = cua.Where(y => y.NgayGiaiQuyet is { } d && Trong(d, ky)).ToList();
        var gqCoSo = yc.Where(y => y.NgayGiaiQuyet is { } d && Trong(d, ky)).ToList();
        var triAn = await db.LichSuTriAns.AsNoTracking().Where(t => t.MaNguoiDung == u.MaNguoiDung && t.NgayThucHien >= truoc.Tu && t.NgayThucHien < ky.Den)
            .Select(t => t.NgayThucHien).ToListAsync(ct);
        var hang = await daoTao.KhachHangPhamVi(u).GroupBy(k => k.HangThanhVien).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var hv = await daoTao.HocVienPhamVi(u).AsNoTracking().Select(h => new { h.TrangThai, h.BandDiemHienTai }).ToListAsync(ct);
        var homNay = clock.Now.Date;
        var dangHocTu = homNay.AddDays(-nv.Value.ThoiLuongKhoaHocNgay);
        // lượt ghi danh của lớp đang học / sắp khai giảng: ghi danh lần đầu (chuyển đổi lead) hay học viên cũ học tiếp
        var lanDau = await db.GhiDanhs.AsNoTracking().Where(g => g.LopHoc!.MaCoSo == u.MaCoSo && g.LopHoc.NgayBatDau >= dangHocTu)
            .Select(g => !db.GhiDanhs.Any(x => x.MaHocVien == g.MaHocVien && (x.NgayDangKy < g.NgayDangKy || (x.NgayDangKy == g.NgayDangKy && string.Compare(x.MaGhiDanh, g.MaGhiDanh) < 0)))).ToListAsync(ct);
        var lop = await db.LopHocs.AsNoTracking().Where(l => l.MaCoSo == u.MaCoSo && l.NgayBatDau >= homNay)
            .Select(l => new { l.SiSo, l.SiSoToiDa }).ToListAsync(ct);
        var xuHuong = CacThang(ky).Select(k => new DiemThang(NhanThang(k), cua.Count(y => Trong(y.NgayTao, k)),
            cua.Count(y => y.NgayGiaiQuyet is { } d && Trong(d, k)))).ToList();
        return new PhanTichCskh(ky, u.HoTen,
            new ChiSo(cua.Count(y => Trong(y.NgayTao, ky)), cua.Count(y => Trong(y.NgayTao, truoc))),
            new ChiSo(gqKy.Count, cua.Count(y => y.NgayGiaiQuyet is { } d && Trong(d, truoc))),
            Tb(gqKy.Select(y => (y.NgayTao, y.NgayGiaiQuyet))),
            Tb(gqCoSo.Select(y => (y.NgayTao, y.NgayGiaiQuyet))),
            cua.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet),
            cua.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && y.NgayTao <= mocQh),
            new ChiSo(triAn.Count(d => Trong(d, ky)), triAn.Count(d => Trong(d, truoc))),
            await daoTao.DemHocVienMoiAsync(u, ct),
            xuHuong,
            DanhMuc.HangThanhVien.Select(h => new DongPhanBo(h, hang.GetValueOrDefault(h))).ToList(),
            DanhMuc.TrangThaiHocVien.Select(t => new DongPhanBo(t, hv.Count(h => h.TrangThai == t))).ToList(),
            [new("Ghi danh lần đầu", lanDau.Count(x => x)), new("Học viên cũ học tiếp", lanDau.Count(x => !x))],
            [
                new("Kín chỗ", lop.Count(l => l.SiSo >= l.SiSoToiDa)),
                new("Còn chỗ", lop.Count(l => l.SiSo > 0 && l.SiSo < l.SiSoToiDa)),
                new("Chưa có học viên", lop.Count(l => l.SiSo == 0)),
            ],
            TheoBand(hv.Where(h => h.TrangThai == "Đang học").Select(h => h.BandDiemHienTai)));
    }

    // ------------------------------------------------------------------ quản lý cơ sở: cơ sở + nhân viên (BGD xem được từng cơ sở)
    public async Task<PhanTichCoSo> CoSoAsync(UserScope u, KyBaoCao ky, string? maCoSo, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        var cs = u.LaBGD ? maCoSo : u.MaCoSo;
        if (string.IsNullOrEmpty(cs)) throw new NghiepVuException("Vui lòng chọn cơ sở cần phân tích.");
        var coSo = await db.CoSos.AsNoTracking().FirstOrDefaultAsync(c => c.MaCoSo == cs, ct) ?? throw new KhongTimThayException("Không tìm thấy cơ sở.");
        var truoc = ky.Truoc;
        var sauThang = DauXuHuong(ky);
        var leads = await LeadAsync(cs, null, ct);
        var gd = await GhiDanhAsync(cs, sauThang < truoc.Tu ? sauThang : truoc.Tu, ct);
        List<LeadDong> Chot(KyBaoCao k, string? tvv = null) =>
            leads.Where(l => KetThuc(l.TrangThai) && Trong(l.NgayChot, k) && (tvv == null || l.MaNguoiDung == tvv)).ToList();
        int Cd(List<LeadDong> ds) => ds.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi);
        decimal Dt(KyBaoCao k) => gd.Where(g => Trong(g.NgayDangKy, k)).Sum(g => g.DonGia);
        var chot = Chot(ky);
        var chotTruoc = Chot(truoc);
        var moc = clock.Now.Date.AddDays(-nv.Value.SoNgayQuaHanTuongTac);
        var mocYc = clock.Now.AddDays(-nv.Value.SoNgayQuaHanYeuCau);
        var nhanVien = await db.NguoiDungs.AsNoTracking().Where(n => n.MaCoSo == cs && (n.MaVaiTro == VaiTroMa.TuVanVien || n.MaVaiTro == VaiTroMa.Cskh))
            .OrderBy(n => n.MaNguoiDung).ToListAsync(ct);
        var tuongTac = await db.LichSuChamSocs.AsNoTracking().Where(x => x.NgayTuongTac >= ky.Tu && x.NgayTuongTac < ky.Den && x.Lead!.MaCoSo == cs)
            .GroupBy(x => x.MaNguoiDung).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var tuVan = nhanVien.Where(n => n.MaVaiTro == VaiTroMa.TuVanVien).Select(n =>
        {
            var c = Chot(ky, n.MaNguoiDung);
            var dang = leads.Where(l => l.MaNguoiDung == n.MaNguoiDung && TrangThaiLead.DangXuLy.Contains(l.TrangThai)).ToList();
            return new DongNhanVienTuVan(n.MaNguoiDung, n.HoTen, n.TrangThai, dang.Count, leads.Count(l => l.MaNguoiDung == n.MaNguoiDung && Trong(l.NgayTao, ky)),
                tuongTac.GetValueOrDefault(n.MaNguoiDung), c.Count, Cd(c), TyLe(Cd(c), c.Count), dang.Count(l => l.Cuoi != null && l.Cuoi < moc),
                gd.Where(g => g.MaTuVan == n.MaNguoiDung && Trong(g.NgayDangKy, ky)).Sum(g => g.DonGia));
        }).Where(d => d.TrangThai == TrangThaiNguoiDung.HoatDong || d.DangPhuTrach + d.LeadMoi + d.TuongTac + d.Chot > 0).ToList();

        var khPhamVi = db.KhachHangs.Where(k => k.HocViens.Any(h => h.MaCoSo == cs) || (k.Lead != null && k.Lead.MaCoSo == cs)).Select(k => k.MaKhachHang);
        var yc = await db.YeuCauHoTros.AsNoTracking().Where(y => khPhamVi.Contains(y.MaKhachHang))
            .Select(y => new { y.MaNguoiDung, y.TrangThai, y.NgayTao, y.NgayGiaiQuyet }).ToListAsync(ct);
        var triAn = await db.LichSuTriAns.AsNoTracking().Where(t => t.NgayThucHien >= ky.Tu && t.NgayThucHien < ky.Den)
            .GroupBy(t => t.MaNguoiDung).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var cskh = nhanVien.Where(n => n.MaVaiTro == VaiTroMa.Cskh).Select(n =>
        {
            var cua = yc.Where(y => y.MaNguoiDung == n.MaNguoiDung).ToList();
            var gq = cua.Where(y => y.NgayGiaiQuyet is { } d && Trong(d, ky)).ToList();
            return new DongNhanVienCskh(n.MaNguoiDung, n.HoTen, n.TrangThai, cua.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet),
                cua.Count(y => Trong(y.NgayTao, ky)), gq.Count,
                gq.Count == 0 ? null : Math.Round(gq.Average(y => (y.NgayGiaiQuyet!.Value - y.NgayTao).TotalDays), 1),
                cua.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && y.NgayTao <= mocYc), triAn.GetValueOrDefault(n.MaNguoiDung));
        }).Where(d => d.TrangThai == TrangThaiNguoiDung.HoatDong || d.DangMo + d.TiepNhan > 0).ToList();

        var khoaHoc = await KhoaHocAsync(cs, ky, gd, ct);
        var hvDangHoc = await db.HocViens.CountAsync(h => h.MaCoSo == cs && h.TrangThai == "Đang học", ct);
        var xuHuong = CacThang(ky).Select(k => new DiemThang(NhanThang(k), Math.Round(Dt(k) / 1_000_000m, 1), Cd(Chot(k)))).ToList();
        return new PhanTichCoSo(ky, coSo.MaCoSo, coSo.TenCoSo,
            new ChiSo(leads.Count(l => Trong(l.NgayTao, ky)), leads.Count(l => Trong(l.NgayTao, truoc))),
            new ChiSo(Cd(chot), Cd(chotTruoc)),
            new ChiSo(TyLe(Cd(chot), chot.Count), TyLe(Cd(chotTruoc), chotTruoc.Count)),
            new ChiSo(Dt(ky), Dt(truoc)),
            gd.Count(g => Trong(g.NgayDangKy, ky)), hvDangHoc,
            yc.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet), yc.Count(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && y.NgayTao <= mocYc),
            leads.Count(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai)),
            xuHuong, tuVan, cskh, khoaHoc,
            TheoNguonChot(leads.Where(l => KetThuc(l.TrangThai) && l.NgayChot >= sauThang && l.NgayChot < ky.Den)));
    }

    private async Task<List<DongKhoaHoc>> KhoaHocAsync(string? cs, KyBaoCao ky, List<GhiDanhDong> gd, CancellationToken ct)
    {
        var homNay = clock.Now.Date;
        var lop = await db.LopHocs.AsNoTracking().Where(l => (cs == null || l.MaCoSo == cs) && l.NgayBatDau >= homNay)
            .Select(l => new { l.MaKhoaHoc, l.SiSo, l.SiSoToiDa }).ToListAsync(ct);
        var khoa = await db.KhoaHocs.AsNoTracking().OrderBy(k => k.MaKhoaHoc).ToListAsync(ct);
        return khoa.Select(k =>
        {
            var g = gd.Where(x => x.MaKhoaHoc == k.MaKhoaHoc && Trong(x.NgayDangKy, ky)).ToList();
            var l = lop.Where(x => x.MaKhoaHoc == k.MaKhoaHoc).ToList();
            return new DongKhoaHoc(k.MaKhoaHoc, k.TenKhoaHoc, g.Count, g.Sum(x => x.DonGia), l.Count, l.Sum(x => x.SiSo), l.Sum(x => x.SiSoToiDa),
                l.Count(x => x.SiSo >= x.SiSoToiDa), l.Count(x => x.SiSo == 0));
        }).ToList();
    }

    // ------------------------------------------------------------------ Ban Giám đốc: toàn công ty + từng cơ sở
    public async Task<PhanTichCongTy> CongTyAsync(UserScope u, KyBaoCao ky, CancellationToken ct = default)
    {
        if (!u.LaBGD) throw new KhongCoQuyenException();
        var truoc = ky.Truoc;
        var sauThang = DauXuHuong(ky);
        var leads = await LeadAsync(null, null, ct);
        var gd = await GhiDanhAsync(null, sauThang < truoc.Tu ? sauThang : truoc.Tu, ct);
        List<LeadDong> Chot(KyBaoCao k, string? cs = null) => leads.Where(l => KetThuc(l.TrangThai) && Trong(l.NgayChot, k) && (cs == null || l.MaCoSo == cs)).ToList();
        int Cd(List<LeadDong> ds) => ds.Count(l => l.TrangThai == TrangThaiLead.DaChuyenDoi);
        decimal Dt(KyBaoCao k, string? cs = null) => gd.Where(g => Trong(g.NgayDangKy, k) && (cs == null || g.MaCoSo == cs)).Sum(g => g.DonGia);
        var chot = Chot(ky);
        var chotTruoc = Chot(truoc);
        var homNay = clock.Now.Date;
        var nhanSu = await db.NguoiDungs.AsNoTracking().Where(n => n.TrangThai == TrangThaiNguoiDung.HoatDong).GroupBy(n => n.MaCoSo)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var hv = await db.HocViens.AsNoTracking().Where(h => h.TrangThai == "Đang học").GroupBy(h => h.MaCoSo)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var ycMo = await db.YeuCauHoTros.AsNoTracking().Where(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet)
            .Select(y => y.NguoiDung!.MaCoSo).ToListAsync(ct);
        var lopSap = await db.LopHocs.AsNoTracking().Where(l => l.NgayBatDau >= homNay).GroupBy(l => l.MaCoSo)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        // so sánh giữa các cơ sở: không tính văn phòng trung tâm
        var coSo = (await db.CoSoKinhDoanh().AsNoTracking().OrderBy(c => c.MaCoSo).ToListAsync(ct)).Select(c =>
        {
            var ch = Chot(ky, c.MaCoSo);
            return new DongCoSo(c.MaCoSo, c.TenCoSo, c.DiaChi, nhanSu.GetValueOrDefault(c.MaCoSo), leads.Count(l => l.MaCoSo == c.MaCoSo && Trong(l.NgayTao, ky)),
                Cd(ch), TyLe(Cd(ch), ch.Count), Dt(ky, c.MaCoSo), hv.GetValueOrDefault(c.MaCoSo), ycMo.Count(x => x == c.MaCoSo), lopSap.GetValueOrDefault(c.MaCoSo));
        }).ToList();
        var xuHuong = CacThang(ky).Select(k => new DiemThang(NhanThang(k), Math.Round(Dt(k) / 1_000_000m, 1), Cd(Chot(k)))).ToList();
        return new PhanTichCongTy(ky,
            new ChiSo(leads.Count(l => Trong(l.NgayTao, ky)), leads.Count(l => Trong(l.NgayTao, truoc))),
            new ChiSo(Cd(chot), Cd(chotTruoc)),
            new ChiSo(TyLe(Cd(chot), chot.Count), TyLe(Cd(chotTruoc), chotTruoc.Count)),
            new ChiSo(Dt(ky), Dt(truoc)),
            hv.Values.Sum(), await db.KhachHangs.CountAsync(ct), nhanSu.Values.Sum(),
            xuHuong, coSo, TheoNguonChot(leads.Where(l => KetThuc(l.TrangThai) && l.NgayChot >= sauThang && l.NgayChot < ky.Den)),
            await KhoaHocAsync(null, ky, gd, ct));
    }
}
