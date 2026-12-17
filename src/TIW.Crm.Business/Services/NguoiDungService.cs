using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed class NguoiDungInput
{
    public string? HoTen { get; set; }
    public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? TaiKhoan { get; set; }
    public string? CCCD { get; set; }
    public string? SDT { get; set; }
    public string? DiaChi { get; set; }
    public string? MaVaiTro { get; set; }
    public string? MaCoSo { get; set; }
    public string? MatKhauTam { get; set; }
}

public sealed record KetQuaDangNhap(bool ThanhCong, NguoiDung? NguoiDung, string? Loi);

/// <summary>Xác thực (UC_01, UC_02): mật khẩu băm PBKDF2 + salt, giới hạn số lần nhập sai, đặt lại mật khẩu qua liên kết có hạn.</summary>
public sealed class AuthService(CrmDbContext db, IMemoryCache cache, IOptions<NghiepVuOptions> nv,
    IDataProtectionProvider dp, ILogger<AuthService> log)
{
    private readonly PasswordHasher<NguoiDung> _hasher = new();
    private readonly ITimeLimitedDataProtector _token = dp.CreateProtector("TIW.Crm.DatLaiMatKhau").ToTimeLimitedDataProtector();
    private NghiepVuOptions NV => nv.Value;

    public string BamMatKhau(NguoiDung nd, string matKhau) => _hasher.HashPassword(nd, matKhau);

    public async Task<KetQuaDangNhap> DangNhapAsync(string? taiKhoan, string? matKhau, CancellationToken ct = default)
    {
        var tk = (taiKhoan ?? "").Trim().ToLowerInvariant();
        var khoa = "login-fail:" + tk;
        var soLanSai = cache.GetOrCreate(khoa, _ => 0);
        if (soLanSai >= NV.SoLanDangNhapSaiToiDa)
            return new(false, null, $"Bạn đã nhập sai quá {NV.SoLanDangNhapSaiToiDa} lần. Vui lòng thử lại sau {NV.PhutKhoaDangNhap} phút hoặc dùng \"Quên mật khẩu\".");
        var nd = await db.NguoiDungs.Include(n => n.VaiTro).Include(n => n.CoSo).FirstOrDefaultAsync(n => n.TaiKhoan == tk, ct);
        var dung = nd != null && !string.IsNullOrEmpty(matKhau) && _hasher.VerifyHashedPassword(nd, nd.MatKhau, matKhau) != PasswordVerificationResult.Failed;
        if (!dung)
        {
            cache.Set(khoa, soLanSai + 1, TimeSpan.FromMinutes(NV.PhutKhoaDangNhap));
            log.LogWarning("Đăng nhập không thành công cho tài khoản {TaiKhoan} (lần {Lan})", tk, soLanSai + 1);
            return new(false, null, "Đăng nhập không thành công. Tên tài khoản hoặc mật khẩu không đúng.");
        }
        if (nd!.TrangThai != TrangThaiNguoiDung.HoatDong)
            return new(false, null, $"Tài khoản đang ở trạng thái \"{nd.TrangThai}\". Vui lòng liên hệ quản lý.");
        cache.Remove(khoa);
        return new(true, nd, null);
    }

    public async Task DoiMatKhauAsync(string maNguoiDung, string? hienTai, string? moi, string? xacNhan, CancellationToken ct = default)
    {
        var nd = await db.NguoiDungs.FindAsync([maNguoiDung], ct) ?? throw new KhongTimThayException();
        if (string.IsNullOrEmpty(hienTai) || _hasher.VerifyHashedPassword(nd, nd.MatKhau, hienTai) == PasswordVerificationResult.Failed)
            throw new NghiepVuException("Mật khẩu hiện tại không đúng.", "MatKhauHienTai");
        DatMatKhauMoi(nd, moi, xacNhan);
        if (hienTai == moi) throw new NghiepVuException("Mật khẩu mới phải khác mật khẩu hiện tại.", "MatKhauMoi");
        await db.SaveChangesAsync(ct);
    }

    private void DatMatKhauMoi(NguoiDung nd, string? moi, string? xacNhan)
    {
        if (!Validate.MatKhauDuManh(moi)) throw new NghiepVuException("Mật khẩu mới tối thiểu 8 ký tự, gồm cả chữ và số.", "MatKhauMoi");
        if (moi != xacNhan) throw new NghiepVuException("Xác nhận mật khẩu không khớp.", "XacNhanMatKhau");
        nd.MatKhau = _hasher.HashPassword(nd, moi!);
        nd.BatBuocDoiMatKhau = false;
    }

    /// <summary>Luồng phụ 1 UC_01: nhập SĐT đã đăng ký -> sinh liên kết đặt lại (hạn 30 phút) "gửi" qua SĐT.</summary>
    public async Task<(string? Token, string? HoTen)> TaoTokenDatLaiAsync(string? sdt, CancellationToken ct = default)
    {
        var so = Validate.ChuanHoaSdt(sdt);
        var nd = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.SDT == so && n.TrangThai == TrangThaiNguoiDung.HoatDong, ct);
        if (nd == null) return (null, null);
        // gắn kèm dấu vân tay mật khẩu hiện tại -> liên kết tự vô hiệu sau khi đã đổi mật khẩu
        var token = _token.Protect($"{nd.MaNguoiDung}|{VanTay(nd.MatKhau)}", TimeSpan.FromMinutes(30));
        return (token, nd.HoTen);
    }

    public async Task DatLaiMatKhauAsync(string? token, string? moi, string? xacNhan, CancellationToken ct = default)
    {
        string payload;
        try { payload = _token.Unprotect(token ?? ""); }
        catch (CryptographicException) { throw new NghiepVuException("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn."); }
        var parts = payload.Split('|');
        var nd = await db.NguoiDungs.FindAsync([parts[0]], ct) ?? throw new NghiepVuException("Liên kết không hợp lệ.");
        if (parts.Length < 2 || parts[1] != VanTay(nd.MatKhau)) throw new NghiepVuException("Liên kết đặt lại mật khẩu đã được sử dụng.");
        DatMatKhauMoi(nd, moi, xacNhan);
        await db.SaveChangesAsync(ct);
        cache.Remove("login-fail:" + nd.TaiKhoan);
    }

    private static string VanTay(string hash) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(hash)))[..16];

    public string SinhMatKhauTam()
    {
        const string chu = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string so = "23456789";
        static int r(int n) => RandomNumberGenerator.GetInt32(n);
        var s = new string(Enumerable.Range(0, 6).Select(_ => chu[r(chu.Length)]).ToArray()) + so[r(so.Length)] + so[r(so.Length)];
        return "Tiw" + s;
    }
}

