using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record KhachHangItem(string MaKhachHang, string HoTen, string SDT, string? QuanHe, string HangThanhVien, int SoKhoaHocDaDK,
    DateTime NgayDangKyLanDau, int SoHocVien, string HocVien, string? TenCoSo = null);
public sealed record HocVienItem(string MaHocVien, string HoTen, DateTime NgaySinh, string GioiTinh, string TrangThai, int SoKhoaDaHoc,
    string MaKhachHang, string TenKhachHang, string MaLopHoc, string TenKhoaHoc, DateTime? NgayBatDau, decimal? BandDiemHienTai,
    bool HocVienMoi, string? TrangThaiThanhToan, string? TenCoSo = null);
public sealed record LopHocItem(string MaLopHoc, string MaKhoaHoc, string TenKhoaHoc, string? NgayTrongTuan, string? CaHoc, DateTime? NgayBatDau,
    DateTime? NgayKetThucDuKien, int SiSo, int SiSoToiDa, string MaCoSo, string? TenCoSo = null);
/// <summary>Gợi ý học viên cho ô "Ghi danh mới": tên, mã học viên, SĐT liên hệ (của khách hàng), lớp và trạng thái hiện tại.</summary>
public sealed record HocVienGoiY(string MaHocVien, string HoTen, string SDT, string TrangThai, string MaLopHoc, string TenKhoaHoc);
public sealed record GhiDanhItem(string MaGhiDanh, DateTime NgayDangKy, string TrangThaiThanhToan, string MaHocVien, string TenHocVien,
    string MaLopHoc, string TenKhoaHoc, DateTime? NgayBatDau, decimal DonGia, string? TenCoSo = null, string? TenTuVan = null);

public sealed class KhachHangInput
{
    public string? HoTen { get; set; }
    public string? GioiTinh { get; set; }
    public string? SDT { get; set; }
    public string? CCCD { get; set; }
    public string? QuanHeVoiHocVien { get; set; }
    public string? DiaChi { get; set; }
}

public sealed class HocVienInput
{
    public string? HoTen { get; set; }
    public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? TrangThai { get; set; }
    public decimal? BandDiemHienTai { get; set; }
}

public sealed class LopHocInput
{
    public string? MaKhoaHoc { get; set; }
    public string? NgayTrongTuan { get; set; }
    public string? CaHoc { get; set; }
    public DateTime? NgayBatDau { get; set; }
    public DateTime? NgayKetThucDuKien { get; set; }
    public int SiSoToiDa { get; set; } = 20;
    public string? MaCoSo { get; set; }
}

public sealed class KhoaHocInput
{
    public string? TenKhoaHoc { get; set; }
    public decimal? DonGia { get; set; }
}

/// <summary>Nghiệp vụ khách hàng (UC_10), học viên (UC_11), ghi danh (UC_12), lớp học (UC_13), khóa học (UC_05).</summary>
public sealed class DaoTaoService(CrmDbContext db, IIdGenerator ids, IClock clock, IOptions<NghiepVuOptions> nv)
{
    /// <summary>Học viên mới: học viên chuyển đổi từ lead, ghi danh lần đầu trong số ngày này (danh sách theo dõi của CSKH).</summary>
    public const int SoNgayHocVienMoi = 7;
    private NghiepVuOptions NV => nv.Value;

    // ------------------------------------------------------------------ phạm vi theo cơ sở
    public IQueryable<KhachHang> KhachHangPhamVi(UserScope u) =>
        u.LaBGD ? db.KhachHangs : db.KhachHangs.Where(k => k.HocViens.Any(h => h.MaCoSo == u.MaCoSo) || (k.Lead != null && k.Lead.MaCoSo == u.MaCoSo));

    public IQueryable<HocVien> HocVienPhamVi(UserScope u) => u.LaBGD ? db.HocViens : db.HocViens.Where(h => h.MaCoSo == u.MaCoSo);
    public IQueryable<LopHoc> LopPhamVi(UserScope u) => u.LaBGD ? db.LopHocs : db.LopHocs.Where(l => l.MaCoSo == u.MaCoSo);

    // ------------------------------------------------------------------ khách hàng
    /// <summary>Giá trị lọc hạng gộp: khách hàng Thân thiết và VIP.</summary>
    public const string HangThanThietVip = "thanthiet-vip";

