using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Options;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;

namespace TIW.Crm.Web.Infrastructure;

/// <summary>
/// Tác vụ nền chấm lại điểm dự đoán cho toàn bộ lead đang xử lý lúc 06:00 mỗi ngày (BC_03: "mỗi ngày lúc 06:00").
/// Khi ứng dụng khởi động sau mốc 06:00 mà điểm chưa được cập nhật, tác vụ chạy bù ngay.
/// </summary>
public sealed class ChamDiemHangNgayService(IServiceScopeFactory scopes, IOptions<DuDoanOptions> opt, ILogger<ChamDiemHangNgayService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!opt.Value.BatChamDiemHangNgay) return;
        await Task.Delay(TimeSpan.FromSeconds(5), stop);
        await ChayAsync(chiLeadDiemCu: true, stop);           // chạy bù khi khởi động
        while (!stop.IsCancellationRequested)
        {
            var now = DateTime.Now;
            var next = now.Date + opt.Value.GioCapNhat;
            if (next <= now) next = next.AddDays(1);
            await Task.Delay(next - now, stop);
            await ChayAsync(chiLeadDiemCu: false, stop);
        }
    }

    private async Task ChayAsync(bool chiLeadDiemCu, CancellationToken stop)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var kq = await scope.ServiceProvider.GetRequiredService<ScoringService>().ChamDiemToanBoAsync(chiLeadDiemCu, stop);
            if (!kq.DichVuKhaDung) log.LogWarning("Chấm điểm hằng ngày chưa thực hiện được: {ThongBao}", kq.ThongBao);
            else log.LogInformation("Chấm điểm hằng ngày: {So} lead", kq.SoLeadDaCham);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Lỗi khi chấm điểm hằng ngày");
        }
    }
}

/// <summary>Ghi nhật ký ứng dụng ra file logs/tiw-crm-yyyyMMdd.log (UAT_14: lỗi được ghi nhận vào nhật ký ứng dụng).</summary>
public sealed class FileLoggerProvider(string thuMuc) : ILoggerProvider
{
    private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();
    private readonly object _lock = new();

    public ILogger CreateLogger(string category) => _loggers.GetOrAdd(category, c => new FileLogger(c, this));

    internal void Ghi(string dong)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(thuMuc);
            File.AppendAllText(Path.Combine(thuMuc, $"tiw-crm-{DateTime.Now:yyyyMMdd}.log"), dong + Environment.NewLine, Encoding.UTF8);
        }
    }

    public void Dispose() { }

    private sealed class FileLogger(string category, FileLoggerProvider p) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Information && (level >= LogLevel.Warning || category.StartsWith("TIW"));
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? ex, Func<TState, Exception?, string> fmt)
        {
            if (!IsEnabled(level)) return;
            p.Ghi($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {category}: {fmt(state, ex)}{(ex != null ? Environment.NewLine + ex : "")}");
        }
    }
}
