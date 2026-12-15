using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Prediction;
using TIW.Crm.Business.Services;
using TIW.Crm.Data;

namespace TIW.Crm.Business;

public static class DependencyInjection
{
    /// <summary>Đăng ký tầng xử lý nghiệp vụ (Business Logic Layer) - nguyên lý Dependency Inversion qua DI của ASP.NET Core.</summary>
    public static IServiceCollection AddCrmBusiness(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<DuDoanOptions>(config.GetSection("DuDoan"));
        services.Configure<NghiepVuOptions>(config.GetSection("NghiepVu"));
        services.AddMemoryCache();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IIdGenerator, SqlSequenceIdGenerator>();
        services.AddHttpClient<IPredictionClient, PredictionClient>((sp, http) =>
        {
            var o = sp.GetRequiredService<IOptions<DuDoanOptions>>().Value;
            http.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(o.TimeoutGiay);
        });
        services.AddScoped<AuthService>();
        services.AddScoped<ScoringService>();
        services.AddScoped<LeadService>();
        services.AddScoped<ConversionService>();
        services.AddScoped<DaoTaoService>();
        services.AddScoped<YeuCauService>();
        services.AddScoped<TriAnService>();
        services.AddScoped<NguoiDungService>();
        services.AddScoped<DanhMucService>();
        services.AddScoped<ReportService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<ThongBaoService>();
        services.AddScoped<PhanTichService>();
        return services;
    }
}