    public async Task<PagedResult<KhachHangItem>> KhachHangAsync(UserScope u, string? q, string? hang, int page, int size = 15, BoLoc? loc = null,
        int? chuaTriAnNgay = null, CancellationToken ct = default)
    {
        var x = KhachHangPhamVi(u);
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(k => k.HocViens.Any(h => h.MaCoSo == cs) || (k.Lead != null && k.Lead.MaCoSo == cs));
        if (loc?.NvLoc is { } nv) x = x.Where(k => (k.Lead != null && k.Lead.MaNguoiDung == nv) || k.HocViens.Any(h => h.Lead != null && h.Lead.MaNguoiDung == nv));
        var (tu, den) = loc?.Khoang ?? (null, null);
        if (tu != null) x = x.Where(k => k.NgayDangKyLanDau >= tu);
        if (den != null) x = x.Where(k => k.NgayDangKyLanDau < den);
        if (chuaTriAnNgay is { } n)
        {
            var moc = clock.Now.Date.AddDays(-n);
            x = x.Where(k => k.HangThanhVien != "Thường" && !db.LichSuTriAns.Any(t => t.MaKhachHang == k.MaKhachHang && t.NgayThucHien >= moc));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(k => k.HoTen.Contains(s) || k.SDT.Contains(s) || k.CCCD == s || k.MaKhachHang == s || k.HocViens.Any(h => h.HoTen.Contains(s)));
        }
        if (hang == HangThanThietVip) x = x.Where(k => k.HangThanhVien != "Thường");
        else if (!string.IsNullOrEmpty(hang)) x = x.Where(k => k.HangThanhVien == hang);
        var total = await x.CountAsync(ct);
        var rows = await x.OrderByDescending(k => k.NgayDangKyLanDau).ThenByDescending(k => k.MaKhachHang).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(k => new { k.MaKhachHang, k.HoTen, k.SDT, k.QuanHeVoiHocVien, k.HangThanhVien, k.SoKhoaHocDaDK, k.NgayDangKyLanDau,
                SoHv = k.HocViens.Count(), Ten = k.HocViens.Select(h => h.HoTen).ToList(),
                CoSo = k.HocViens.Select(h => h.CoSo!.TenCoSo).FirstOrDefault() ?? (k.Lead != null ? k.Lead.CoSo!.TenCoSo : null) }).ToListAsync(ct);
        return new PagedResult<KhachHangItem>(rows.Select(r => new KhachHangItem(r.MaKhachHang, r.HoTen, r.SDT, r.QuanHeVoiHocVien, r.HangThanhVien,
            r.SoKhoaHocDaDK, r.NgayDangKyLanDau, r.SoHv, string.Join(", ", r.Ten), r.CoSo)).ToList(), total, Math.Max(1, page), size);
    }

    public async Task<KhachHang> LayKhachHangAsync(UserScope u, string ma, bool theoDoi = false, CancellationToken ct = default)
    {
        var q = KhachHangPhamVi(u).Include(k => k.HocViens).ThenInclude(h => h.LopHoc).ThenInclude(l => l!.KhoaHoc).Include(k => k.Lead).AsQueryable();
        if (!theoDoi) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(k => k.MaKhachHang == ma, ct) ?? throw new KhongTimThayException("Không tìm thấy khách hàng.");
    }

