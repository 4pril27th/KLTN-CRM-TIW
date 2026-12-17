using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Rules;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>UC_14 Quản lý yêu cầu hỗ trợ (Hình 3.28).</summary>
[Authorize(Roles = VaiTroMa.Cskh + "," + VaiTroMa.QuanLy)]
public class YeuCauController(YeuCauService yeuCau) : CrmController
{
    /// <param name="tt">Lọc theo trạng thái: mo (chưa giải quyết) | quahan | một trạng thái cụ thể.</param>
    public async Task<IActionResult> Index(string? q, BoLoc loc, string? tt, int? thang, int? nam)
    {
        var ky = ChonKy(loc.Tu, loc.Den, thang, nam);
        ViewBag.Q = q; ViewBag.Tt = tt;
        // CSKH chỉ thấy yêu cầu của mình nên không lọc theo người xử lý; QLCS/BGD lọc được và QLCS điều chuyển được
        await NapBoLocAsync(loc, VaiTroMa.Cskh);
        ViewBag.ChiSo = await yeuCau.ChiSoAsync(U, ky, loc);
        ViewBag.NhanVienNhan = U.LaQLCS ? await yeuCau.NhanVienCskhAsync(U, true) : [];
        var ds = await yeuCau.DanhSachAsync(U, q, null, ky, loc);
        ds = tt switch
        {
            null or "" => ds,
            "mo" => ds.Where(y => y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet).ToList(),
            "quahan" => ds.Where(y => y.QuaHan).ToList(),
            _ => ds.Where(y => y.TrangThai == tt).ToList(),
        };
        return View(ds);
    }

