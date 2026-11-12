using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TIW.Crm.Business;
using TIW.Crm.Business.Prediction;
using TIW.Crm.Business.Services;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Tests;

public sealed class DongHoCoDinh(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

/// <summary>Sinh mã tuần tự trong bộ nhớ (thay SEQUENCE của SQL Server khi kiểm thử).</summary>
public sealed class IdGiaLap : IIdGenerator
{
    private readonly Dictionary<string, int> _dem = new();
    public Task<string> TaoMaAsync(LoaiMa loai, CancellationToken ct = default)
    {
        _dem[loai.TenSequence] = _dem.GetValueOrDefault(loai.TenSequence, 900) + 1;
        return Task.FromResult(loai.Format(_dem[loai.TenSequence]));
    }
}

/// <summary>Bản giả lập dịch vụ dự đoán (đa hình: cùng giao diện IPredictionClient - Bảng 2.4).</summary>
public sealed class DuDoanGiaLap(double xacSuat = 55, bool khaDung = true) : IPredictionClient
{
    public int SoLanGoi { get; private set; }
    public Task<PhanHoiDuDoan> DuDoanAsync(IReadOnlyList<LeadFeatureDto> leads, CancellationToken ct = default)
    {
        SoLanGoi++;
        if (!khaDung) throw new DichVuDuDoanKhongKhaDungException("giả lập mất kết nối");
        return Task.FromResult(new PhanHoiDuDoan("Test-v0", 0.5, leads.Select(l => new KetQuaDuDoan(l.MaLead, xacSuat, xacSuat >= 50)).ToList()));
    }
    public Task<GiaiThichDuDoan?> GiaiThichAsync(LeadFeatureDto lead, CancellationToken ct = default) => Task.FromResult<GiaiThichDuDoan?>(null);
    public Task<ThongTinMoHinh?> ThongTinMoHinhAsync(CancellationToken ct = default) => Task.FromResult<ThongTinMoHinh?>(null);
    public Task<bool> KiemTraAsync(CancellationToken ct = default) => Task.FromResult(khaDung);
}

public sealed class HandlerGiaLap(Func<HttpRequestMessage, Task<HttpResponseMessage>> xuLy) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => xuLy(request);
    public static HttpResponseMessage Json(HttpStatusCode code, string json) =>
        new(code) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
}

/// <summary>Dựng môi trường nghiệp vụ trên CSDL trong bộ nhớ với dữ liệu tối thiểu.</summary>
public sealed class MoiTruong : IDisposable
{
    public static readonly DateTime Now = new(2026, 11, 12, 10, 0, 0);
    public CrmDbContext Db { get; }
    public DongHoCoDinh Clock { get; } = new(Now);
    public DuDoanGiaLap DuDoan { get; }
    public ScoringService Scoring { get; }
    public LeadService Leads { get; }
    public ConversionService Conversion { get; }
    public UserScope TuVan { get; } = new("ND002", "Nguyễn Thu Hà", VaiTroMa.TuVanVien, "CS01");

    public MoiTruong(bool duDoanKhaDung = true)
    {
        var opts = new DbContextOptionsBuilder<CrmDbContext>()
            .UseInMemoryDatabase("tiw-" + Guid.NewGuid())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        Db = new CrmDbContext(opts);
        DuDoan = new DuDoanGiaLap(khaDung: duDoanKhaDung);
        var du = Options.Create(new DuDoanOptions());
        var nv = Options.Create(new NghiepVuOptions());
        Scoring = new ScoringService(Db, DuDoan, Clock, du, NullLogger<ScoringService>.Instance);
        var ids = new IdGiaLap();
        Leads = new LeadService(Db, ids, Clock, Scoring, nv, du);
        Conversion = new ConversionService(Db, ids, Clock, Leads, Scoring);
        NapDuLieu();
    }

    private void NapDuLieu()
    {
        Db.CoSos.Add(new CoSo { MaCoSo = "CS01", TenCoSo = "Nguyễn Văn Cừ", DiaChi = "Hà Nội" });
        Db.VaiTros.Add(new VaiTro { MaVaiTro = "TVV", TenVaiTro = "Tư vấn viên" });
        Db.NguoiDungs.Add(new NguoiDung { MaNguoiDung = "ND002", HoTen = "Nguyễn Thu Hà", GioiTinh = "Nữ", TaiKhoan = "thuha", MatKhau = "x", CCCD = "001190000001",
            SDT = "0900000001", DiaChi = "HN", MaVaiTro = "TVV", MaCoSo = "CS01", TrangThai = TrangThaiNguoiDung.HoatDong });
        Db.KhoaHocs.Add(new KhoaHoc { MaKhoaHoc = "KHOA03", TenKhoaHoc = "IELTS Intermediate", DonGia = 8900000 });
        Db.LopHocs.Add(new LopHoc { MaLopHoc = "LH9001", MaKhoaHoc = "KHOA03", MaCoSo = "CS01", NgayBatDau = Now.Date.AddDays(10), SiSoToiDa = 20, CaHoc = "18:00-20:00", NgayTrongTuan = "T2-T4-T6" });
        Db.DanhMucNguonLeads.Add(new DanhMucNguonLead { TenNguon = "Fanpage", DangSuDung = true });
        Db.SaveChanges();
    }

    public Lead TaoLead(string ma, string trangThai, DateTime? ngaySinh, string? maKhachHang = null)
    {
        var lead = new Lead
        {
            MaLead = ma, HoTen = "Phụ huynh " + ma, GioiTinh = "Nữ", SDT = "09" + ma[^5..].PadLeft(8, '1'), HoTenHocVien = "Học viên " + ma,
            NgaySinhHocVien = ngaySinh, TrangThai = trangThai, MaNguoiDung = "ND002", MaCoSo = "CS01", MaKhachHang = maKhachHang, NgayTao = Now.AddDays(-10),
            ChiTiet = new ChiTietLead { MaLead = ma, NguonLead = "Fanpage", DoiTuong = "Học sinh", NgayCapNhat = Now.AddDays(-10) },
        };
        Db.Leads.Add(lead);
        Db.SaveChanges();
        Db.ChangeTracker.Clear();
        return lead;
    }

    public void Dispose() => Db.Dispose();
}