    public async Task CapNhatKhachHangAsync(UserScope u, string ma, KhachHangInput i, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH được cập nhật thông tin khách hàng.");
        var kh = await LayKhachHangAsync(u, ma, true, ct);
        Validate.BatBuoc(i.HoTen, "họ tên", nameof(i.HoTen));
        if (i.GioiTinh is null || !DanhMuc.GioiTinh.Contains(i.GioiTinh)) throw new NghiepVuException("Giới tính không hợp lệ.", nameof(i.GioiTinh));
        var sdt = Validate.ChuanHoaSdt(i.SDT);
        if (!Validate.LaSdt(sdt)) throw new NghiepVuException("Số điện thoại không hợp lệ.", nameof(i.SDT));
        var cccd = i.CCCD?.Trim();
        if (!Validate.LaCccd(cccd)) throw new NghiepVuException("CCCD phải gồm 12 chữ số.", nameof(i.CCCD));
        if (await db.KhachHangs.AnyAsync(k => k.CCCD == cccd && k.MaKhachHang != ma, ct)) throw new NghiepVuException("CCCD đã thuộc khách hàng khác.", nameof(i.CCCD));
        kh.HoTen = i.HoTen!.Trim(); kh.GioiTinh = i.GioiTinh; kh.SDT = sdt; kh.CCCD = cccd!;
        kh.QuanHeVoiHocVien = string.IsNullOrWhiteSpace(i.QuanHeVoiHocVien) ? null : i.QuanHeVoiHocVien;
        kh.DiaChi = string.IsNullOrWhiteSpace(i.DiaChi) ? null : i.DiaChi.Trim();
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ học viên
    private IQueryable<HocVien> HocVienMoi(IQueryable<HocVien> q)
    {
        var moc = clock.Now.Date.AddDays(-SoNgayHocVienMoi);
        return q.Where(h => h.MaLead != null && h.GhiDanhs.Any() && h.GhiDanhs.Min(g => g.NgayDangKy) >= moc);
    }

    public async Task<PagedResult<HocVienItem>> HocVienAsync(UserScope u, string? q, string? trangThai, bool chiHocVienMoi, int page, int size = 15,
        BoLoc? loc = null, CancellationToken ct = default)
    {
        var x = HocVienPhamVi(u);
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(h => h.MaCoSo == cs);
        if (loc?.NvLoc is { } nv) x = x.Where(h => h.Lead != null && h.Lead.MaNguoiDung == nv);
        if (chiHocVienMoi) x = HocVienMoi(x);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(h => h.HoTen.Contains(s) || h.MaHocVien == s || h.KhachHang!.HoTen.Contains(s) || h.KhachHang.SDT.Contains(s));
        }
        if (!string.IsNullOrEmpty(trangThai)) x = x.Where(h => h.TrangThai == trangThai);
        var total = await x.CountAsync(ct);
        var moc = clock.Now.Date.AddDays(-SoNgayHocVienMoi);
        var rows = await x.OrderByDescending(h => h.MaHocVien).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(h => new HocVienItem(h.MaHocVien, h.HoTen, h.NgaySinh, h.GioiTinh, h.TrangThai, h.SoKhoaDaHoc, h.MaKhachHang, h.KhachHang!.HoTen,
                h.MaLopHoc, h.LopHoc!.KhoaHoc!.TenKhoaHoc, h.LopHoc.NgayBatDau, h.BandDiemHienTai,
                h.MaLead != null && h.GhiDanhs.Any() && h.GhiDanhs.Min(g => g.NgayDangKy) >= moc,
                h.GhiDanhs.Where(g => g.MaLopHoc == h.MaLopHoc).Select(g => g.TrangThaiThanhToan).FirstOrDefault(), h.CoSo!.TenCoSo))
            .ToListAsync(ct);
        return new PagedResult<HocVienItem>(rows, total, Math.Max(1, page), size);
    }

    public Task<int> DemHocVienMoiAsync(UserScope u, CancellationToken ct = default) => HocVienMoi(HocVienPhamVi(u)).CountAsync(ct);

    public async Task<HocVien> LayHocVienAsync(UserScope u, string ma, bool theoDoi = false, CancellationToken ct = default)
    {
        var q = HocVienPhamVi(u).Include(h => h.KhachHang).Include(h => h.Lead).Include(h => h.LopHoc).ThenInclude(l => l!.KhoaHoc)
            .Include(h => h.GhiDanhs).ThenInclude(g => g.LopHoc).ThenInclude(l => l!.KhoaHoc).AsQueryable();
        if (!theoDoi) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync(h => h.MaHocVien == ma, ct) ?? throw new KhongTimThayException("Không tìm thấy học viên.");
    }

