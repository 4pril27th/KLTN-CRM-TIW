using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Web.Infrastructure;

public static class CrmClaims
{
    public const string MaCoSo = "tiw:coso";
    public const string TenCoSo = "tiw:tencoso";
    public const string DoiMatKhau = "tiw:doimk";
    public const string KhoiDong = "tiw:khoidong";

    /// <summary>Mã của lần khởi động ứng dụng hiện tại. Phiên đăng nhập cấp trước lần khởi động này bị từ chối,
    /// nên mỗi lần mở lại app đều phải đăng nhập lại.</summary>
    public static readonly string LanKhoiDong = Guid.NewGuid().ToString("N");

    public static ClaimsPrincipal TaoPrincipal(NguoiDung nd) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, nd.MaNguoiDung),
        new Claim(ClaimTypes.Name, nd.HoTen),
        new Claim(ClaimTypes.Role, nd.MaVaiTro),
        new Claim(MaCoSo, nd.MaCoSo),
        new Claim(TenCoSo, nd.CoSo?.TenCoSo ?? nd.MaCoSo),
        new Claim(DoiMatKhau, nd.BatBuocDoiMatKhau ? "1" : "0"),
        new Claim(KhoiDong, LanKhoiDong),
    ], CookieAuthenticationDefaults.AuthenticationScheme));

    public static UserScope ToScope(this ClaimsPrincipal u) => new(
        u.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", u.FindFirstValue(ClaimTypes.Name) ?? "",
        u.FindFirstValue(ClaimTypes.Role) ?? "", u.FindFirstValue(MaCoSo) ?? "");

    /// <summary>
    /// Kiểm tra lại phiên mỗi request: tài khoản bị khóa, đổi vai trò/cơ sở hay đổi mật khẩu thì phiên cũ hết hiệu lực
    /// (UAT_32, UAT_33); phiên cấp trước lần khởi động app hiện tại cũng hết hiệu lực.
    /// Phiên phải buộc đổi mật khẩu được làm mới khi người dùng đã đổi xong.
    /// </summary>
    public static async Task KiemTraPhienAsync(CookieValidatePrincipalContext ctx)
    {
        var p = ctx.Principal;
        if (p?.Identity?.IsAuthenticated != true) return;
        var db = ctx.HttpContext.RequestServices.GetRequiredService<CrmDbContext>();
        var ma = p.FindFirstValue(ClaimTypes.NameIdentifier);
        var nd = await db.NguoiDungs.AsNoTracking().Include(n => n.CoSo).FirstOrDefaultAsync(n => n.MaNguoiDung == ma);
        if (p.FindFirstValue(KhoiDong) != LanKhoiDong || nd == null || nd.TrangThai != TrangThaiNguoiDung.HoatDong
            || nd.MaVaiTro != p.FindFirstValue(ClaimTypes.Role) || nd.MaCoSo != p.FindFirstValue(MaCoSo))
        {
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }
        var canDoi = nd.BatBuocDoiMatKhau ? "1" : "0";
        if (canDoi != p.FindFirstValue(DoiMatKhau) || nd.HoTen != p.FindFirstValue(ClaimTypes.Name))
        {
            ctx.ReplacePrincipal(TaoPrincipal(nd));
            ctx.ShouldRenew = true;
        }
    }
}

/// <summary>Controller cơ sở: người dùng hiện tại, thông báo flash, xử lý lỗi nghiệp vụ.</summary>
public abstract class CrmController : Controller
{
    protected UserScope U => User.ToScope();
    protected void ThongBao(string msg) => TempData["ok"] = msg;
    protected void Loi(string msg) => TempData["err"] = msg;
    protected void CanhBao(string msg) => TempData["warn"] = msg;

    protected void GhiLoi(NghiepVuException ex)
    {
        if (ex is LoiDuLieuException nhieu)
        {
            foreach (var (truong, thongBao) in nhieu.Loi) ModelState.AddModelError(truong, thongBao);
            ModelState.AddModelError("", ex.Message);
            return;
        }
        ModelState.AddModelError(ex.Truong ?? "", ex.Message);
        if (ex.Truong != null) ModelState.AddModelError("", ex.Message);
    }

