using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record KhachHangItem(string MaKhachHang, string HoTen, string SDT, string? QuanHe, string HangThanhVien, int SoKhoaHocDaDK,
    DateTime NgayDangKyLanDau, int SoHocVien, string HocVien);
public sealed record HocVienItem(string MaHocVien, string HoTen, DateTime NgaySinh, string GioiTinh, string TrangThai, int SoKhoaDaHoc,
    string MaKhachHang, string TenKhachHang, string MaLopHoc, string TenKhoaHoc, DateTime? NgayBatDau, bool ChoXepLop);
public sealed record LopHocItem(string MaLopHoc, string MaKhoaHoc, string TenKhoaHoc, string? NgayTrongTuan, string? CaHoc, DateTime? NgayBatDau,
    int SiSo, int SiSoToiDa, string MaCoSo);
public sealed record GhiDanhItem(string MaGhiDanh, DateTime NgayDangKy, string TrangThaiThanhToan, string MaHocVien, string TenHocVien,
    string MaLopHoc, string TenKhoaHoc, DateTime? NgayBatDau, decimal DonGia);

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
}

public sealed class LopHocInput
{
    public string? MaKhoaHoc { get; set; }
    public string? NgayTrongTuan { get; set; }
    public string? CaHoc { get; set; }
    public DateTime? NgayBatDau { get; set; }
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
    private NghiepVuOptions NV => nv.Value;

    // ------------------------------------------------------------------ phạm vi theo cơ sở
    public IQueryable<KhachHang> KhachHangPhamVi(UserScope u) =>
        u.LaBGD ? db.KhachHangs : db.KhachHangs.Where(k => k.HocViens.Any(h => h.MaCoSo == u.MaCoSo) || (k.Lead != null && k.Lead.MaCoSo == u.MaCoSo));

    public IQueryable<HocVien> HocVienPhamVi(UserScope u) => u.LaBGD ? db.HocViens : db.HocViens.Where(h => h.MaCoSo == u.MaCoSo);
    public IQueryable<LopHoc> LopPhamVi(UserScope u) => u.LaBGD ? db.LopHocs : db.LopHocs.Where(l => l.MaCoSo == u.MaCoSo);

    // ------------------------------------------------------------------ khách hàng
    public async Task<PagedResult<KhachHangItem>> KhachHangAsync(UserScope u, string? q, string? hang, int page, int size = 15, CancellationToken ct = default)
    {
        var x = KhachHangPhamVi(u);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(k => k.HoTen.Contains(s) || k.SDT.Contains(s) || k.CCCD == s || k.MaKhachHang == s || k.HocViens.Any(h => h.HoTen.Contains(s)));
        }
        if (!string.IsNullOrEmpty(hang)) x = x.Where(k => k.HangThanhVien == hang);
        var total = await x.CountAsync(ct);
        var rows = await x.OrderByDescending(k => k.NgayDangKyLanDau).ThenByDescending(k => k.MaKhachHang).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(k => new { k.MaKhachHang, k.HoTen, k.SDT, k.QuanHeVoiHocVien, k.HangThanhVien, k.SoKhoaHocDaDK, k.NgayDangKyLanDau,
                SoHv = k.HocViens.Count(), Ten = k.HocViens.Select(h => h.HoTen).ToList() }).ToListAsync(ct);
        return new PagedResult<KhachHangItem>(rows.Select(r => new KhachHangItem(r.MaKhachHang, r.HoTen, r.SDT, r.QuanHeVoiHocVien, r.HangThanhVien,
            r.SoKhoaHocDaDK, r.NgayDangKyLanDau, r.SoHv, string.Join(", ", r.Ten))).ToList(), total, Math.Max(1, page), size);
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
    private static IQueryable<HocVien> ChoXepLop(IQueryable<HocVien> q) =>
        q.Where(h => !h.GhiDanhs.Any(g => g.MaLopHoc == h.MaLopHoc));

