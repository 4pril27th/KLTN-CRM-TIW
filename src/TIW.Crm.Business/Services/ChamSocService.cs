using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record YeuCauItem(string MaYeuCau, string MaKhachHang, string TenKhachHang, string? HocVien, string? NoiDung, string TrangThai,
    DateTime NgayTao, DateTime? NgayGiaiQuyet, string MaNguoiDung, string TenNguoiXuLy, bool QuaHan, int SoNgay, string? TenCoSo = null);
public sealed record ChiSoYeuCau(int Moi, int DangXuLy, int QuaHan, int DaGiaiQuyetThang, double? ThoiGianXuLyTb);

/// <summary>
/// UC_14 - Quản lý yêu cầu hỗ trợ: nhân viên CSKH ghi nhận yêu cầu thì yêu cầu thuộc về chính người đó; mỗi nhân viên chỉ thấy và xử lý
/// yêu cầu của mình (Mới → Đang xử lý → Đã giải quyết, nhật ký LichSuXuLyYeuCau; sơ đồ tuần tự Hình 3.6). Quản lý cơ sở thấy toàn bộ yêu cầu của cơ sở và
/// điều chuyển yêu cầu giữa các nhân viên CSKH (UC_15).
/// </summary>
public sealed class YeuCauService(CrmDbContext db, IIdGenerator ids, IClock clock, DaoTaoService daoTao, ThongBaoService thongBao,
    IOptions<NghiepVuOptions> nv)
{
    private int QuaHan => nv.Value.SoNgayQuaHanYeuCau;

    /// <summary>CSKH: chỉ yêu cầu mình phụ trách; Quản lý cơ sở: yêu cầu của khách hàng thuộc cơ sở; Ban Giám đốc: toàn hệ thống.</summary>
    private IQueryable<YeuCauHoTro> PhamVi(UserScope u)
    {
        if (u.LaBGD) return db.YeuCauHoTros;
        if (u.LaCSKH) return db.YeuCauHoTros.Where(y => y.MaNguoiDung == u.MaNguoiDung);
        if (u.LaQLCS)
        {
            var kh = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
            return db.YeuCauHoTros.Where(y => kh.Contains(y.MaKhachHang));
        }
        return db.YeuCauHoTros.Where(_ => false);
    }

    /// <summary>Yêu cầu trong phạm vi, lọc theo cơ sở (cơ sở của nhân viên CSKH phụ trách) và người xử lý.</summary>
    private IQueryable<YeuCauHoTro> Loc(UserScope u, BoLoc? loc)
    {
        var x = PhamVi(u);
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(y => y.NguoiDung!.MaCoSo == cs);
        if (!u.LaCSKH && loc?.NvLoc is { } nv) x = x.Where(y => y.MaNguoiDung == nv);
        return x;
    }

    public async Task<List<YeuCauItem>> DanhSachAsync(UserScope u, string? q, string? maNguoiXuLy, KyBaoCao? ky, BoLoc? loc = null, CancellationToken ct = default)
    {
        var x = Loc(u, loc);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(y => (y.NoiDung != null && y.NoiDung.Contains(s)) || y.KhachHang!.HoTen.Contains(s) || y.MaYeuCau == s
                             || y.KhachHang.HocViens.Any(h => h.HoTen.Contains(s)));
        }
        if (!string.IsNullOrEmpty(maNguoiXuLy)) x = x.Where(y => y.MaNguoiDung == maNguoiXuLy);
        var now = clock.Now;
        // "Đã giải quyết" chỉ hiển thị theo kỳ được chọn; yêu cầu đang mở luôn hiển thị
        if (ky != null)
        {
            var tu = ky.Tu;
            var den = ky.Den;
            x = x.Where(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet || (y.NgayGiaiQuyet >= tu && y.NgayGiaiQuyet < den));
        }
        var rows = await x.OrderBy(y => y.NgayTao).Select(y => new
        {
            y.MaYeuCau, y.MaKhachHang, Ten = y.KhachHang!.HoTen, Hv = y.KhachHang.HocViens.Select(h => h.HoTen).FirstOrDefault(), y.NoiDung, y.TrangThai,
            y.NgayTao, y.NgayGiaiQuyet, y.MaNguoiDung, Nv = y.NguoiDung!.HoTen, CoSo = y.NguoiDung.CoSo!.TenCoSo,
        }).ToListAsync(ct);
        return rows.Select(r =>
        {
            var ketThuc = r.NgayGiaiQuyet ?? now;
            var soNgay = (int)Math.Floor((ketThuc - r.NgayTao).TotalDays);
            return new YeuCauItem(r.MaYeuCau, r.MaKhachHang, r.Ten, r.Hv, r.NoiDung, r.TrangThai, r.NgayTao, r.NgayGiaiQuyet, r.MaNguoiDung, r.Nv,
                r.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && soNgay >= QuaHan, soNgay, r.CoSo);
        }).ToList();
    }

    public async Task<ChiSoYeuCau> ChiSoAsync(UserScope u, KyBaoCao ky, BoLoc? loc = null, CancellationToken ct = default)
    {
        var x = Loc(u, loc);
        var moc = clock.Now.AddDays(-QuaHan);
        var tu = ky.Tu;
        var den = ky.Den;
        var moi = await x.CountAsync(y => y.TrangThai == TrangThaiYeuCau.Moi, ct);
        var dang = await x.CountAsync(y => y.TrangThai == TrangThaiYeuCau.DangXuLy, ct);
        var quaHan = await x.CountAsync(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && y.NgayTao <= moc, ct);
        var daGq = await x.Where(y => y.TrangThai == TrangThaiYeuCau.DaGiaiQuyet && y.NgayGiaiQuyet >= tu && y.NgayGiaiQuyet < den)
            .Select(y => new { y.NgayTao, y.NgayGiaiQuyet }).ToListAsync(ct);
        double? tb = daGq.Count == 0 ? null : daGq.Average(y => (y.NgayGiaiQuyet!.Value - y.NgayTao).TotalDays);
        return new ChiSoYeuCau(moi, dang, quaHan, daGq.Count, tb);
    }

    public async Task<YeuCauHoTro> LayAsync(UserScope u, string ma, CancellationToken ct = default) =>
        await PhamVi(u).Include(y => y.KhachHang).ThenInclude(k => k!.HocViens).Include(y => y.NguoiDung)
            .Include(y => y.LichSuXuLys).ThenInclude(l => l.NguoiDung).AsNoTracking()
            .FirstOrDefaultAsync(y => y.MaYeuCau == ma, ct) ?? throw new KhongTimThayException("Không tìm thấy yêu cầu hỗ trợ.");

    /// <summary>Ghi nhận yêu cầu mới: yêu cầu được giao luôn cho nhân viên CSKH ghi nhận (MaNguoiDung = người tạo), trạng thái "Mới".</summary>
    public async Task<string> TaoAsync(UserScope u, string? maKhachHang, string? noiDung, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        Validate.BatBuoc(noiDung, "nội dung yêu cầu", "NoiDung");
        if (string.IsNullOrEmpty(maKhachHang) || !await daoTao.KhachHangPhamVi(u).AnyAsync(k => k.MaKhachHang == maKhachHang, ct))
            throw new NghiepVuException("Vui lòng chọn khách hàng/học viên đã có trong hệ thống.", "MaKhachHang");
        var yc = new YeuCauHoTro
        {
            MaYeuCau = await ids.TaoMaAsync(LoaiMa.YeuCauHoTro, ct), MaKhachHang = maKhachHang, NgayTao = clock.Now,
            NoiDung = noiDung!.Trim(), TrangThai = TrangThaiYeuCau.Moi, MaNguoiDung = u.MaNguoiDung,
        };
        db.YeuCauHoTros.Add(yc);
        await db.SaveChangesAsync(ct);
        return yc.MaYeuCau;
    }

    /// <summary>Ghi một bước xử lý (một giao dịch): thêm nhật ký, cập nhật trạng thái, người phụ trách, ngày giải quyết (mục 3.3.2).</summary>
    public async Task XuLyAsync(UserScope u, string ma, string trangThaiMoi, string? noiDung, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        if (trangThaiMoi is not (TrangThaiYeuCau.DangXuLy or TrangThaiYeuCau.DaGiaiQuyet)) throw new NghiepVuException("Trạng thái mới không hợp lệ.");
        var yc = await PhamVi(u).FirstOrDefaultAsync(y => y.MaYeuCau == ma, ct) ?? throw new KhongTimThayException();
        if (yc.MaNguoiDung != u.MaNguoiDung) throw new KhongCoQuyenException("Chỉ nhân viên phụ trách mới xử lý được yêu cầu này.");
        if (yc.TrangThai == TrangThaiYeuCau.DaGiaiQuyet) throw new NghiepVuException("Yêu cầu đã được giải quyết.");
        var now = clock.Now;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.LichSuXuLyYeuCaus.Add(new LichSuXuLyYeuCau
        {
            MaLichSuXuLyYeuCau = await ids.TaoMaAsync(LoaiMa.LichSuXuLyYeuCau, ct), MaYeuCau = ma, MaNguoiDung = u.MaNguoiDung, NgayXuLy = now,
            TrangThaiMoi = trangThaiMoi,
            NoiDung = string.IsNullOrWhiteSpace(noiDung)
                ? (yc.TrangThai == TrangThaiYeuCau.Moi ? "Đã tiếp nhận, liên hệ khách hàng để làm rõ yêu cầu." : null)
                : noiDung.Trim(),
        });
        yc.TrangThai = trangThaiMoi;
        if (trangThaiMoi == TrangThaiYeuCau.DaGiaiQuyet) yc.NgayGiaiQuyet = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Hủy yêu cầu tạo nhầm: chỉ khi còn "Mới" và chưa có bước xử lý nào (DELETE - Bảng 2.6).</summary>
    public async Task HuyAsync(UserScope u, string ma, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        var yc = await PhamVi(u).Include(y => y.LichSuXuLys).FirstOrDefaultAsync(y => y.MaYeuCau == ma, ct) ?? throw new KhongTimThayException();
        if (yc.TrangThai != TrangThaiYeuCau.Moi || yc.LichSuXuLys.Count > 0) throw new NghiepVuException("Chỉ hủy được yêu cầu mới tạo, chưa bắt đầu xử lý.");
        db.YeuCauHoTros.Remove(yc);
        await db.SaveChangesAsync(ct);
    }

    public Task<List<NguoiDung>> NhanVienCskhAsync(UserScope u, bool chiDangHoatDong = false, CancellationToken ct = default) =>
        db.NguoiDungs.AsNoTracking().Where(n => n.MaVaiTro == VaiTroMa.Cskh && (u.LaBGD || n.MaCoSo == u.MaCoSo)
                                                && (!chiDangHoatDong || n.TrangThai == TrangThaiNguoiDung.HoatDong))
            .OrderBy(n => n.HoTen).ToListAsync(ct);

    /// <summary>
    /// UC_15 - Quản lý cơ sở điều chuyển việc xử lý yêu cầu (chưa giải quyết) sang nhân viên CSKH khác cùng cơ sở. Trong cùng giao dịch:
    /// đổi người phụ trách, gửi thông báo cho nhân viên mới (được giao) và nhân viên cũ (yêu cầu đã chuyển đi).
    /// </summary>
    public async Task<int> DieuChuyenAsync(UserScope u, IReadOnlyList<string> maYeuCaus, string? maNhanVien, CancellationToken ct = default)
    {
        if (!u.LaQLCS) throw new KhongCoQuyenException("Chỉ Quản lý cơ sở được điều chuyển yêu cầu hỗ trợ.");
        var nvMoi = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == maNhanVien && n.MaVaiTro == VaiTroMa.Cskh
                                                                               && n.TrangThai == TrangThaiNguoiDung.HoatDong && n.MaCoSo == u.MaCoSo, ct)
                    ?? throw new NghiepVuException("Vui lòng chọn nhân viên CSKH đang hoạt động của cơ sở để nhận yêu cầu.", "maNhanVien");
        var ds = await PhamVi(u).Where(y => maYeuCaus.Contains(y.MaYeuCau)).ToListAsync(ct);
        if (ds.Count == 0) throw new NghiepVuException("Vui lòng chọn ít nhất một yêu cầu.");
        if (ds.Any(y => y.TrangThai == TrangThaiYeuCau.DaGiaiQuyet)) throw new NghiepVuException("Yêu cầu đã giải quyết không điều chuyển được.");
        var doi = ds.Where(y => y.MaNguoiDung != nvMoi.MaNguoiDung).ToList();
        if (doi.Count == 0) throw new NghiepVuException($"Yêu cầu đã chọn đang do {nvMoi.HoTen} phụ trách.");
        var tenCu = await db.NguoiDungs.AsNoTracking().Where(n => doi.Select(y => y.MaNguoiDung).Contains(n.MaNguoiDung))
            .ToDictionaryAsync(n => n.MaNguoiDung, n => n.HoTen, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var nhom in doi.GroupBy(y => y.MaNguoiDung))
        {
            var dsNhom = nhom.ToList();
            var moTa = dsNhom.Count == 1 ? $"yêu cầu {dsNhom[0].MaYeuCau}" : $"{dsNhom.Count} yêu cầu ({string.Join(", ", dsNhom.Take(3).Select(y => y.MaYeuCau))}{(dsNhom.Count > 3 ? ", ..." : "")})";
            await thongBao.ThemAsync(nhom.Key, $"{u.HoTen} đã điều chuyển {moTa} của bạn sang nhân viên {nvMoi.HoTen}.", "/YeuCau", ct);
            await thongBao.ThemAsync(nvMoi.MaNguoiDung, $"{u.HoTen} đã chuyển cho bạn {moTa} (trước đây do {tenCu.GetValueOrDefault(nhom.Key)} xử lý).",
                dsNhom.Count == 1 ? $"/YeuCau/ChiTiet/{dsNhom[0].MaYeuCau}" : "/YeuCau", ct);
            foreach (var y in dsNhom) y.MaNguoiDung = nvMoi.MaNguoiDung;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return doi.Count;
    }
}