/// <summary>UC_03 - Quản lý người dùng: tạo hồ sơ & tài khoản, khóa/vô hiệu hóa (không xóa vật lý), phân quyền vai trò.</summary>
public sealed class NguoiDungService(CrmDbContext db, IIdGenerator ids, AuthService auth, ThongBaoService thongBao)
{
    public IQueryable<NguoiDung> PhamVi(UserScope u) =>
        u.LaBGD ? db.NguoiDungs : u.LaQLCS ? db.NguoiDungs.Where(n => n.MaCoSo == u.MaCoSo) : db.NguoiDungs.Where(_ => false);

    public Task<List<NguoiDung>> DanhSachAsync(UserScope u, string? q, string? vaiTro, string? maCoSo = null, CancellationToken ct = default)
    {
        var x = PhamVi(u).Include(n => n.VaiTro).Include(n => n.CoSo).AsNoTracking();
        if (u.LaBGD && !string.IsNullOrEmpty(maCoSo)) x = x.Where(n => n.MaCoSo == maCoSo);
        if (!string.IsNullOrWhiteSpace(q)) x = x.Where(n => n.HoTen.Contains(q) || n.TaiKhoan.Contains(q) || n.SDT.Contains(q));
        if (!string.IsNullOrEmpty(vaiTro)) x = x.Where(n => n.MaVaiTro == vaiTro);
        return x.OrderBy(n => n.MaVaiTro).ThenBy(n => n.HoTen).ToListAsync(ct);
    }

