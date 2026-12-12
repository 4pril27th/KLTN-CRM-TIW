using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>UC_01 Đăng nhập (kèm lấy lại / đổi mật khẩu), UC_02 Đăng xuất.</summary>
public class TaiKhoanController(AuthService auth, ILogger<TaiKhoanController> log, IWebHostEnvironment env) : CrmController
{
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> DangNhap(string? returnUrl, string? moLai)
    {
        // moLai=1: trình khởi chạy (Mo-TIW-CRM.cmd) mở app -> bỏ phiên cũ còn sót trong trình duyệt, bắt đăng nhập lại
        if (!string.IsNullOrEmpty(moLai))
        {
            if (User.Identity?.IsAuthenticated == true) await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(DangNhap));
        }
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "TongQuan");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> DangNhap(string? taiKhoan, string? matKhau, string? returnUrl)
    {
        var kq = await auth.DangNhapAsync(taiKhoan, matKhau);
        if (!kq.ThanhCong)
        {
            ViewBag.Loi = kq.Loi;
            ViewBag.TaiKhoan = taiKhoan;
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, CrmClaims.TaoPrincipal(kq.NguoiDung!),
            new AuthenticationProperties { IsPersistent = false });   // cookie phiên: đóng trình duyệt là mất đăng nhập
        log.LogInformation("Người dùng {Ma} đăng nhập", kq.NguoiDung!.MaNguoiDung);
        if (kq.NguoiDung.BatBuocDoiMatKhau) return RedirectToAction(nameof(DoiMatKhau), new { batBuoc = true });
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "TongQuan");
    }

    [HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(DangNhap));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult QuenMatKhau() => View();

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> QuenMatKhau(string? sdt)
    {
        var (token, hoTen) = await auth.TaoTokenDatLaiAsync(sdt);
        // Cùng một thông báo dù SĐT có tồn tại hay không (tránh dò tài khoản)
        ViewBag.DaGui = true;
        if (token != null)
        {
            var link = Url.Action(nameof(DatLaiMatKhau), "TaiKhoan", new { token }, Request.Scheme);
            log.LogInformation("[Mô phỏng SMS] Gửi liên kết đặt lại mật khẩu cho {HoTen}: {Link}", hoTen, link);
            if (env.IsDevelopment()) ViewBag.LienKetMoPhong = link;
        }
        return View();
    }

    [AllowAnonymous, HttpGet]
    public IActionResult DatLaiMatKhau(string token)
    {
        ViewBag.Token = token;
        return View();
    }

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> DatLaiMatKhau(string token, string? matKhauMoi, string? xacNhanMatKhau)
    {
        try
        {
            await auth.DatLaiMatKhauAsync(token, matKhauMoi, xacNhanMatKhau);
            TempData["ok"] = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập bằng mật khẩu mới.";
            return RedirectToAction(nameof(DangNhap));
        }
        catch (NghiepVuException ex)
        {
            ViewBag.Token = token;
            ViewBag.Loi = ex.Message;
            return View();
        }
    }

    [HttpGet]
    public IActionResult DoiMatKhau(bool batBuoc = false)
    {
        ViewBag.BatBuoc = batBuoc || User.FindFirst(CrmClaims.DoiMatKhau)?.Value == "1";
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> DoiMatKhau(string? matKhauHienTai, string? matKhauMoi, string? xacNhanMatKhau)
    {
        try
        {
            await auth.DoiMatKhauAsync(U.MaNguoiDung, matKhauHienTai, matKhauMoi, xacNhanMatKhau);
            ThongBao("Đổi mật khẩu thành công.");
            return RedirectToAction("Index", "TongQuan");
        }
        catch (NghiepVuException ex)
        {
            ViewBag.Loi = ex.Message;
            ViewBag.BatBuoc = User.FindFirst(CrmClaims.DoiMatKhau)?.Value == "1";
            return View();
        }
    }

    [AllowAnonymous]
    public IActionResult KhongCoQuyen() => View("KhongCoQuyen");
}