public sealed record TriAnItem(string MaLichSuTriAn, string MaKhachHang, string TenKhachHang, string HangThanhVien, string? HocVien,
    string MaHoatDong, string TenHoatDong, string? NoiDung, DateTime NgayThucHien, string TenNguoiThucHien, string? TenCoSo = null);
public sealed record CanTriAn(string MaKhachHang, string TenKhachHang, string HangThanhVien, string? TenHocVien, string MaHoatDong,
    string TenHoatDong, string LyDo, DateTime NgayDenHan);
public sealed record ChiSoTriAn(int HoatDongThang, int HoatDongThangTruoc, int SinhNhatSapToi, int SinhNhatChuaCoQua, int ThanThietVaVip,
    int TongKhachHang, int ChuaTriAnQuaHan, int SoNgayDinhKy);

public sealed class HoatDongTriAnInput
{
    public string? TenHoatDong { get; set; }
    public string? HangToiThieu { get; set; }
    public DipTriAn Dip { get; set; }
    public int SoNgay { get; set; } = 90;
    public string? MoTa { get; set; }
    public string? TrangThai { get; set; }
}

/// <summary>UC_06 (chương trình tri ân - Ban Giám đốc/Quản lý cơ sở) và luồng phụ UC_10 (thực hiện tri ân - nhân viên CSKH).</summary>
public sealed class TriAnService(CrmDbContext db, IIdGenerator ids, IClock clock, DaoTaoService daoTao, IOptions<NghiepVuOptions> nv)
{
    private NghiepVuOptions NV => nv.Value;