    public async Task<NguoiDung> LayAsync(UserScope u, string ma, CancellationToken ct = default) =>
        await PhamVi(u).Include(n => n.VaiTro).Include(n => n.CoSo).AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == ma, ct)
        ?? throw new KhongTimThayException("Không tìm thấy người dùng.");

    /// <summary>Vai trò được phép gán: BGD gán mọi vai trò; QLCS chỉ gán TVV / CSKH trong cơ sở mình.</summary>
    public static string[] VaiTroDuocGan(UserScope u) =>
        u.LaBGD ? [VaiTroMa.BanGiamDoc, VaiTroMa.QuanLyCoSo, VaiTroMa.TuVanVien, VaiTroMa.Cskh] : [VaiTroMa.TuVanVien, VaiTroMa.Cskh];

    private async Task KiemTraAsync(UserScope u, NguoiDungInput i, string? ma, CancellationToken ct)
    {
        Validate.BatBuoc(i.HoTen, "họ tên", nameof(i.HoTen));
        if (i.HoTen!.Trim().Length > 30) throw new NghiepVuException("Họ tên tối đa 30 ký tự.", nameof(i.HoTen));
        if (i.GioiTinh is null || !DanhMuc.GioiTinh.Contains(i.GioiTinh)) throw new NghiepVuException("Vui lòng chọn giới tính.", nameof(i.GioiTinh));
        if (i.NgaySinh is null || i.NgaySinh > DateTime.Today.AddYears(-16)) throw new NghiepVuException("Ngày sinh không hợp lệ (nhân viên từ đủ 16 tuổi).", nameof(i.NgaySinh));
        var sdt = Validate.ChuanHoaSdt(i.SDT);
        if (!Validate.LaSdt(sdt)) throw new NghiepVuException("Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.", nameof(i.SDT));
        if (!Validate.LaCccd(i.CCCD?.Trim())) throw new NghiepVuException("CCCD phải gồm 12 chữ số.", nameof(i.CCCD));
        Validate.BatBuoc(i.DiaChi, "địa chỉ", nameof(i.DiaChi));
        if (i.MaVaiTro is null || !VaiTroDuocGan(u).Contains(i.MaVaiTro)) throw new NghiepVuException("Vai trò không hợp lệ hoặc bạn không được gán vai trò này.", nameof(i.MaVaiTro));
        var coSo = u.LaBGD ? i.MaCoSo : u.MaCoSo;
        if (coSo is null || !await db.CoSos.AnyAsync(c => c.MaCoSo == coSo, ct)) throw new NghiepVuException("Vui lòng chọn cơ sở.", nameof(i.MaCoSo));
        if (await db.NguoiDungs.AnyAsync(n => n.SDT == sdt && n.MaNguoiDung != ma, ct)) throw new NghiepVuException("Số điện thoại đã được dùng cho tài khoản khác.", nameof(i.SDT));
        var cccd = i.CCCD!.Trim();
        if (await db.NguoiDungs.AnyAsync(n => n.CCCD == cccd && n.MaNguoiDung != ma, ct)) throw new NghiepVuException("CCCD đã được sử dụng.", nameof(i.CCCD));
    }

    public async Task<string> GoiYTaiKhoanAsync(string? hoTen, CancellationToken ct = default)
    {
        var parts = KhongDau(hoTen ?? "").ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "";
        var goc = parts.Length >= 2 ? parts[^2] + parts[^1] : parts[^1];
        goc = new string(goc.Where(char.IsLetterOrDigit).ToArray());
        if (goc.Length > 16) goc = goc[..16];
        var tk = goc;
        for (var n = 2; await db.NguoiDungs.AnyAsync(x => x.TaiKhoan == tk, ct); n++) tk = goc + n;
        return tk;
    }

    /// <summary>Tạo hồ sơ & tài khoản với mật khẩu tạm; buộc đổi mật khẩu ở lần đăng nhập đầu tiên.</summary>
    public async Task<(string Ma, string TaiKhoan, string MatKhauTam)> TaoAsync(UserScope u, NguoiDungInput i, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        await KiemTraAsync(u, i, null, ct);
        var tk = await KiemTraTaiKhoanAsync(string.IsNullOrWhiteSpace(i.TaiKhoan) ? await GoiYTaiKhoanAsync(i.HoTen, ct) : i.TaiKhoan, null, ct);
        var mk = string.IsNullOrWhiteSpace(i.MatKhauTam) ? auth.SinhMatKhauTam() : i.MatKhauTam;
        if (!Validate.MatKhauDuManh(mk)) throw new NghiepVuException("Mật khẩu tạm tối thiểu 8 ký tự, gồm cả chữ và số.", nameof(i.MatKhauTam));
        var nd = new NguoiDung
        {
            MaNguoiDung = await ids.TaoMaAsync(LoaiMa.NguoiDung, ct), HoTen = i.HoTen!.Trim(), GioiTinh = i.GioiTinh!, NgaySinh = i.NgaySinh!.Value.Date,
            TaiKhoan = tk, CCCD = i.CCCD!.Trim(), SDT = Validate.ChuanHoaSdt(i.SDT), DiaChi = i.DiaChi!.Trim(), MaVaiTro = i.MaVaiTro!,
            MaCoSo = u.LaBGD ? i.MaCoSo! : u.MaCoSo, TrangThai = TrangThaiNguoiDung.HoatDong, BatBuocDoiMatKhau = true,
        };
        nd.MatKhau = auth.BamMatKhau(nd, mk);
        db.NguoiDungs.Add(nd);
        await db.SaveChangesAsync(ct);
        return (nd.MaNguoiDung, tk, mk);
    }

    public async Task CapNhatAsync(UserScope u, string ma, NguoiDungInput i, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        var nd = await PhamVi(u).FirstOrDefaultAsync(n => n.MaNguoiDung == ma, ct) ?? throw new KhongTimThayException();
        if (!VaiTroDuocGan(u).Contains(nd.MaVaiTro)) throw new KhongCoQuyenException("Bạn không được chỉnh sửa tài khoản có vai trò này.");
        if (ma == u.MaNguoiDung && i.MaVaiTro != nd.MaVaiTro) throw new NghiepVuException("Không tự thay đổi vai trò của chính mình.", nameof(i.MaVaiTro));
        await KiemTraAsync(u, i, ma, ct);
        if (nd.MaVaiTro == VaiTroMa.TuVanVien && i.MaVaiTro != VaiTroMa.TuVanVien
            && await db.Leads.AnyAsync(l => l.MaNguoiDung == ma && TrangThaiLead.DangXuLy.Contains(l.TrangThai), ct))
            throw new NghiepVuException("Tư vấn viên còn lead đang xử lý. Vui lòng chuyển lead cho người khác trước khi đổi vai trò.", nameof(i.MaVaiTro));
        var tk = await KiemTraTaiKhoanAsync(i.TaiKhoan, ma, ct);
        nd.HoTen = i.HoTen!.Trim(); nd.GioiTinh = i.GioiTinh!; nd.NgaySinh = i.NgaySinh!.Value.Date; nd.CCCD = i.CCCD!.Trim();
        nd.SDT = Validate.ChuanHoaSdt(i.SDT); nd.DiaChi = i.DiaChi!.Trim(); nd.MaVaiTro = i.MaVaiTro!;
        nd.TaiKhoan = tk;            // đổi tên tài khoản: từ lần đăng nhập sau người này dùng tên mới (phiên đăng nhập theo mã người dùng nên không bị ảnh hưởng)
        if (u.LaBGD) nd.MaCoSo = i.MaCoSo!;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Chuẩn hóa và kiểm tra tên tài khoản: 3-20 ký tự gồm chữ không dấu, số, dấu chấm hoặc gạch dưới; không trùng tài khoản khác.</summary>
    private async Task<string> KiemTraTaiKhoanAsync(string? taiKhoan, string? maNguoiDung, CancellationToken ct)
    {
        var tk = (taiKhoan ?? "").Trim().ToLowerInvariant();
        if (tk.Length is < 3 or > 20 || !tk.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_'))
            throw new NghiepVuException("Tên tài khoản 3-20 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới.", nameof(NguoiDungInput.TaiKhoan));
        if (await db.NguoiDungs.AnyAsync(n => n.TaiKhoan == tk && n.MaNguoiDung != maNguoiDung, ct))
            throw new NghiepVuException("Tên tài khoản đã tồn tại.", nameof(NguoiDungInput.TaiKhoan));
        return tk;
    }

    public Task<int> DemYeuCauMoAsync(string maNguoiDung, CancellationToken ct = default) =>
        db.YeuCauHoTros.CountAsync(y => y.MaNguoiDung == maNguoiDung && y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet, ct);

    /// <summary>
    /// Khóa / vô hiệu hóa / mở khóa tài khoản (UC_03 luồng phụ 2, sơ đồ tuần tự Hình 3.7). Nhân viên còn lead đang xử lý hoặc yêu cầu hỗ trợ chưa giải quyết
    /// thì bắt buộc chọn người nhận lại: việc được chuyển, người nhận được thông báo và tài khoản đổi trạng thái trong cùng một giao dịch.
    /// </summary>
    public async Task DoiTrangThaiAsync(UserScope u, string ma, string trangThai, string? chuyenLeadCho, CancellationToken ct = default,
        string? chuyenYeuCauCho = null)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        if (ma == u.MaNguoiDung) throw new NghiepVuException("Không thể tự khóa tài khoản của chính mình.");
        var nd = await PhamVi(u).FirstOrDefaultAsync(n => n.MaNguoiDung == ma, ct) ?? throw new KhongTimThayException();
        if (!VaiTroDuocGan(u).Contains(nd.MaVaiTro)) throw new KhongCoQuyenException();
        if (trangThai is not (TrangThaiNguoiDung.HoatDong or TrangThaiNguoiDung.DaKhoa or TrangThaiNguoiDung.NgungHoatDong))
            throw new NghiepVuException("Trạng thái không hợp lệ.");
        if (trangThai == TrangThaiNguoiDung.HoatDong)
        {
            nd.TrangThai = trangThai;
            await db.SaveChangesAsync(ct);
            return;
        }

        // UC_03 luồng phụ 2: nhân viên còn việc đang mở thì phải chọn người nhận lại trước khi khóa / vô hiệu hóa.
        var leads = await db.Leads.Where(l => l.MaNguoiDung == ma && TrangThaiLead.DangXuLy.Contains(l.TrangThai)).ToListAsync(ct);
        var ycs = await db.YeuCauHoTros.Where(y => y.MaNguoiDung == ma && y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet).ToListAsync(ct);
        NguoiDung? tv = null, nv = null;
        if (leads.Count > 0)
        {
            if (string.IsNullOrEmpty(chuyenLeadCho))
                throw new NghiepVuException($"{nd.HoTen} đang phụ trách {leads.Count} lead đang xử lý. Vui lòng chọn tư vấn viên nhận lại trước khi khóa tài khoản.",
                    "chuyenLeadCho");
            tv = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == chuyenLeadCho && n.MaNguoiDung != ma && n.MaVaiTro == VaiTroMa.TuVanVien
                                                                             && n.TrangThai == TrangThaiNguoiDung.HoatDong && n.MaCoSo == nd.MaCoSo, ct)
                 ?? throw new NghiepVuException("Tư vấn viên nhận lại lead phải đang hoạt động và cùng cơ sở.", "chuyenLeadCho");
        }
        if (ycs.Count > 0)
        {
            if (string.IsNullOrEmpty(chuyenYeuCauCho))
                throw new NghiepVuException($"{nd.HoTen} đang phụ trách {ycs.Count} yêu cầu hỗ trợ chưa giải quyết. Vui lòng chọn nhân viên CSKH nhận lại trước khi khóa tài khoản.",
                    "chuyenYeuCauCho");
            nv = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == chuyenYeuCauCho && n.MaNguoiDung != ma && n.MaVaiTro == VaiTroMa.Cskh
                                                                             && n.TrangThai == TrangThaiNguoiDung.HoatDong && n.MaCoSo == nd.MaCoSo, ct)
                 ?? throw new NghiepVuException("Nhân viên CSKH nhận lại yêu cầu phải đang hoạt động và cùng cơ sở.", "chuyenYeuCauCho");
        }

        // Một giao dịch: chuyển việc, gửi thông báo cho người nhận, đổi trạng thái tài khoản.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (tv != null)
        {
            foreach (var l in leads) l.MaNguoiDung = tv.MaNguoiDung;
            await thongBao.ThemAsync(tv.MaNguoiDung, $"{u.HoTen} đã chuyển cho bạn {leads.Count} lead đang xử lý của {nd.HoTen} (tài khoản ngừng hoạt động).", "/Lead", ct);
        }
        if (nv != null)
        {
            foreach (var y in ycs) y.MaNguoiDung = nv.MaNguoiDung;
            await thongBao.ThemAsync(nv.MaNguoiDung, $"{u.HoTen} đã chuyển cho bạn {ycs.Count} yêu cầu hỗ trợ chưa giải quyết của {nd.HoTen} (tài khoản ngừng hoạt động).", "/YeuCau", ct);
        }
        nd.TrangThai = trangThai;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<string> DatLaiMatKhauTamAsync(UserScope u, string ma, CancellationToken ct = default)
    {
        if (!u.LaQuanLy) throw new KhongCoQuyenException();
        var nd = await PhamVi(u).FirstOrDefaultAsync(n => n.MaNguoiDung == ma, ct) ?? throw new KhongTimThayException();
        if (!VaiTroDuocGan(u).Contains(nd.MaVaiTro)) throw new KhongCoQuyenException();
        var mk = auth.SinhMatKhauTam();
        nd.MatKhau = auth.BamMatKhau(nd, mk);
        nd.BatBuocDoiMatKhau = true;
        await db.SaveChangesAsync(ct);
        return mk;
    }

    public Task<int> DemLeadDangXuLyAsync(string ma, CancellationToken ct = default) =>
        db.Leads.CountAsync(l => l.MaNguoiDung == ma && TrangThaiLead.DangXuLy.Contains(l.TrangThai), ct);

    private static string KhongDau(string s)
    {
        s = s.Replace('Đ', 'D').Replace('đ', 'd');
        var n = s.Normalize(System.Text.NormalizationForm.FormD);
        return new string(n.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
    }
}

