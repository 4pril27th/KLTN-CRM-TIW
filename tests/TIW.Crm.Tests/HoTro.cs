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
    public DaoTaoService DaoTao { get; }
    public ThongBaoService ThongBao { get; }
    public YeuCauService YeuCau { get; }
    public UserScope TuVan { get; } = new("ND002", "Nguyễn Thu Hà", VaiTroMa.TuVanVien, "CS01");
    public UserScope TuVan2 { get; } = new("ND003", "Trần Quang Vinh", VaiTroMa.TuVanVien, "CS01");
    public UserScope QuanLy { get; } = new("ND001", "Lê Hồng Vân", VaiTroMa.QuanLyCoSo, "CS01");
    public UserScope Cskh { get; } = new("ND007", "Phạm Minh Khoa", VaiTroMa.Cskh, "CS01");
    public UserScope Cskh2 { get; } = new("ND008", "Đỗ Mai Linh", VaiTroMa.Cskh, "CS01");
    public UserScope BanGiamDoc { get; } = new("ND025", "Ngô Quốc Bảo", VaiTroMa.BanGiamDoc, "CS00");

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
        ThongBao = new ThongBaoService(Db, ids, Clock);
        DaoTao = new DaoTaoService(Db, ids, Clock, nv);
        Leads = new LeadService(Db, ids, Clock, Scoring, ThongBao, nv, du);
        Conversion = new ConversionService(Db, ids, Clock, Leads, Scoring, DaoTao, ThongBao);
        YeuCau = new YeuCauService(Db, ids, Clock, DaoTao, ThongBao, nv);
        NapDuLieu();
    }

    private void NapDuLieu()
    {
        Db.CoSos.Add(new CoSo { MaCoSo = "CS01", TenCoSo = "Nguyễn Văn Cừ", DiaChi = "Hà Nội" });
        Db.VaiTros.AddRange(new VaiTro { MaVaiTro = "TVV", TenVaiTro = "Tư vấn viên" }, new VaiTro { MaVaiTro = "QLCS", TenVaiTro = "Quản lý cơ sở" },
            new VaiTro { MaVaiTro = "CSKH", TenVaiTro = "Nhân viên CSKH" });
        NguoiDung Nd(string ma, string ten, string tk, string vaiTro, int i) => new()
        {
            MaNguoiDung = ma, HoTen = ten, GioiTinh = "Nữ", TaiKhoan = tk, MatKhau = "x", CCCD = "00119000000" + i, SDT = "090000000" + i, DiaChi = "HN",
            MaVaiTro = vaiTro, MaCoSo = "CS01", TrangThai = TrangThaiNguoiDung.HoatDong,
        };
        Db.NguoiDungs.AddRange(Nd("ND001", "Lê Hồng Vân", "hongvan", "QLCS", 0), Nd("ND002", "Nguyễn Thu Hà", "thuha", "TVV", 1),
            Nd("ND003", "Trần Quang Vinh", "quangvinh", "TVV", 2), Nd("ND007", "Phạm Minh Khoa", "minhkhoa", "CSKH", 3), Nd("ND008", "Đỗ Mai Linh", "mailinh", "CSKH", 4));
        Db.KhoaHocs.Add(new KhoaHoc { MaKhoaHoc = "KHOA03", TenKhoaHoc = "IELTS Intermediate", DonGia = 8900000 });
        Db.LopHocs.Add(new LopHoc { MaLopHoc = "LH9001", MaKhoaHoc = "KHOA03", MaCoSo = "CS01", NgayBatDau = Now.Date.AddDays(10), NgayKetThucDuKien = Now.Date.AddDays(10).AddDays(84), SiSoToiDa = 20, CaHoc = "18:00-20:00", NgayTrongTuan = "T2-T4-T6" });
        // lớp đã kín chỗ cùng khóa (gợi ý lớp khác, chặn ghi danh)
        Db.LopHocs.Add(new LopHoc { MaLopHoc = "LH9002", MaKhoaHoc = "KHOA03", MaCoSo = "CS01", NgayBatDau = Now.Date.AddDays(12), NgayKetThucDuKien = Now.Date.AddDays(12).AddDays(84), SiSo = 2, SiSoToiDa = 2, CaHoc = "18:00-20:00", NgayTrongTuan = "T3-T5-T7" });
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