    public Task<List<HoatDongTriAn>> ChuongTrinhAsync(bool chiDangApDung = false, CancellationToken ct = default) =>
        db.HoatDongTriAns.AsNoTracking().Where(h => !chiDangApDung || h.TrangThai == "Đang áp dụng").OrderBy(h => h.MaHoatDong).ToListAsync(ct);

    public async Task<string> LuuChuongTrinhAsync(UserScope u, string? ma, HoatDongTriAnInput i, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        Validate.BatBuoc(i.TenHoatDong, "tên hoạt động", nameof(i.TenHoatDong));
        if (i.HangToiThieu is null || !DanhMuc.HangThanhVien.Contains(i.HangToiThieu)) throw new NghiepVuException("Vui lòng chọn hạng thành viên tối thiểu.", nameof(i.HangToiThieu));
        if (i.Dip == DipTriAn.DinhKy && i.SoNgay is < 7 or > 730) throw new NghiepVuException("Chu kỳ tri ân định kỳ từ 7 đến 730 ngày.", nameof(i.SoNgay));
        if (i.TrangThai is null || !DanhMuc.TrangThaiHoatDongTriAn.Contains(i.TrangThai)) throw new NghiepVuException("Trạng thái không hợp lệ.", nameof(i.TrangThai));
        var dk = new DieuKienTriAn(i.HangToiThieu, i.Dip, i.Dip == DipTriAn.DinhKy ? i.SoNgay : 0);
        HoatDongTriAn h;
        if (ma == null) { h = new HoatDongTriAn { MaHoatDong = await ids.TaoMaAsync(LoaiMa.HoatDongTriAn, ct) }; db.HoatDongTriAns.Add(h); }
        else h = await db.HoatDongTriAns.FindAsync([ma], ct) ?? throw new KhongTimThayException();
        h.TenHoatDong = i.TenHoatDong!.Trim(); h.DieuKienApDung = dk.ToString(); h.MoTa = string.IsNullOrWhiteSpace(i.MoTa) ? null : i.MoTa.Trim();
        h.TrangThai = i.TrangThai;
        await db.SaveChangesAsync(ct);
        return h.MaHoatDong;
    }