/// <summary>UC_04 - Quản lý cơ sở và danh mục nguồn lead (Ban Giám đốc).</summary>
public sealed class DanhMucService(CrmDbContext db, IIdGenerator ids)
{
    public Task<List<CoSo>> CoSoAsync(CancellationToken ct = default) => db.CoSos.AsNoTracking().OrderBy(c => c.MaCoSo).ToListAsync(ct);

    /// <summary>Cơ sở kinh doanh (không gồm văn phòng trung tâm): dùng cho bộ lọc theo cơ sở, báo cáo và phân tích.</summary>
    public Task<List<CoSo>> CoSoKinhDoanhAsync(CancellationToken ct = default) => db.CoSoKinhDoanh().AsNoTracking().OrderBy(c => c.MaCoSo).ToListAsync(ct);

    /// <summary>Nhân viên cho bộ lọc chung của danh sách tổng: theo vai trò, trong phạm vi người xem (Ban Giám đốc lọc thêm theo cơ sở đã chọn).</summary>
    public Task<List<NguoiDung>> NhanVienLocAsync(UserScope u, string? maCoSo, IReadOnlyCollection<string> vaiTro, CancellationToken ct = default)
    {
        var cs = u.LaBGD ? (string.IsNullOrEmpty(maCoSo) ? null : maCoSo) : u.MaCoSo;
        return db.NguoiDungs.AsNoTracking().Include(n => n.CoSo)
            .Where(n => vaiTro.Contains(n.MaVaiTro) && (cs == null || n.MaCoSo == cs))
            .OrderBy(n => n.MaCoSo).ThenBy(n => n.HoTen).ToListAsync(ct);
    }

