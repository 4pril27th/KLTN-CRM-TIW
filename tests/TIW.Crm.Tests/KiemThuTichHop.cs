using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using TIW.Crm.Business;
using TIW.Crm.Business.Prediction;
using Xunit;

namespace TIW.Crm.Tests;

/// <summary>Kiểm thử tích hợp giữa ứng dụng CRM và dịch vụ dự đoán (Bảng 3.48: IT_01 - IT_03).</summary>
public class KiemThuTichHop
{
    private static PredictionClient Client(HttpMessageHandler h) =>
        new(new HttpClient(h) { BaseAddress = new Uri("http://duDoan.test/"), Timeout = TimeSpan.FromSeconds(3) },
            new MemoryCache(new MemoryCacheOptions()), NullLogger<PredictionClient>.Instance);

    private static LeadFeatureDto Mau() => new()
    {
        MaLead = "LD00001", NguonLead = "Giới thiệu", KenhTiepCan = "Zalo", DaTungLaKhachHang = 1, KhachHangQuayLai = "Có", BandDiemHienTai = 5.5, MucTieuBandDiem = 6.5,
        DaLamTestDauVao = 1, DoiTuong = "Sinh viên", Tuoi = 21, SoNgayDenHanThi = 110, SoLanTuongTac = 6, SoNgayTuLanTuongTacGanNhat = 1,
        SoNgayTuLanLienLacDuocGanNhat = 1, SoLanKhongNgheMayLienTiep = 0, SoNgayTuKhiTaoLead = 12,
    };

    [Fact(DisplayName = "IT_01 Gửi đủ đặc trưng -> nhận xác suất hợp lệ 0-100, lưu DiemDuDoan kèm NgayDuDoan")]
    public async Task IT01_DuDoanThanhCong()
    {
        string? body = null;
        var client = Client(new HandlerGiaLap(async req =>
        {
            body = await req.Content!.ReadAsStringAsync();
            return HandlerGiaLap.Json(HttpStatusCode.OK, """{"PhienBanModel":"DTree-v2.1","NguongPhanLoai":0.3711,"KetQua":[{"MaLead":"LD00001","XacSuatChuyenDoi":57.52,"UuTien":true}]}""");
        }));
        var kq = await client.DuDoanAsync([Mau()]);
        Assert.Contains("\"leads\"", body);
        Assert.Contains("\"SoLanTuongTac\":6", body);
        var dong = System.Text.Json.JsonDocument.Parse(body!).RootElement.GetProperty("leads")[0];
        Assert.Equal("Có", dong.GetProperty("KhachHangQuayLai").GetString());   // chuỗi tiếng Việt được JSON mã hóa \u, dịch vụ đọc lại đúng
        Assert.Contains("\"SoLanKhongNgheMayLienTiep\":0", body);
        Assert.InRange(kq.KetQua[0].XacSuatChuyenDoi, 0, 100);
        Assert.Equal("DTree-v2.1", kq.PhienBanModel);

        // tầng nghiệp vụ lưu vào Lead.DiemDuDoan (thang 0-1, DECIMAL(4,2)) + NgayDuDoan
        using var mt = new MoiTruong();
        mt.TaoLead("LD00001", TrangThaiLead.DangTuVan, new DateTime(2005, 1, 1));
        var scoring = new TIW.Crm.Business.Services.ScoringService(mt.Db, client, mt.Clock,
            Microsoft.Extensions.Options.Options.Create(new DuDoanOptions()), NullLogger<TIW.Crm.Business.Services.ScoringService>.Instance);
        var lead = await mt.Db.Leads.Include(l => l.ChiTiet).SingleAsync(l => l.MaLead == "LD00001");
        var r = await scoring.ChamDiemAsync([lead], false);
        Assert.True(r.DichVuKhaDung);
        Assert.Equal(0.58m, lead.DiemDuDoan);
        Assert.Equal(MoiTruong.Now, lead.NgayDuDoan);
        Assert.Equal("DTree-v2.1", lead.PhienBanModel);
    }

    [Fact(DisplayName = "IT_02 Thiếu đặc trưng bắt buộc -> API trả mã lỗi, hệ thống báo lỗi dữ liệu")]
    public async Task IT02_ThieuTruongBatBuoc()
    {
        var client = Client(new HandlerGiaLap(_ => Task.FromResult(HandlerGiaLap.Json(HttpStatusCode.UnprocessableEntity,
            """{"detail":[{"type":"missing","loc":["body","leads",0,"NguonLead"],"msg":"Field required"}]}"""))));
        var ex = await Assert.ThrowsAsync<DuLieuDuDoanKhongHopLeException>(() => client.DuDoanAsync([Mau()]));
        Assert.Contains("NguonLead", ex.Message);
    }

    [Fact(DisplayName = "IT_03 Dịch vụ không phản hồi (timeout) -> xử lý graceful, vẫn lưu đặc trưng, báo điểm chưa khả dụng")]
    public async Task IT03_Timeout()
    {
        var client = Client(new HandlerGiaLap(_ => throw new TaskCanceledException("timeout")));
        await Assert.ThrowsAsync<DichVuDuDoanKhongKhaDungException>(() => client.DuDoanAsync([Mau()]));
        Assert.False(await client.KiemTraAsync());

        using var mt = new MoiTruong(duDoanKhaDung: false);
        mt.TaoLead("LD00002", TrangThaiLead.DangTuVan, null);
        var lead = await mt.Db.Leads.Include(l => l.ChiTiet).SingleAsync(l => l.MaLead == "LD00002");
        var r = await mt.Scoring.ChamDiemAsync([lead], false);
        Assert.False(r.DichVuKhaDung);
        Assert.Contains("chưa khả dụng", r.ThongBao);
        Assert.Null(lead.DiemDuDoan);
        mt.Db.ChangeTracker.Clear();
        Assert.Equal(MoiTruong.Now, (await mt.Db.ChiTietLeads.SingleAsync(c => c.MaLead == "LD00002")).NgayCapNhat);  // đặc trưng vẫn được tính lại
    }

    [Fact(DisplayName = "IT_live Gọi dịch vụ FastAPI thật nếu đang chạy tại 127.0.0.1:8000 (bỏ qua nếu không chạy)")]
    public async Task IT_DichVuThat()
    {
        var http = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:8000/"), Timeout = TimeSpan.FromSeconds(3) };
        var that = new PredictionClient(http, new MemoryCache(new MemoryCacheOptions()), NullLogger<PredictionClient>.Instance);
        if (!await that.KiemTraAsync()) return;   // dịch vụ chưa chạy: không kiểm được, không tính là lỗi
        var kq = await that.DuDoanAsync([Mau()]);
        Assert.Equal(71.01, kq.KetQua[0].XacSuatChuyenDoi, 1);   // khớp mô hình LogReg-v3.0 (predict_proba = 0,710)
        await Assert.ThrowsAsync<DuLieuDuDoanKhongHopLeException>(() => that.DuDoanAsync([new LeadFeatureDto { MaLead = "X" }]));
    }
}