    public async Task<List<TriAnItem>> LichSuAsync(UserScope u, string? maHoatDong, string? maKhachHang, int top, BoLoc? loc = null, CancellationToken ct = default)
    {
        var kh = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
        var x = db.LichSuTriAns.Where(t => u.LaBGD || kh.Contains(t.MaKhachHang));
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(t => t.NguoiDung!.MaCoSo == cs);
        if (loc?.NvLoc is { } nv) x = x.Where(t => t.MaNguoiDung == nv);
        var (tu, den) = loc?.Khoang ?? (null, null);
        if (tu != null) x = x.Where(t => t.NgayThucHien >= tu);
        if (den != null) x = x.Where(t => t.NgayThucHien < den);
        if (!string.IsNullOrEmpty(maHoatDong)) x = x.Where(t => t.MaHoatDong == maHoatDong);
        if (!string.IsNullOrEmpty(maKhachHang)) x = x.Where(t => t.MaKhachHang == maKhachHang);
        return await x.OrderByDescending(t => t.NgayThucHien).ThenByDescending(t => t.MaLichSuTriAn).Take(top)
            .Select(t => new TriAnItem(t.MaLichSuTriAn, t.MaKhachHang, t.KhachHang!.HoTen, t.KhachHang.HangThanhVien,
                t.KhachHang.HocViens.Select(h => h.HoTen).FirstOrDefault(), t.MaHoatDong, t.HoatDong!.TenHoatDong, t.NoiDung, t.NgayThucHien, t.NguoiDung!.HoTen, t.NguoiDung.CoSo!.TenCoSo))
            .ToListAsync(ct);
    }