    public async Task<string> LuuCoSoAsync(UserScope u, string? ma, string? ten, string? diaChi, CancellationToken ct = default)
    {
        if (!u.LaBGD) throw new KhongCoQuyenException();
        Validate.BatBuoc(ten, "tên cơ sở", "TenCoSo");
        Validate.BatBuoc(diaChi, "địa chỉ", "DiaChi");
        if (await db.CoSos.AnyAsync(c => c.TenCoSo == ten!.Trim() && c.MaCoSo != ma, ct)) throw new NghiepVuException("Tên cơ sở đã tồn tại.", "TenCoSo");
        CoSo cs;
        if (ma == null) { cs = new CoSo { MaCoSo = await ids.TaoMaAsync(LoaiMa.CoSo, ct) }; db.CoSos.Add(cs); }
        else cs = await db.CoSos.FindAsync([ma], ct) ?? throw new KhongTimThayException();
        cs.TenCoSo = ten!.Trim(); cs.DiaChi = diaChi!.Trim();
        await db.SaveChangesAsync(ct);
        return cs.MaCoSo;
    }

    public Task<List<DanhMucNguonLead>> NguonLeadAsync(CancellationToken ct = default) => db.DanhMucNguonLeads.AsNoTracking().OrderBy(n => n.TenNguon).ToListAsync(ct);

    public async Task ThemNguonLeadAsync(UserScope u, string? ten, CancellationToken ct = default)
    {
        if (!u.LaBGD) throw new KhongCoQuyenException();
        Validate.BatBuoc(ten, "tên nguồn lead", "TenNguon");
        var t = ten!.Trim();
        if (t.Length > 30) throw new NghiepVuException("Tên nguồn tối đa 30 ký tự.", "TenNguon");
        if (await db.DanhMucNguonLeads.AnyAsync(n => n.TenNguon == t, ct)) throw new NghiepVuException($"Nguồn lead \"{t}\" đã có trong danh mục.", "TenNguon");
        db.DanhMucNguonLeads.Add(new DanhMucNguonLead { TenNguon = t, DangSuDung = true });
        await db.SaveChangesAsync(ct);
    }

    public async Task DoiTrangThaiNguonAsync(UserScope u, string ten, bool dangSuDung, CancellationToken ct = default)
    {
        if (!u.LaBGD) throw new KhongCoQuyenException();
        var n = await db.DanhMucNguonLeads.FindAsync([ten], ct) ?? throw new KhongTimThayException();
        n.DangSuDung = dangSuDung;
        await db.SaveChangesAsync(ct);
    }
}