    public async Task<IActionResult> ChiTiet(string id)
    {
        var y = await yeuCau.LayAsync(U, id);
        ViewBag.NhanVienNhan = U.LaQLCS && y.TrangThai != TrangThaiYeuCau.DaGiaiQuyet
            ? (await yeuCau.NhanVienCskhAsync(U, true)).Where(n => n.MaNguoiDung != y.MaNguoiDung).ToList()
            : [];
        return View(y);
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Tao(string? maKhachHang, string? noiDung)
    {
        var ma = await yeuCau.TaoAsync(U, maKhachHang?.Split(' ')[0], noiDung);
        ThongBao($"Đã ghi nhận yêu cầu {ma} (trạng thái Mới), yêu cầu do bạn phụ trách xử lý.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> BatDauXuLy(string id)
    {
        await yeuCau.XuLyAsync(U, id, TrangThaiYeuCau.DangXuLy, null);
        ThongBao($"Đã chuyển yêu cầu {id} sang Đang xử lý.");
        return QuayLai(Url.Action(nameof(Index))!);
    }

    /// <summary>UC_15 - Quản lý cơ sở điều chuyển việc xử lý yêu cầu sang nhân viên CSKH khác.</summary>
    [HttpPost, Authorize(Roles = VaiTroMa.QuanLyCoSo)]
    public async Task<IActionResult> DieuChuyen(List<string> maYeuCaus, string? maNhanVien)
    {
        var n = await yeuCau.DieuChuyenAsync(U, maYeuCaus, maNhanVien);
        ThongBao($"Đã điều chuyển {n} yêu cầu. Nhân viên cũ và nhân viên mới đều đã nhận được thông báo.");
        return QuayLai(Url.Action(nameof(Index))!);
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> XuLy(string id, string trangThaiMoi, string? noiDung)
    {
        await yeuCau.XuLyAsync(U, id, trangThaiMoi, noiDung);
        ThongBao(trangThaiMoi == TrangThaiYeuCau.DaGiaiQuyet ? $"Đã đóng yêu cầu {id} (Đã giải quyết)." : $"Đã cập nhật tiến độ yêu cầu {id}.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Huy(string id)
    {
        await yeuCau.HuyAsync(U, id);
        ThongBao($"Đã hủy yêu cầu {id} tạo nhầm.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>UC_06 Quản lý chương trình tri ân (BGD/QLCS) và thực hiện tri ân (CSKH, Hình 3.32).
/// Tư vấn viên và CSKH chỉ xem danh mục chương trình tri ân (để giới thiệu, áp dụng ưu đãi cho khách hàng).</summary>
[Authorize(Roles = VaiTroMa.Cskh + "," + VaiTroMa.QuanLy + "," + VaiTroMa.TuVanVien)]
public class TriAnController(TriAnService triAn) : CrmController
{
    [Authorize(Roles = VaiTroMa.Cskh + "," + VaiTroMa.QuanLy)]
    public async Task<IActionResult> Index(string? hd, BoLoc loc)
    {
        ViewBag.Hd = hd;
        await NapBoLocAsync(loc, VaiTroMa.Cskh);
        ViewBag.ChiSo = await triAn.ChiSoAsync(U);
        ViewBag.ChuongTrinh = await triAn.ChuongTrinhAsync();
        ViewBag.CanTriAn = await triAn.CanTriAnSapToiAsync(U, 12);
        return View(await triAn.LichSuAsync(U, hd, null, 100, loc));
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> GhiNhan(string? maKhachHang, string? maHoatDong, DateTime? ngayThucHien, string? noiDung)
    {
        var ma = await triAn.GhiNhanAsync(U, maKhachHang?.Split(' ')[0], maHoatDong, ngayThucHien, noiDung);
        ThongBao($"Đã ghi nhận hoạt động tri ân {ma}.");
        return QuayLai(Url.Action(nameof(Index))!);
    }

    public async Task<IActionResult> ChuongTrinh(string? sua)
    {
        ViewBag.Sua = sua;
        return View(await triAn.ChuongTrinhAsync());
    }

    [HttpPost, Authorize(Roles = VaiTroMa.QuanLy)]
    public async Task<IActionResult> LuuChuongTrinh(string? ma, HoatDongTriAnInput input)
    {
        var m = await triAn.LuuChuongTrinhAsync(U, string.IsNullOrEmpty(ma) ? null : ma, input);
        ThongBao($"Đã lưu chương trình tri ân {m}.");
        return RedirectToAction(nameof(ChuongTrinh));
    }
}

/// <summary>Báo cáo - thống kê (BC_01 - BC_06). BC_05 so sánh các cơ sở chỉ dành cho Ban Giám đốc.</summary>
[Authorize(Roles = VaiTroMa.QuanLy)]
public class BaoCaoController(ReportService reports, DanhMucService danhMuc) : CrmController
{
    public async Task<IActionResult> Index(string loai = "bc01", string? tu = null, string? den = null, int? thang = null, int? nam = null, string? coSo = null)
    {
        var ky = ChonKy(tu, den, thang, nam);
        ViewBag.Loai = loai; ViewBag.CoSo = coSo;
        ViewBag.DsCoSo = U.LaBGD ? await danhMuc.CoSoKinhDoanhAsync() : [];
        object model = loai switch
        {
            "bc02" => await reports.BaoCao02Async(U, ky, coSo),
            "bc03" => await reports.BaoCao03Async(U, ky, coSo),
            "bc04" => await reports.BaoCao04Async(U, ky, coSo),
            "bc05" => await reports.BaoCao05Async(U, ky),
            "bc06" => await reports.BaoCao06Async(U, ky, coSo),
            _ => await reports.BaoCao01Async(U, ky, coSo),
        };
        return View(model);
    }
}

/// <summary>UC_03 Quản lý người dùng (BGD toàn hệ thống, QLCS trong cơ sở).</summary>
[Authorize(Roles = VaiTroMa.QuanLy)]
public class NguoiDungController(NguoiDungService nguoiDung, DanhMucService danhMuc, LeadService leads, YeuCauService yeuCau) : CrmController
{
    public async Task<IActionResult> Index(string? q, string? vaiTro, BoLoc loc)
    {
        ViewBag.Q = q; ViewBag.VaiTro = vaiTro;
        await NapBoLocAsync(loc);
        if (U.LaBGD) ViewBag.LocCoSo = await danhMuc.CoSoAsync();   // nhân sự gồm cả Văn phòng Trung tâm
        return View(await nguoiDung.DanhSachAsync(U, q, vaiTro, loc.CoSoLoc(U)));
    }

    [HttpGet]
    public async Task<IActionResult> Tao()
    {
        await NapDanhMuc();
        return View(new NguoiDungInput { MaCoSo = U.MaCoSo, MaVaiTro = VaiTroMa.TuVanVien });
    }

    [HttpPost]
    public async Task<IActionResult> Tao(NguoiDungInput input)
    {
        try
        {
            var (ma, tk, mk) = await nguoiDung.TaoAsync(U, input);
            TempData["TaiKhoanMoi"] = $"{tk}|{mk}";
            ThongBao($"Đã tạo hồ sơ & tài khoản {ma}.");
            return RedirectToAction(nameof(Sua), new { id = ma });
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            await NapDanhMuc();
            return View(input);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Sua(string id)
    {
        var nd = await NapTrangSuaAsync(id);
        return View(new NguoiDungInput
        {
            HoTen = nd.HoTen, GioiTinh = nd.GioiTinh, NgaySinh = nd.NgaySinh, TaiKhoan = nd.TaiKhoan, CCCD = nd.CCCD, SDT = nd.SDT,
            DiaChi = nd.DiaChi, MaVaiTro = nd.MaVaiTro, MaCoSo = nd.MaCoSo,
        });
    }

    /// <summary>Sửa hồ sơ (kể cả tên tài khoản). Lỗi nhập liệu hiện tại từng ô, giữ nguyên dữ liệu đã nhập.</summary>
    [HttpPost]
    public async Task<IActionResult> Sua(string id, NguoiDungInput input)
    {
        try
        {
            await nguoiDung.CapNhatAsync(U, id, input);
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            await NapTrangSuaAsync(id);
            return View(input);
        }
        ThongBao("Đã cập nhật hồ sơ người dùng.");
        return RedirectToAction(nameof(Sua), new { id });
    }

    private async Task<TIW.Crm.Data.Entities.NguoiDung> NapTrangSuaAsync(string id)
    {
        var nd = await nguoiDung.LayAsync(U, id);
        ViewBag.NguoiDung = nd;
        ViewBag.SoLead = await nguoiDung.DemLeadDangXuLyAsync(id);
        ViewBag.TuVanKhac = (await leads.TuVanVienAsync(nd.MaCoSo)).Where(t => t.MaNguoiDung != id).ToList();
        ViewBag.SoYeuCau = await nguoiDung.DemYeuCauMoAsync(id);
        ViewBag.CskhKhac = (await yeuCau.NhanVienCskhAsync(U, true)).Where(n => n.MaCoSo == nd.MaCoSo && n.MaNguoiDung != id).ToList();
        await NapDanhMuc();
        return nd;
    }

    [HttpPost]
    public async Task<IActionResult> TrangThai(string id, string trangThai, string? chuyenLeadCho, string? chuyenYeuCauCho)
    {
        await nguoiDung.DoiTrangThaiAsync(U, id, trangThai, chuyenLeadCho, default, chuyenYeuCauCho);
        ThongBao($"Đã chuyển tài khoản sang trạng thái \"{trangThai}\".");
        return RedirectToAction(nameof(Sua), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DatLaiMatKhau(string id)
    {
        var mk = await nguoiDung.DatLaiMatKhauTamAsync(U, id);
        var nd = await nguoiDung.LayAsync(U, id);
        TempData["TaiKhoanMoi"] = $"{nd.TaiKhoan}|{mk}";
        ThongBao("Đã cấp mật khẩu tạm mới (người dùng phải đổi ở lần đăng nhập tiếp theo).");
        return RedirectToAction(nameof(Sua), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> GoiYTaiKhoan(string hoTen) => Json(await nguoiDung.GoiYTaiKhoanAsync(hoTen));

    private async Task NapDanhMuc()
    {
        ViewBag.DsCoSo = await danhMuc.CoSoAsync();
        ViewBag.DsVaiTro = NguoiDungService.VaiTroDuocGan(U);
    }
}

/// <summary>UC_04 Quản lý cơ sở + danh mục nguồn lead (Ban Giám đốc).</summary>
[Authorize(Roles = VaiTroMa.BanGiamDoc)]
public class DanhMucController(DanhMucService danhMuc) : CrmController
{
    public async Task<IActionResult> CoSo(string? sua)
    {
        ViewBag.Sua = sua;
        return View(await danhMuc.CoSoAsync());
    }

    [HttpPost]
    public async Task<IActionResult> LuuCoSo(string? ma, string? tenCoSo, string? diaChi)
    {
        var m = await danhMuc.LuuCoSoAsync(U, string.IsNullOrEmpty(ma) ? null : ma, tenCoSo, diaChi);
        ThongBao($"Đã lưu cơ sở {m}.");
        return RedirectToAction(nameof(CoSo));
    }

    public async Task<IActionResult> NguonLead() => View(await danhMuc.NguonLeadAsync());

    [HttpPost]
    public async Task<IActionResult> ThemNguon(string? tenNguon)
    {
        await danhMuc.ThemNguonLeadAsync(U, tenNguon);
        ThongBao($"Đã thêm nguồn lead \"{tenNguon?.Trim()}\". Tư vấn viên có thể chọn nguồn này khi tạo lead.");
        return RedirectToAction(nameof(NguonLead));
    }

    [HttpPost]
    public async Task<IActionResult> DoiTrangThaiNguon(string ten, bool dangSuDung)
    {
        await danhMuc.DoiTrangThaiNguonAsync(U, ten, dangSuDung);
        ThongBao(dangSuDung ? $"Đã bật lại nguồn \"{ten}\"." : $"Đã ngừng sử dụng nguồn \"{ten}\" cho lead mới.");
        return RedirectToAction(nameof(NguonLead));
    }
}

public class HomeController : CrmController
{
    [AllowAnonymous]
    public IActionResult Loi() => View("Loi");
}
