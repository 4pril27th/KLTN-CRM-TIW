using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record YeuCauItem(string MaYeuCau, string MaKhachHang, string TenKhachHang, string? HocVien, string? NoiDung, string TrangThai,
    DateTime NgayTao, DateTime? NgayGiaiQuyet, string? MaNguoiDung, string? TenNguoiXuLy, bool QuaHan, int SoNgay);
public sealed record ChiSoYeuCau(int Moi, int DangXuLy, int QuaHan, int DaGiaiQuyetThang, double? ThoiGianXuLyTb);

/// <summary>UC_14 - Quản lý yêu cầu hỗ trợ: tiếp nhận, nhận xử lý, cập nhật, giải quyết (nhật ký LichSuXuLyYeuCau).</summary>
public sealed class YeuCauService(CrmDbContext db, IIdGenerator ids, IClock clock, DaoTaoService daoTao, IOptions<NghiepVuOptions> nv)
{
    private int QuaHan => nv.Value.SoNgayQuaHanYeuCau;

    private IQueryable<YeuCauHoTro> PhamVi(UserScope u)
    {
        var kh = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
        return u.LaBGD ? db.YeuCauHoTros : db.YeuCauHoTros.Where(y => kh.Contains(y.MaKhachHang));
    }

    public async Task<List<YeuCauItem>> DanhSachAsync(UserScope u, string? q, string? maNguoiXuLy, int? thang, int? nam, CancellationToken ct = default)
    {
        var x = PhamVi(u);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(y => (y.NoiDung != null && y.NoiDung.Contains(s)) || y.KhachHang!.HoTen.Contains(s) || y.MaYeuCau == s
                             || y.KhachHang.HocViens.Any(h => h.HoTen.Contains(s)));
        }
        if (!string.IsNullOrEmpty(maNguoiXuLy)) x = x.Where(y => y.MaNguoiDung == maNguoiXuLy);
        var now = clock.Now;
        // "Đã giải quyết" chỉ hiển thị theo tháng được chọn; yêu cầu đang mở luôn hiển thị
        if (thang is { } t && nam is { } n)
        {
            var tu = new DateTime(n, t, 1);
            var den = tu.AddMonths(1);
            x = x.Where(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet || (y.NgayGiaiQuyet >= tu && y.NgayGiaiQuyet < den));
        }
        var rows = await x.OrderBy(y => y.NgayTao).Select(y => new
        {
            y.MaYeuCau, y.MaKhachHang, Ten = y.KhachHang!.HoTen, Hv = y.KhachHang.HocViens.Select(h => h.HoTen).FirstOrDefault(), y.NoiDung, y.TrangThai,
            y.NgayTao, y.NgayGiaiQuyet, y.MaNguoiDung, Nv = y.NguoiDung != null ? y.NguoiDung.HoTen : null,
        }).ToListAsync(ct);
        return rows.Select(r =>
        {
            var ketThuc = r.NgayGiaiQuyet ?? now;
            var soNgay = (int)Math.Floor((ketThuc - r.NgayTao).TotalDays);
            return new YeuCauItem(r.MaYeuCau, r.MaKhachHang, r.Ten, r.Hv, r.NoiDung, r.TrangThai, r.NgayTao, r.NgayGiaiQuyet, r.MaNguoiDung, r.Nv,
                r.TrangThai != TrangThaiYeuCau.DaGiaiQuyet && soNgay >= QuaHan, soNgay);
        }).ToList();
    }

    public async Task<ChiSoYeuCau> ChiSoAsync(UserScope u, int thang, int nam, CancellationToken ct = default)
    {
        var x = PhamVi(u);
        var moc = clock.Now.AddDays(-QuaHan);
        var tu = new DateTime(nam, thang, 1);
        var den = tu.AddMonths(1);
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

    public async Task<string> TaoAsync(UserScope u, string? maKhachHang, string? noiDung, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        Validate.BatBuoc(noiDung, "nội dung yêu cầu", "NoiDung");
        if (string.IsNullOrEmpty(maKhachHang) || !await daoTao.KhachHangPhamVi(u).AnyAsync(k => k.MaKhachHang == maKhachHang, ct))
            throw new NghiepVuException("Vui lòng chọn khách hàng/học viên đã có trong hệ thống.", "MaKhachHang");
        var yc = new YeuCauHoTro
        {
            MaYeuCau = await ids.TaoMaAsync(LoaiMa.YeuCauHoTro, ct), MaKhachHang = maKhachHang, NgayTao = clock.Now,
            NoiDung = noiDung!.Trim(), TrangThai = TrangThaiYeuCau.Moi,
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
        if (yc.TrangThai == TrangThaiYeuCau.DaGiaiQuyet) throw new NghiepVuException("Yêu cầu đã được giải quyết.");
        if (yc.MaNguoiDung != null && yc.MaNguoiDung != u.MaNguoiDung && trangThaiMoi == TrangThaiYeuCau.DangXuLy && string.IsNullOrWhiteSpace(noiDung))
            noiDung = "Tiếp quản xử lý yêu cầu.";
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
        yc.MaNguoiDung = u.MaNguoiDung;
        if (trangThaiMoi == TrangThaiYeuCau.DaGiaiQuyet) yc.NgayGiaiQuyet = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Hủy yêu cầu tạo nhầm: chỉ khi còn "Mới" và chưa có bước xử lý nào (DELETE - Bảng 2.6).</summary>
    public async Task HuyAsync(UserScope u, string ma, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        var yc = await PhamVi(u).Include(y => y.LichSuXuLys).FirstOrDefaultAsync(y => y.MaYeuCau == ma, ct) ?? throw new KhongTimThayException();
        if (yc.TrangThai != TrangThaiYeuCau.Moi || yc.LichSuXuLys.Count > 0) throw new NghiepVuException("Chỉ hủy được yêu cầu mới tạo, chưa có người xử lý.");
        db.YeuCauHoTros.Remove(yc);
        await db.SaveChangesAsync(ct);
    }

    public Task<List<NguoiDung>> NhanVienCskhAsync(UserScope u, CancellationToken ct = default) =>
        db.NguoiDungs.AsNoTracking().Where(n => n.MaVaiTro == VaiTroMa.Cskh && (u.LaBGD || n.MaCoSo == u.MaCoSo)).OrderBy(n => n.HoTen).ToListAsync(ct);
}

public sealed record TriAnItem(string MaLichSuTriAn, string MaKhachHang, string TenKhachHang, string HangThanhVien, string? HocVien,
    string MaHoatDong, string TenHoatDong, string? NoiDung, DateTime NgayThucHien, string TenNguoiThucHien);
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

    public async Task<List<TriAnItem>> LichSuAsync(UserScope u, string? maHoatDong, string? maKhachHang, int top, CancellationToken ct = default)
    {
        var kh = daoTao.KhachHangPhamVi(u).Select(k => k.MaKhachHang);
        var x = db.LichSuTriAns.Where(t => u.LaBGD || kh.Contains(t.MaKhachHang));
        if (!string.IsNullOrEmpty(maHoatDong)) x = x.Where(t => t.MaHoatDong == maHoatDong);
        if (!string.IsNullOrEmpty(maKhachHang)) x = x.Where(t => t.MaKhachHang == maKhachHang);
        return await x.OrderByDescending(t => t.NgayThucHien).ThenByDescending(t => t.MaLichSuTriAn).Take(top)
            .Select(t => new TriAnItem(t.MaLichSuTriAn, t.MaKhachHang, t.KhachHang!.HoTen, t.KhachHang.HangThanhVien,
                t.KhachHang.HocViens.Select(h => h.HoTen).FirstOrDefault(), t.MaHoatDong, t.HoatDong!.TenHoatDong, t.NoiDung, t.NgayThucHien, t.NguoiDung!.HoTen))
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
            .Select(k => new { k.MaKhachHang, k.HoTen, k.HangThanhVien, HocVien = k.HocViens.Select(h => new { h.HoTen, h.NgaySinh, h.MaLopHoc, h.LopHoc!.NgayBatDau }).ToList() })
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
                            var ketThuc = hv.NgayBatDau!.Value.AddDays(NV.ThoiLuongKhoaHocNgay);
                            if (ketThuc >= now.AddDays(-14) && ketThuc <= now.AddDays(NV.SoNgayCanhBaoTriAn) && (daTriAn == default || daTriAn < hv.NgayBatDau))
                                kq.Add(new(k.MaKhachHang, k.HoTen, k.HangThanhVien, hv.HoTen, h.MaHoatDong, h.TenHoatDong,
                                    $"Hoàn thành khóa ~{ketThuc:dd/MM/yyyy} ({hv.HoTen})", ketThuc));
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