    /// <summary>Ghi nhận một lần tri ân (luồng phụ UC_10). Khách hàng phải đạt hạng tối thiểu của chương trình.</summary>
    public async Task<string> GhiNhanAsync(UserScope u, string? maKhachHang, string? maHoatDong, DateTime? ngay, string? noiDung, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        var kh = await daoTao.KhachHangPhamVi(u).FirstOrDefaultAsync(k => k.MaKhachHang == maKhachHang, ct)
                 ?? throw new NghiepVuException("Vui lòng chọn khách hàng.", "MaKhachHang");
        var hd = await db.HoatDongTriAns.FirstOrDefaultAsync(h => h.MaHoatDong == maHoatDong, ct)
                 ?? throw new NghiepVuException("Vui lòng chọn loại hoạt động.", "MaHoatDong");
        if (hd.TrangThai != "Đang áp dụng") throw new NghiepVuException("Chương trình tri ân này đang tạm dừng.", "MaHoatDong");
        var dk = DieuKienTriAn.Parse(hd.DieuKienApDung);
        if (dk != null && KhachHangRules.CapHang(kh.HangThanhVien) < KhachHangRules.CapHang(dk.HangToiThieu))
            throw new NghiepVuException($"Khách hàng hạng {kh.HangThanhVien} chưa đủ điều kiện \"{hd.DieuKienApDung}\".", "MaHoatDong");
        if (ngay is null || ngay.Value.Date > clock.Now.Date) throw new NghiepVuException("Ngày thực hiện không hợp lệ (không được ở tương lai).", "NgayThucHien");
        var ma = await ids.TaoMaAsync(LoaiMa.LichSuTriAn, ct);
        db.LichSuTriAns.Add(new LichSuTriAn
        {
            MaLichSuTriAn = ma, MaKhachHang = kh.MaKhachHang, MaHoatDong = hd.MaHoatDong, MaNguoiDung = u.MaNguoiDung,
            NgayThucHien = ngay.Value.Date, NoiDung = string.IsNullOrWhiteSpace(noiDung) ? null : noiDung.Trim(),
        });
        await db.SaveChangesAsync(ct);
        return ma;
    }

