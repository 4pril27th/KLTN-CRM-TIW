using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TIW.Crm.Business;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;
using TIW.Crm.Data.Seeding;
using TIW.Crm.Web.Infrastructure;

// Số thập phân trong form (band 5.5, học phí...) dùng dấu chấm; hiển thị tiếng Việt định dạng riêng trong Fmt
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
// Cấu hình riêng của từng máy (chuỗi kết nối SQL Express/LocalDB/Docker...): appsettings.Local.json do scripts/cai-dat.ps1 tạo,
// không đưa lên git. Biến môi trường (vd ConnectionStrings__CrmDb) vẫn được ưu tiên cao nhất.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false).AddEnvironmentVariables();
builder.Logging.AddProvider(new FileLoggerProvider(Path.Combine(builder.Environment.ContentRootPath, "logs")));

// Tầng dữ liệu: SQL Server qua Entity Framework Core (truy vấn tham số hóa -> hạn chế SQL Injection)
builder.Services.AddDbContext<CrmDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("CrmDb")));
// Tầng xử lý nghiệp vụ
builder.Services.AddCrmBusiness(builder.Configuration);

// Xác thực bằng cookie + phân quyền theo vai trò (RBAC)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/TaiKhoan/DangNhap";
    o.LogoutPath = "/TaiKhoan/DangXuat";
    o.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
    o.Cookie.Name = "TIW.Crm.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(10);
    o.SlidingExpiration = true;
    o.Events.OnValidatePrincipal = CrmClaims.KiemTraPhienAsync;
});
builder.Services.AddAuthorization(o => o.FallbackPolicy = o.DefaultPolicy);   // mặc định mọi trang đều yêu cầu đăng nhập
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());   // chống CSRF cho mọi POST
    o.Filters.Add<LoiNghiepVuFilter>();
    o.Filters.Add<BuocDoiMatKhauFilter>();
});
builder.Services.AddHostedService<ChamDiemHangNgayService>();
// Không mã hóa ký tự tiếng Việt thành &#x...; (Razor vẫn mã hóa < > & " để chống XSS)
builder.Services.AddSingleton(System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));

var app = builder.Build();

// Khởi tạo CSDL theo migration + nạp dữ liệu mô phỏng ở lần chạy đầu
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    db.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue("Seed:Enabled", true))
    {
        var hasher = new PasswordHasher<NguoiDung>();
        var mk = app.Configuration["Seed:MatKhauMacDinh"] ?? "Tiw@2026";
        await DbSeeder.SeedAsync(db, Path.Combine(app.Environment.ContentRootPath, "SeedData"), nd => hasher.HashPassword(nd, mk), log);
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Loi");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=TongQuan}/{action=Index}/{id?}");
app.Run();

public partial class Program;