    public async Task<PagedResult<HocVienItem>> HocVienAsync(UserScope u, string? q, string? trangThai, bool chiChoXepLop, int page, int size = 15, CancellationToken ct = default)
    {
        var x = HocVienPhamVi(u);
        if (chiChoXepLop) x = ChoXepLop(x);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            x = x.Where(h => h.HoTen.Contains(s) || h.MaHocVien == s || h.KhachHang!.HoTen.Contains(s) || h.KhachHang.SDT.Contains(s));
        }
        if (!string.IsNullOrEmpty(trangThai)) x = x.Where(h => h.TrangThai == trangThai);
        var total = await x.CountAsync(ct);
        var rows = await x.OrderByDescending(h => h.MaHocVien).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(h => new HocVienItem(h.MaHocVien, h.HoTen, h.NgaySinh, h.GioiTinh, h.TrangThai, h.SoKhoaDaHoc, h.MaKhachHang, h.KhachHang!.HoTen,
                h.MaLopHoc, h.LopHoc!.KhoaHoc!.TenKhoaHoc, h.LopHoc.NgayBatDau, !h.GhiDanhs.Any(g => g.MaLopHoc == h.MaLopHoc)))
            .ToListAsync(ct);
        return new PagedResult<HocVienItem>(rows, total, Math.Max(1, page), size);
    }

    public Task<int> DemChoXepLopAsync(UserScope u, CancellationToken ct = default) => ChoXepLop(HocVienPhamVi(u)).CountAsync(ct);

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
        hv.HoTen = i.HoTen!.Trim(); hv.GioiTinh = i.GioiTinh; hv.NgaySinh = i.NgaySinh.Value.Date; hv.TrangThai = i.TrangThai;
        await db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------ lớp học
    public async Task<List<LopHocItem>> LopHocAsync(UserScope u, string? maKhoaHoc, string? thoiGian, CancellationToken ct = default)
    {
        var x = LopPhamVi(u);
        if (!string.IsNullOrEmpty(maKhoaHoc)) x = x.Where(l => l.MaKhoaHoc == maKhoaHoc);
        var homNay = clock.Now.Date;
        var ketThucSom = homNay.AddDays(-NV.ThoiLuongKhoaHocNgay);
        x = thoiGian switch
        {
            "sap" => x.Where(l => l.NgayBatDau >= homNay),
            "dang" => x.Where(l => l.NgayBatDau < homNay && l.NgayBatDau >= ketThucSom),
            "da" => x.Where(l => l.NgayBatDau < ketThucSom),
            _ => x,
        };
        return await x.OrderByDescending(l => l.NgayBatDau).Take(300)
            .Select(l => new LopHocItem(l.MaLopHoc, l.MaKhoaHoc, l.KhoaHoc!.TenKhoaHoc, l.NgayTrongTuan, l.CaHoc, l.NgayBatDau, l.GhiDanhs.Count, l.SiSoToiDa, l.MaCoSo))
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
            lop = await LopPhamVi(u).Include(l => l.GhiDanhs).FirstOrDefaultAsync(l => l.MaLopHoc == ma, ct) ?? throw new KhongTimThayException();
            if (i.SiSoToiDa < lop.GhiDanhs.Count) throw new NghiepVuException($"Lớp đã có {lop.GhiDanhs.Count} học viên, sĩ số tối đa không được nhỏ hơn.", nameof(i.SiSoToiDa));
            if (lop.MaKhoaHoc != i.MaKhoaHoc && lop.GhiDanhs.Count > 0) throw new NghiepVuException("Lớp đã có học viên ghi danh nên không đổi được khóa học.", nameof(i.MaKhoaHoc));
        }
        lop.MaKhoaHoc = i.MaKhoaHoc; lop.NgayTrongTuan = i.NgayTrongTuan; lop.CaHoc = i.CaHoc; lop.NgayBatDau = i.NgayBatDau.Value.Date; lop.SiSoToiDa = i.SiSoToiDa;
        await db.SaveChangesAsync(ct);
        return lop.MaLopHoc;
    }

    // ------------------------------------------------------------------ ghi danh
    public async Task<PagedResult<GhiDanhItem>> GhiDanhAsync(UserScope u, string? q, string? thanhToan, string? maLop, int page, int size = 15, CancellationToken ct = default)
    {
        var x = db.GhiDanhs.Where(g => u.LaBGD || g.LopHoc!.MaCoSo == u.MaCoSo);
        if (!string.IsNullOrWhiteSpace(q)) x = x.Where(g => g.HocVien!.HoTen.Contains(q.Trim()) || g.MaHocVien == q.Trim() || g.MaGhiDanh == q.Trim());
        if (!string.IsNullOrEmpty(thanhToan)) x = x.Where(g => g.TrangThaiThanhToan == thanhToan);
        if (!string.IsNullOrEmpty(maLop)) x = x.Where(g => g.MaLopHoc == maLop);
        var total = await x.CountAsync(ct);
        var rows = await x.OrderByDescending(g => g.NgayDangKy).ThenByDescending(g => g.MaGhiDanh).Skip((Math.Max(1, page) - 1) * size).Take(size)
            .Select(g => new GhiDanhItem(g.MaGhiDanh, g.NgayDangKy, g.TrangThaiThanhToan, g.MaHocVien, g.HocVien!.HoTen, g.MaLopHoc,
                g.LopHoc!.KhoaHoc!.TenKhoaHoc, g.LopHoc.NgayBatDau, g.LopHoc.KhoaHoc.DonGia)).ToListAsync(ct);
        return new PagedResult<GhiDanhItem>(rows, total, Math.Max(1, page), size);
    }

    /// <summary>UC_12 - Ghi danh học viên vào lớp: kiểm tra sĩ số còn trống; đủ sĩ số thì gợi ý lớp khác cùng khóa (UAT_18).</summary>
    public async Task<string> GhiDanhAsync(UserScope u, string maHocVien, string maLopHoc, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException("Chỉ nhân viên CSKH & quản lý lớp học được ghi danh.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var hv = await HocVienPhamVi(u).Include(h => h.KhachHang).FirstOrDefaultAsync(h => h.MaHocVien == maHocVien, ct)
                 ?? throw new NghiepVuException("Không tìm thấy học viên trong cơ sở.");
        var lop = await LopPhamVi(u).Include(l => l.KhoaHoc).FirstOrDefaultAsync(l => l.MaLopHoc == maLopHoc, ct)
                  ?? throw new NghiepVuException("Không tìm thấy lớp học.");
        if (await db.GhiDanhs.AnyAsync(g => g.MaHocVien == maHocVien && g.MaLopHoc == maLopHoc, ct))
            throw new NghiepVuException("Học viên đã được ghi danh vào lớp này.");
        var siSo = await db.GhiDanhs.CountAsync(g => g.MaLopHoc == maLopHoc, ct);
        if (siSo >= lop.SiSoToiDa)
        {
            var homNay = clock.Now.Date;
            var goiY = await db.LopHocs.Where(l => l.MaKhoaHoc == lop.MaKhoaHoc && l.MaCoSo == lop.MaCoSo && l.MaLopHoc != maLopHoc && l.NgayBatDau >= homNay
                                                  && l.GhiDanhs.Count < l.SiSoToiDa).OrderBy(l => l.NgayBatDau).Select(l => l.MaLopHoc).Take(3).ToListAsync(ct);
            throw new NghiepVuException($"Lớp {maLopHoc} đã đủ sĩ số ({siSo}/{lop.SiSoToiDa})." +
                (goiY.Count > 0 ? $" Gợi ý lớp cùng khóa còn chỗ: {string.Join(", ", goiY)}." : " Hiện không còn lớp cùng khóa còn chỗ, vui lòng mở lớp mới."));
        }
        db.GhiDanhs.Add(new GhiDanh
        {
            MaGhiDanh = await ids.TaoMaAsync(LoaiMa.GhiDanh, ct), NgayDangKy = clock.Now.Date, TrangThaiThanhToan = "Chưa thanh toán",
            MaHocVien = maHocVien, MaLopHoc = maLopHoc,
        });
        hv.MaLopHoc = maLopHoc;
        hv.SoKhoaDaHoc += 1;
        hv.TrangThai = "Đang học";
        hv.KhachHang!.SoKhoaHocDaDK += 1;
        hv.KhachHang.HangThanhVien = KhachHangRules.HangThanhVien(hv.KhachHang.SoKhoaHocDaDK, NV);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return maLopHoc;
    }

    public async Task CapNhatThanhToanAsync(UserScope u, string maGhiDanh, string trangThai, CancellationToken ct = default)
    {
        if (!u.LaCSKH) throw new KhongCoQuyenException();
        if (!DanhMuc.TrangThaiThanhToan.Contains(trangThai)) throw new NghiepVuException("Trạng thái thanh toán không hợp lệ.");
        var g = await db.GhiDanhs.FirstOrDefaultAsync(x => x.MaGhiDanh == maGhiDanh && x.LopHoc!.MaCoSo == u.MaCoSo, ct) ?? throw new KhongTimThayException();
        g.TrangThaiThanhToan = trangThai;
        await db.SaveChangesAsync(ct);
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