    /// <summary>Khách hàng đủ điều kiện tri ân sắp tới theo các chương trình đang áp dụng (UAT_24).</summary>
    public async Task<List<CanTriAn>> CanTriAnSapToiAsync(UserScope u, int top, CancellationToken ct = default)
    {
        var now = clock.Now.Date;
        var chuongTrinh = (await ChuongTrinhAsync(true, ct)).Select(h => (h, dk: DieuKienTriAn.Parse(h.DieuKienApDung))).Where(x => x.dk != null).ToList();
        if (chuongTrinh.Count == 0) return [];
        var khs = await daoTao.KhachHangPhamVi(u).AsNoTracking()
            .Select(k => new { k.MaKhachHang, k.HoTen, k.HangThanhVien, HocVien = k.HocViens.Select(h => new { h.HoTen, h.NgaySinh, h.MaLopHoc, h.LopHoc!.NgayBatDau, h.LopHoc.NgayKetThucDuKien }).ToList() })
            .ToListAsync(ct);
        var maKh = khs.Select(k => k.MaKhachHang).ToList();
        var lichSu = await db.LichSuTriAns.AsNoTracking().Where(t => maKh.Contains(t.MaKhachHang))
            .GroupBy(t => new { t.MaKhachHang, t.MaHoatDong }).Select(g => new { g.Key.MaKhachHang, g.Key.MaHoatDong, Cuoi = g.Max(x => x.NgayThucHien) })
            .ToListAsync(ct);
        var cuoiTheoCt = lichSu.ToDictionary(x => (x.MaKhachHang, x.MaHoatDong), x => x.Cuoi);
        var cuoiBatKy = lichSu.GroupBy(x => x.MaKhachHang).ToDictionary(g => g.Key, g => g.Max(x => x.Cuoi));
        var kq = new List<CanTriAn>();
        foreach (var k in khs)
        {
            foreach (var (h, dk) in chuongTrinh)
            {
                if (KhachHangRules.CapHang(k.HangThanhVien) < KhachHangRules.CapHang(dk!.HangToiThieu)) continue;
                cuoiTheoCt.TryGetValue((k.MaKhachHang, h.MaHoatDong), out var daTriAn);
                switch (dk.Dip)
                {
                    case DipTriAn.SinhNhat:
                        foreach (var hv in k.HocVien)
                        {
                            var sn = SinhNhatKeTiep(hv.NgaySinh, now);
                            if ((sn - now).TotalDays <= NV.SoNgayCanhBaoTriAn && (daTriAn == default || daTriAn < now.AddDays(-30)))
                                kq.Add(new(k.MaKhachHang, k.HoTen, k.HangThanhVien, hv.HoTen, h.MaHoatDong, h.TenHoatDong,
                                    sn == now ? $"Sinh nhật hôm nay ({hv.HoTen})" : $"Sinh nhật {sn:dd/MM/yyyy} ({hv.HoTen})", sn));
                        }
                        break;
                    case DipTriAn.HoanThanhKhoa:
                        foreach (var hv in k.HocVien.Where(x => x.NgayBatDau != null))
                        {
                            var ketThuc = hv.NgayKetThucDuKien ?? hv.NgayBatDau!.Value.AddDays(NV.ThoiLuongKhoaHocNgay);
                            if (ketThuc >= now.AddDays(-14) && ketThuc <= now.AddDays(NV.SoNgayCanhBaoTriAn) && (daTriAn == default || daTriAn < hv.NgayBatDau))
                                kq.Add(new(k.MaKhachHang, k.HoTen, k.HangThanhVien, hv.HoTen, h.MaHoatDong, h.TenHoatDong,
                                    $"Hoàn thành khóa {ketThuc:dd/MM/yyyy} ({hv.HoTen})", ketThuc));
                        }
                        break;
                    case DipTriAn.DinhKy:
                        cuoiBatKy.TryGetValue(k.MaKhachHang, out var cuoi);
                        var batDau = cuoi == default ? (DateTime?)null : cuoi;
                        if (batDau is null || (now - batDau.Value).TotalDays >= dk.SoNgay)
                            kq.Add(new(k.MaKhachHang, k.HoTen, k.HangThanhVien, k.HocVien.FirstOrDefault()?.HoTen, h.MaHoatDong, h.TenHoatDong,
                                batDau is null ? "Chưa từng được tri ân" : $"Chưa tri ân {(int)(now - batDau.Value).TotalDays} ngày", batDau?.AddDays(dk.SoNgay) ?? now));
                        break;
                }
            }
        }
        return kq.OrderBy(x => x.NgayDenHan).ThenByDescending(x => KhachHangRules.CapHang(x.HangThanhVien)).Take(top).ToList();
    }