    public async Task CapNhatHocVienAsync(UserScope u, string ma, HocVienInput i, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH được cập nhật học viên.");
        var hv = await LayHocVienAsync(u, ma, true, ct);
        Validate.BatBuoc(i.HoTen, "họ tên", nameof(i.HoTen));
        if (i.GioiTinh is null || !DanhMuc.GioiTinh.Contains(i.GioiTinh)) throw new NghiepVuException("Giới tính không hợp lệ.", nameof(i.GioiTinh));
        if (i.NgaySinh is null || i.NgaySinh > clock.Now.Date) throw new NghiepVuException("Ngày sinh không hợp lệ.", nameof(i.NgaySinh));
        if (i.TrangThai is null || !DanhMuc.TrangThaiHocVien.Contains(i.TrangThai)) throw new NghiepVuException("Trạng thái không hợp lệ.", nameof(i.TrangThai));
        if (i.BandDiemHienTai is { } b && (b < 0 || b > 9 || b * 2 != Math.Floor(b * 2)))
            throw new NghiepVuException("Band điểm hiện tại phải từ 0 đến 9, bước 0,5.", nameof(i.BandDiemHienTai));
        hv.HoTen = i.HoTen!.Trim(); hv.GioiTinh = i.GioiTinh; hv.NgaySinh = i.NgaySinh.Value.Date; hv.TrangThai = i.TrangThai;
        hv.BandDiemHienTai = i.BandDiemHienTai;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ lớp học
    public async Task<List<LopHocItem>> LopHocAsync(UserScope u, string? maKhoaHoc, string? thoiGian, BoLoc? loc = null, CancellationToken ct = default)
    {
        var x = LopPhamVi(u);
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(l => l.MaCoSo == cs);
        if (!string.IsNullOrEmpty(maKhoaHoc)) x = x.Where(l => l.MaKhoaHoc == maKhoaHoc);
        var homNay = clock.Now.Date;
        x = thoiGian switch
        {
            "sap" => x.Where(l => l.NgayBatDau >= homNay),
            "dang" => x.Where(l => l.NgayBatDau < homNay && l.NgayKetThucDuKien >= homNay),
            "da" => x.Where(l => l.NgayKetThucDuKien < homNay),
            _ => x,
        };
        return await x.OrderByDescending(l => l.NgayBatDau).Take(300)
            .Select(l => new LopHocItem(l.MaLopHoc, l.MaKhoaHoc, l.KhoaHoc!.TenKhoaHoc, l.NgayTrongTuan, l.CaHoc, l.NgayBatDau, l.NgayKetThucDuKien, l.SiSo, l.SiSoToiDa, l.MaCoSo, l.CoSo!.TenCoSo))
            .ToListAsync(ct);
    }

    public async Task<LopHoc> LayLopAsync(UserScope u, string ma, CancellationToken ct = default) =>
        await LopPhamVi(u).Include(l => l.KhoaHoc).Include(l => l.GhiDanhs).ThenInclude(g => g.HocVien).AsNoTracking()
            .FirstOrDefaultAsync(l => l.MaLopHoc == ma, ct) ?? throw new KhongTimThayException("Không tìm thấy lớp học.");

    public async Task<string> LuuLopAsync(UserScope u, string? ma, LopHocInput i, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH & quản lý lớp học được tạo/cập nhật lớp.");
        if (string.IsNullOrEmpty(i.MaKhoaHoc) || !await db.KhoaHocs.AnyAsync(k => k.MaKhoaHoc == i.MaKhoaHoc, ct)) throw new NghiepVuException("Vui lòng chọn khóa học.", nameof(i.MaKhoaHoc));
        if (i.NgayBatDau is null) throw new NghiepVuException("Vui lòng nhập ngày khai giảng.", nameof(i.NgayBatDau));
        if (i.NgayKetThucDuKien is null) throw new NghiepVuException("Vui lòng nhập ngày dự kiến kết thúc.", nameof(i.NgayKetThucDuKien));
        if (i.NgayKetThucDuKien.Value.Date <= i.NgayBatDau.Value.Date) throw new NghiepVuException("Ngày dự kiến kết thúc phải sau ngày khai giảng.", nameof(i.NgayKetThucDuKien));
        if (i.SiSoToiDa is < 1 or > 60) throw new NghiepVuException("Sĩ số tối đa từ 1 đến 60.", nameof(i.SiSoToiDa));
        if (string.IsNullOrEmpty(i.NgayTrongTuan) || string.IsNullOrEmpty(i.CaHoc)) throw new NghiepVuException("Vui lòng chọn lịch học và ca học.", nameof(i.NgayTrongTuan));
        LopHoc lop;
        if (ma == null)
        {
            lop = new LopHoc { MaLopHoc = await ids.TaoMaAsync(LoaiMa.LopHoc, ct), MaCoSo = u.MaCoSo };
            db.LopHocs.Add(lop);
        }
        else
        {
            lop = await LopPhamVi(u).FirstOrDefaultAsync(l => l.MaLopHoc == ma, ct) ?? throw new KhongTimThayException();
            if (i.SiSoToiDa < lop.SiSo) throw new NghiepVuException($"Lớp đã có {lop.SiSo} học viên, sĩ số tối đa không được nhỏ hơn.", nameof(i.SiSoToiDa));
            if (lop.MaKhoaHoc != i.MaKhoaHoc && lop.SiSo > 0) throw new NghiepVuException("Lớp đã có học viên ghi danh nên không đổi được khóa học.", nameof(i.MaKhoaHoc));
        }
        lop.MaKhoaHoc = i.MaKhoaHoc; lop.NgayTrongTuan = i.NgayTrongTuan; lop.CaHoc = i.CaHoc; lop.NgayBatDau = i.NgayBatDau.Value.Date; lop.NgayKetThucDuKien = i.NgayKetThucDuKien.Value.Date; lop.SiSoToiDa = i.SiSoToiDa;
        await db.SaveChangesAsync(ct);
        return lop.MaLopHoc;
    }

    // ------------------------------------------------------------------ ghi danh
    private IQueryable<GhiDanh> LocGhiDanh(UserScope u, string? q, string? maLop, BoLoc? loc)
    {
        var x = db.GhiDanhs.Where(g => u.LaBGD || g.LopHoc!.MaCoSo == u.MaCoSo);
        if (loc?.CoSoLoc(u) is { } cs) x = x.Where(g => g.LopHoc!.MaCoSo == cs);
        if (loc?.NvLoc is { } nv) x = x.Where(g => g.HocVien!.Lead != null && g.HocVien.Lead.MaNguoiDung == nv);
        var (tu, den) = loc?.Khoang ?? (null, null);
        if (tu != null) x = x.Where(g => g.NgayDangKy >= tu);
        if (den != null) x = x.Where(g => g.NgayDangKy < den);
        if (!string.IsNullOrWhiteSpace(q)) x = x.Where(g => g.HocVien!.HoTen.Contains(q.Trim()) || g.MaHocVien == q.Trim() || g.MaGhiDanh == q.Trim());
        if (!string.IsNullOrEmpty(maLop)) x = x.Where(g => g.MaLopHoc == maLop);
        return x;
    }

    /// <summary>Tổng học phí (theo đơn giá khóa học) của các lượt ghi danh đang lọc - khớp cách tính doanh thu của BC_04.</summary>
    public async Task<decimal> TongHocPhiAsync(UserScope u, string? q, string? maLop, BoLoc? loc, CancellationToken ct = default) =>
        await LocGhiDanh(u, q, maLop, loc).SumAsync(g => (decimal?)g.LopHoc!.KhoaHoc!.DonGia, ct) ?? 0;

    public async Task<PagedResult<GhiDanhItem>> GhiDanhAsync(UserScope u, string? q, string? maLop, int page, int size = 15,
        BoLoc? loc = null, CancellationToken ct = default)
    {
        var x = LocGhiDanh(u, q, maLop, loc);
        var total = await x.CountAsync(ct);
        var rows = await x.OrderByDescending(g => g.NgayDangKy).ThenByDescending(g => g.MaGhiDanh).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(g => new GhiDanhItem(g.MaGhiDanh, g.NgayDangKy, g.TrangThaiThanhToan, g.MaHocVien, g.HocVien!.HoTen, g.MaLopHoc,
                g.LopHoc!.KhoaHoc!.TenKhoaHoc, g.LopHoc.NgayBatDau, g.LopHoc.KhoaHoc.DonGia, g.LopHoc.CoSo!.TenCoSo,
                g.HocVien.Lead != null ? g.HocVien.Lead.NguoiDung!.HoTen : null)).ToListAsync(ct);
        return new PagedResult<GhiDanhItem>(rows, total, Math.Max(1, page), size);
    }

    /// <summary>Lớp sắp khai giảng cùng khóa, cùng cơ sở còn chỗ (gợi ý khi lớp được chọn đã kín chỗ - UC_12).</summary>
    public Task<List<string>> GoiYLopCungKhoaAsync(LopHoc lop, CancellationToken ct = default)
    {
        var homNay = clock.Now.Date;
        return db.LopHocs.AsNoTracking().Where(l => l.MaKhoaHoc == lop.MaKhoaHoc && l.MaCoSo == lop.MaCoSo && l.MaLopHoc != lop.MaLopHoc
                                                   && l.NgayBatDau >= homNay && l.SiSo < l.SiSoToiDa)
            .OrderBy(l => l.NgayBatDau).ThenBy(l => l.MaLopHoc).Select(l => l.MaLopHoc).Take(3).ToListAsync(ct);
    }

    public async Task<NghiepVuException> LoiLopKinChoAsync(LopHoc lop, string truong, CancellationToken ct = default)
    {
        var goiY = await GoiYLopCungKhoaAsync(lop, ct);
        return new NghiepVuException($"Lớp {lop.MaLopHoc} đã đủ sĩ số ({lop.SiSo}/{lop.SiSoToiDa})." +
            (goiY.Count > 0 ? $" Gợi ý lớp cùng khóa còn chỗ: {string.Join(", ", goiY)}." : " Hiện không còn lớp cùng khóa còn chỗ, vui lòng mở lớp mới."), truong);
    }

    /// <summary>
    /// Ghi danh một học viên vào một lớp (dùng chung cho UC_12 và luồng chuyển đổi UC_07): kiểm tra sĩ số còn trống, thêm GhiDanh
    /// (ngày đăng ký = hôm nay, "Đã thanh toán" - chỉ ghi danh khi đã thu toàn bộ học phí), tăng LopHoc.SiSo, cập nhật lớp hiện tại /
    /// số khóa đã học của học viên và hạng thành viên của khách hàng.
    /// Người gọi tự SaveChanges trong giao dịch của mình. Học viên phải được nạp kèm KhachHang.
    /// </summary>
    internal async Task<GhiDanh> GhiDanhVaoLopAsync(HocVien hv, LopHoc lop, string truongLoi, CancellationToken ct = default)
    {
        if (await db.GhiDanhs.AnyAsync(g => g.MaHocVien == hv.MaHocVien && g.MaLopHoc == lop.MaLopHoc, ct))
            throw new NghiepVuException("Học viên đã được ghi danh vào lớp này.", truongLoi);
        if (lop.SiSo >= lop.SiSoToiDa) throw await LoiLopKinChoAsync(lop, truongLoi, ct);
        var gd = new GhiDanh
        {
            MaGhiDanh = await ids.TaoMaAsync(LoaiMa.GhiDanh, ct), NgayDangKy = clock.Now.Date, TrangThaiThanhToan = TrangThaiThanhToan.DaThanhToan,
            MaHocVien = hv.MaHocVien, MaLopHoc = lop.MaLopHoc,
        };
        db.GhiDanhs.Add(gd);
        lop.SiSo += 1;
        hv.MaLopHoc = lop.MaLopHoc;
        hv.SoKhoaDaHoc += 1;
        hv.TrangThai = "Đang học";
        hv.KhachHang!.SoKhoaHocDaDK += 1;
        hv.KhachHang.HangThanhVien = KhachHangRules.HangThanhVien(hv.KhachHang.SoKhoaHocDaDK, NV);
        return gd;
    }

    /// <summary>Ghi danh lớp bị tranh chấp chỗ (hai người cùng ghi danh chỗ cuối): báo lỗi nghiệp vụ thay vì lỗi hệ thống.</summary>
    internal static NghiepVuException LoiTranhChapSiSo(string maLop, string truong) =>
        new($"Lớp {maLop} vừa có học viên khác ghi danh, sĩ số đã thay đổi. Vui lòng kiểm tra lại lớp và thử lại.", truong);

    /// <summary>Lớp chưa kết thúc (ngày dự kiến kết thúc từ hôm nay trở đi, hoặc chưa có ngày kết thúc).</summary>
    private static bool LopChuaKetThuc(LopHoc l, DateTime homNay) => l.NgayKetThucDuKien == null || l.NgayKetThucDuKien >= homNay;

    /// <summary>
    /// UC_12 - Ghi danh học viên (học tiếp khóa mới, hoặc học viên đã hoàn thành khóa vào lớp mới) vào lớp sắp khai giảng:
    /// bắt buộc tick "Đã thanh toán" (thu toàn bộ học phí); kiểm tra sĩ số còn trống, đủ sĩ số thì gợi ý lớp khác cùng khóa (UAT_18).
    /// Học viên đang học một lớp cùng khóa thì dùng "Chuyển lớp" thay vì ghi danh thêm.
    /// </summary>
    public async Task<string> GhiDanhAsync(UserScope u, string maHocVien, string maLopHoc, bool daThanhToan, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH & quản lý lớp học được ghi danh.");
        var homNay = clock.Now.Date;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var hv = await HocVienPhamVi(u).Include(h => h.KhachHang).Include(h => h.LopHoc).FirstOrDefaultAsync(h => h.MaHocVien == maHocVien, ct)
                 ?? throw new NghiepVuException("Vui lòng chọn học viên của cơ sở từ danh sách gợi ý.", "maHocVien");
        var lop = await LopPhamVi(u).Include(l => l.KhoaHoc).FirstOrDefaultAsync(l => l.MaLopHoc == maLopHoc, ct)
                  ?? throw new NghiepVuException("Vui lòng chọn lớp học.", "maLopHoc");
        if (lop.NgayBatDau == null || lop.NgayBatDau < homNay)
            throw new NghiepVuException($"Lớp {lop.MaLopHoc} đã khai giảng; chỉ ghi danh vào lớp sắp khai giảng.", "maLopHoc");
        if (hv.TrangThai == "Đang học" && hv.LopHoc != null && hv.LopHoc.MaKhoaHoc == lop.MaKhoaHoc && hv.LopHoc.MaLopHoc != lop.MaLopHoc
            && LopChuaKetThuc(hv.LopHoc, homNay))
            throw new NghiepVuException($"Học viên đang học lớp {hv.MaLopHoc} cùng khóa {lop.KhoaHoc!.TenKhoaHoc}: dùng chức năng \"Chuyển lớp cùng khóa\" ở trang học viên.", "maLopHoc");
        if (!daThanhToan)
            throw new NghiepVuException($"Chỉ ghi danh khi học viên đã thanh toán toàn bộ học phí khóa {lop.KhoaHoc!.TenKhoaHoc}: tick ô \"Đã thanh toán\".", "daThanhToan");
        await GhiDanhVaoLopAsync(hv, lop, "maLopHoc", ct);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw LoiTranhChapSiSo(maLopHoc, "maLopHoc"); }
        await tx.CommitAsync(ct);
        return maLopHoc;
    }