    /// <summary>
    /// Kỳ theo khoảng ngày "từ ngày ... đến ngày ..." (tham số tu/den, cả hai ngày đều tính). Thiếu "từ ngày" thì lấy đầu tháng của ngày cuối,
    /// thiếu "đến ngày" thì lấy hôm nay; không chọn gì thì là tháng hiện tại. Vẫn nhận thang/nam của đường dẫn cũ.
    /// </summary>
    protected KyBaoCao ChonKy(string? tu, string? den, int? thang = null, int? nam = null)
    {
        var now = HttpContext.RequestServices.GetRequiredService<IClock>().Now.Date;
        var a = NgayLoc.Doc(tu);
        var b = NgayLoc.Doc(den);
        KyBaoCao ky;
        if (a != null || b != null)
        {
            var cuoi = b ?? (a > now ? a.Value : now);
            ky = KyBaoCao.TuNgay(a ?? new DateTime(cuoi.Year, cuoi.Month, 1), cuoi);
        }
        else ky = new KyBaoCao(thang ?? now.Month, nam ?? now.Year);
        ViewBag.Ky = ky;
        return ky;
    }

    /// <summary>Nạp dữ liệu cho bộ lọc chung (_BoLocChung): danh sách cơ sở (chỉ Ban Giám đốc) và nhân viên theo vai trò của danh sách.</summary>
    protected async Task NapBoLocAsync(BoLoc loc, params string[] vaiTro)
    {
        var danhMuc = HttpContext.RequestServices.GetRequiredService<DanhMucService>();
        var u = U;
        ViewBag.BoLoc = loc;
        ViewBag.LocCoSo = u.LaBGD ? await danhMuc.CoSoKinhDoanhAsync() : new List<TIW.Crm.Data.Entities.CoSo>();
        ViewBag.LocNhanVien = vaiTro.Length > 0 && u.LaQuanLy
            ? await danhMuc.NhanVienLocAsync(u, loc.CoSoLoc(u), vaiTro) : new List<TIW.Crm.Data.Entities.NguoiDung>();
    }

    protected IActionResult QuayLai(string fallback)
    {
        var r = Request.Headers.Referer.ToString();
        return Redirect(!string.IsNullOrEmpty(r) && Url.IsLocalUrl(new Uri(r).PathAndQuery) ? new Uri(r).PathAndQuery : fallback);
    }
}

/// <summary>Chuyển ngoại lệ nghiệp vụ thành phản hồi thân thiện: 403 / 404 / thông báo lỗi rồi quay lại trang trước.</summary>
public sealed class LoiNghiepVuFilter : IExceptionFilter
{
    public void OnException(ExceptionContext ctx)
    {
        switch (ctx.Exception)
        {
            case KhongCoQuyenException ex:
                ctx.Result = new ViewResult { ViewName = "KhongCoQuyen", StatusCode = 403, ViewData = NewViewData(ctx, ex.Message) };
                ctx.ExceptionHandled = true;
                break;
            case KhongTimThayException ex:
                ctx.Result = new ViewResult { ViewName = "KhongTimThay", StatusCode = 404, ViewData = NewViewData(ctx, ex.Message) };
                ctx.ExceptionHandled = true;
                break;
            case NghiepVuException ex when HttpMethods.IsPost(ctx.HttpContext.Request.Method):
                var tempData = ctx.HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionaryFactory>().GetTempData(ctx.HttpContext);
                tempData["err"] = ex.Message;
                var r = ctx.HttpContext.Request.Headers.Referer.ToString();
                ctx.Result = new RedirectResult(string.IsNullOrEmpty(r) ? "/" : new Uri(r).PathAndQuery);
                ctx.ExceptionHandled = true;
                break;
        }
    }

    private static Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary NewViewData(ExceptionContext ctx, string msg) =>
        new(new Microsoft.AspNetCore.Mvc.ModelBinding.EmptyModelMetadataProvider(), ctx.ModelState) { ["ThongDiep"] = msg };
}

/// <summary>Buộc đổi mật khẩu ở lần đăng nhập đầu tiên (UC_01 luồng phụ 2, UC_03).</summary>
public sealed class BuocDoiMatKhauFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext ctx)
    {
        var u = ctx.HttpContext.User;
        if (u.Identity?.IsAuthenticated != true || u.FindFirstValue(CrmClaims.DoiMatKhau) != "1") return;
        var ctrl = ctx.RouteData.Values["controller"]?.ToString();
        if (ctrl == "TaiKhoan") return;
        ctx.Result = new RedirectToActionResult("DoiMatKhau", "TaiKhoan", new { batBuoc = true });
    }

    public void OnActionExecuted(ActionExecutedContext ctx) { }
}