    public async Task<ChiSoTriAn> ChiSoAsync(UserScope u, CancellationToken ct = default)
    {
        var now = clock.Now.Date;
        var dauThang = new DateTime(now.Year, now.Month, 1);
        var kh = daoTao.KhachHangPhamVi(u);
        var maKh = kh.Select(k => k.MaKhachHang);
        var lsTriAn = db.LichSuTriAns.Where(t => maKh.Contains(t.MaKhachHang));
        var thang = await lsTriAn.CountAsync(t => t.NgayThucHien >= dauThang, ct);
        var thangTruoc = await lsTriAn.CountAsync(t => t.NgayThucHien >= dauThang.AddMonths(-1) && t.NgayThucHien < dauThang, ct);
        var hv = await daoTao.HocVienPhamVi(u).Select(h => new { h.NgaySinh, h.MaKhachHang }).ToListAsync(ct);
        var sapSn = hv.Where(h => (SinhNhatKeTiep(h.NgaySinh, now) - now).TotalDays <= NV.SoNgayCanhBaoTriAn).ToList();
        var daQua = await lsTriAn.Where(t => t.NgayThucHien >= now.AddDays(-30) && t.HoatDong!.DieuKienApDung.Contains("Sinh nhật")).Select(t => t.MaKhachHang).Distinct().ToListAsync(ct);
        var thanThiet = await kh.CountAsync(k => k.HangThanhVien != "Thường", ct);
        var tong = await kh.CountAsync(ct);
        var dinhKy = (await ChuongTrinhAsync(true, ct)).Select(h => DieuKienTriAn.Parse(h.DieuKienApDung)).Where(d => d?.Dip == DipTriAn.DinhKy).Select(d => d!.SoNgay).DefaultIfEmpty(90).Min();
        var moc = now.AddDays(-dinhKy);
        var quaHan = await kh.CountAsync(k => k.HangThanhVien != "Thường" && !db.LichSuTriAns.Any(t => t.MaKhachHang == k.MaKhachHang && t.NgayThucHien >= moc), ct);
        return new ChiSoTriAn(thang, thangTruoc, sapSn.Count, sapSn.Count(h => !daQua.Contains(h.MaKhachHang)), thanThiet, tong, quaHan, dinhKy);
    }

    internal static DateTime SinhNhatKeTiep(DateTime ngaySinh, DateTime homNay)
    {
        DateTime Tao(int nam) => new(nam, ngaySinh.Month, ngaySinh.Month == 2 && ngaySinh.Day == 29 && !DateTime.IsLeapYear(nam) ? 28 : ngaySinh.Day);
        var sn = Tao(homNay.Year);
        return sn < homNay ? Tao(homNay.Year + 1) : sn;
    }
}