    /// <summary>Lớp cùng khóa có thể chuyển tới: cùng cơ sở, chưa kết thúc, còn chỗ, khác lớp hiện tại của học viên.</summary>
    public async Task<List<LopHoc>> LopChuyenDuocAsync(HocVien hv, CancellationToken ct = default)
    {
        var homNay = clock.Now.Date;
        var maKhoa = await db.LopHocs.AsNoTracking().Where(l => l.MaLopHoc == hv.MaLopHoc).Select(l => l.MaKhoaHoc).FirstOrDefaultAsync(ct);
        return await db.LopHocs.AsNoTracking().Include(l => l.KhoaHoc)
            .Where(l => l.MaKhoaHoc == maKhoa && l.MaCoSo == hv.MaCoSo && l.MaLopHoc != hv.MaLopHoc
                        && (l.NgayKetThucDuKien == null || l.NgayKetThucDuKien >= homNay) && l.SiSo < l.SiSoToiDa)
            .OrderBy(l => l.NgayBatDau).ThenBy(l => l.MaLopHoc).ToListAsync(ct);
    }

    /// <summary>
    /// Chuyển học viên đang học (hoặc bảo lưu) sang một lớp khác CÙNG KHÓA của cơ sở: lượt ghi danh hiện tại được chuyển sang lớp mới
    /// (giữ ngày đăng ký và học phí đã thu, không phát sinh doanh thu mới), sĩ số lớp cũ giảm 1, lớp mới tăng 1, học viên chuyển về "Đang học".
    /// </summary>
    public async Task ChuyenLopAsync(UserScope u, string maHocVien, string maLopMoi, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH & quản lý lớp học được chuyển lớp.");
        var homNay = clock.Now.Date;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var hv = await HocVienPhamVi(u).Include(h => h.LopHoc).ThenInclude(l => l!.KhoaHoc).FirstOrDefaultAsync(h => h.MaHocVien == maHocVien, ct)
                 ?? throw new KhongTimThayException();
        if (hv.TrangThai is not ("Đang học" or "Bảo lưu"))
            throw new NghiepVuException("Chỉ chuyển lớp cho học viên đang học hoặc bảo lưu. Học viên đã hoàn thành khóa thì ghi danh lớp mới.", "maLopMoi");
        var lopCu = hv.LopHoc ?? throw new NghiepVuException("Học viên chưa có lớp hiện tại.", "maLopMoi");
        var gd = await db.GhiDanhs.FirstOrDefaultAsync(g => g.MaHocVien == hv.MaHocVien && g.MaLopHoc == lopCu.MaLopHoc, ct)
                 ?? throw new NghiepVuException($"Không tìm thấy lượt ghi danh của học viên ở lớp {lopCu.MaLopHoc}.", "maLopMoi");
        if (string.IsNullOrEmpty(maLopMoi) || maLopMoi == lopCu.MaLopHoc) throw new NghiepVuException("Vui lòng chọn lớp mới khác lớp hiện tại.", "maLopMoi");
        var lopMoi = await LopPhamVi(u).FirstOrDefaultAsync(l => l.MaLopHoc == maLopMoi, ct)
                     ?? throw new NghiepVuException("Không tìm thấy lớp học.", "maLopMoi");
        if (lopMoi.MaKhoaHoc != lopCu.MaKhoaHoc)
            throw new NghiepVuException($"Chỉ chuyển sang lớp cùng khóa {lopCu.KhoaHoc?.TenKhoaHoc}.", "maLopMoi");
        if (!LopChuaKetThuc(lopMoi, homNay)) throw new NghiepVuException($"Lớp {lopMoi.MaLopHoc} đã kết thúc.", "maLopMoi");
        if (lopMoi.SiSo >= lopMoi.SiSoToiDa) throw await LoiLopKinChoAsync(lopMoi, "maLopMoi", ct);
        if (await db.GhiDanhs.AnyAsync(g => g.MaHocVien == hv.MaHocVien && g.MaLopHoc == lopMoi.MaLopHoc, ct))
            throw new NghiepVuException($"Học viên đã từng ghi danh lớp {lopMoi.MaLopHoc}.", "maLopMoi");
        gd.MaLopHoc = lopMoi.MaLopHoc;
        lopCu.SiSo = Math.Max(0, lopCu.SiSo - 1);
        lopMoi.SiSo += 1;
        hv.MaLopHoc = lopMoi.MaLopHoc;
        hv.TrangThai = "Đang học";
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw LoiTranhChapSiSo(lopMoi.MaLopHoc, "maLopMoi"); }
        await tx.CommitAsync(ct);
    }

    /// <summary>Gợi ý học viên của cơ sở theo tên (hoặc mã, SĐT) cho ô "Ghi danh mới".</summary>
    public Task<List<HocVienGoiY>> GoiYHocVienAsync(UserScope u, string? q, int top = 12, CancellationToken ct = default)
    {
        var s = (q ?? "").Trim();
        if (s.Length < 2) return Task.FromResult(new List<HocVienGoiY>());
        return HocVienPhamVi(u).AsNoTracking()
            .Where(h => h.HoTen.Contains(s) || h.MaHocVien == s || h.KhachHang!.SDT.Contains(s))
            .OrderBy(h => h.HoTen).ThenBy(h => h.MaHocVien).Take(top)
            .Select(h => new HocVienGoiY(h.MaHocVien, h.HoTen, h.KhachHang!.SDT, h.TrangThai, h.MaLopHoc, h.LopHoc!.KhoaHoc!.TenKhoaHoc))
            .ToListAsync(ct);
    }

    // ------------------------------------------------------------------ khóa học (UC_05)
    public Task<List<KhoaHoc>> KhoaHocAsync(CancellationToken ct = default) => db.KhoaHocs.AsNoTracking().OrderBy(k => k.MaKhoaHoc).ToListAsync(ct);

    public async Task<string> LuuKhoaHocAsync(UserScope u, string? ma, KhoaHocInput i, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        Validate.BatBuoc(i.TenKhoaHoc, "tên khóa học", nameof(i.TenKhoaHoc));
        if (i.TenKhoaHoc!.Trim().Length > 50) throw new NghiepVuException("Tên khóa học tối đa 50 ký tự.", nameof(i.TenKhoaHoc));
        if (i.DonGia is null or < 0 or > 999_999_999) throw new NghiepVuException("Học phí không hợp lệ.", nameof(i.DonGia));
        var ten = i.TenKhoaHoc.Trim();
        if (await db.KhoaHocs.AnyAsync(k => k.TenKhoaHoc == ten && k.MaKhoaHoc != ma, ct)) throw new NghiepVuException("Tên khóa học đã tồn tại.", nameof(i.TenKhoaHoc));
        KhoaHoc kh;
        if (ma == null) { kh = new KhoaHoc { MaKhoaHoc = await ids.TaoMaAsync(LoaiMa.KhoaHoc, ct) }; db.KhoaHocs.Add(kh); }
        else kh = await db.KhoaHocs.FindAsync([ma], ct) ?? throw new KhongTimThayException();
        kh.TenKhoaHoc = ten; kh.DonGia = Math.Round(i.DonGia.Value, 0);
        await db.SaveChangesAsync(ct);
        return kh.MaKhoaHoc;
    }
}
