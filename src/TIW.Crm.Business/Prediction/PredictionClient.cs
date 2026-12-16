using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Prediction;

/// <summary>Bản ghi đặc trưng gửi sang dịch vụ dự đoán (15 đặc trưng gốc - Bảng 3.45).</summary>
public sealed class LeadFeatureDto
{
    public string MaLead { get; set; } = "";
    public string NguonLead { get; set; } = "";
    public string? KenhTiepCan { get; set; }
    public int DaTungLaKhachHang { get; set; }
    /// <summary>"Có" / "Không" (mã hóa thứ bậc OrdinalEncoder ở dịch vụ dự đoán).</summary>
    public string KhachHangQuayLai { get; set; } = "Không";
    public double? BandDiemHienTai { get; set; }
    public double? MucTieuBandDiem { get; set; }
    public int DaLamTestDauVao { get; set; }
    public string DoiTuong { get; set; } = "";
    public double? Tuoi { get; set; }
    public double? SoNgayDenHanThi { get; set; }
    public int SoLanTuongTac { get; set; }
    public double? SoNgayTuLanTuongTacGanNhat { get; set; }
    public int SoNgayTuLanLienLacDuocGanNhat { get; set; }
    public int SoLanKhongNgheMayLienTiep { get; set; }
    public int SoNgayTuKhiTaoLead { get; set; }

    public static LeadFeatureDto Tu(ChiTietLead c, string? ma = null) => new()
    {
        MaLead = ma ?? c.MaLead,
        NguonLead = c.NguonLead,
        KenhTiepCan = c.KenhTiepCan,
        DaTungLaKhachHang = c.DaTungLaKhachHang ? 1 : 0,
        KhachHangQuayLai = c.KhachHangQuayLai ? "Có" : "Không",
        BandDiemHienTai = (double?)c.BandDiemHienTai,
        MucTieuBandDiem = (double?)c.MucTieuBandDiem,
        DaLamTestDauVao = c.DaLamTestDauVao ? 1 : 0,
        DoiTuong = c.DoiTuong,
        Tuoi = c.Tuoi,
        SoNgayDenHanThi = c.SoNgayDenHanThi,
        SoLanTuongTac = c.SoLanTuongTac,
        SoNgayTuLanTuongTacGanNhat = c.SoNgayTuLanTuongTacGanNhat,
        SoNgayTuLanLienLacDuocGanNhat = c.SoNgayTuLanLienLacDuocGanNhat,
        SoLanKhongNgheMayLienTiep = c.SoLanKhongNgheMayLienTiep,
        SoNgayTuKhiTaoLead = c.SoNgayTuKhiTaoLead,
    };
}

public sealed record KetQuaDuDoan(string MaLead, double XacSuatChuyenDoi, bool UuTien);
public sealed record PhanHoiDuDoan(string PhienBanModel, double NguongPhanLoai, List<KetQuaDuDoan> KetQua);
public sealed record DongGopDacTrung([property: JsonPropertyName("dac_trung")] string DacTrung, [property: JsonPropertyName("ten")] string Ten, [property: JsonPropertyName("dong_gop")] double DongGop);
/// <summary>Đóng góp từng đặc trưng vào điểm của một lead, DonVi "điểm %": theo hệ số (Logistic Regression, so với lead trung bình của tập huấn luyện)
/// hoặc theo đường đi trên cây (Decision Tree / Random Forest). PhuongPhap: "he_so_tuyen_tinh" / "duong_di_cay".</summary>
public sealed record GiaiThichDuDoan([property: JsonPropertyName("ho_tro")] bool HoTro, [property: JsonPropertyName("dong_gop")] List<DongGopDacTrung> DongGop,
    [property: JsonPropertyName("don_vi")] string? DonVi = null, [property: JsonPropertyName("goc")] double? Goc = null,
    [property: JsonPropertyName("phuong_phap")] string? PhuongPhap = null);
public sealed record MucQuanTrong([property: JsonPropertyName("dac_trung")] string DacTrung, [property: JsonPropertyName("ten")] string Ten, [property: JsonPropertyName("gia_tri")] double GiaTri);

public sealed class ThongTinMoHinh
{
    [JsonPropertyName("phien_ban")] public string PhienBan { get; set; } = "";
    [JsonPropertyName("mo_hinh")] public string MoHinh { get; set; } = "";
    [JsonPropertyName("nguong_phan_loai")] public double NguongPhanLoai { get; set; }
    [JsonPropertyName("thoi_diem_huan_luyen")] public string? ThoiDiemHuanLuyen { get; set; }
    [JsonPropertyName("permutation_importance")] public List<MucQuanTrong> MucQuanTrong { get; set; } = [];
    [JsonPropertyName("hieu_suat_mo_hinh_chon_kiem_tra")] public Dictionary<string, Dictionary<string, double>>? HieuSuatKiemTra { get; set; }
    [JsonPropertyName("ghi_chu")] public string? GhiChu { get; set; }
}

/// <summary>Dịch vụ dự đoán không phản hồi / quá thời gian (IT_03, UAT_14).</summary>
public class DichVuDuDoanKhongKhaDungException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Dịch vụ dự đoán từ chối dữ liệu đầu vào - thiếu trường bắt buộc / sai định dạng (IT_02).</summary>
public class DuLieuDuDoanKhongHopLeException(string message) : Exception(message);

public interface IPredictionClient
{
    Task<PhanHoiDuDoan> DuDoanAsync(IReadOnlyList<LeadFeatureDto> leads, CancellationToken ct = default);
    Task<GiaiThichDuDoan?> GiaiThichAsync(LeadFeatureDto lead, CancellationToken ct = default);
    Task<ThongTinMoHinh?> ThongTinMoHinhAsync(CancellationToken ct = default);
    Task<bool> KiemTraAsync(CancellationToken ct = default);
}

/// <summary>Client RESTful gọi dịch vụ FastAPI (tầng xử lý nghiệp vụ đóng vai trò client - mục 2.2.6).</summary>
public sealed class PredictionClient(HttpClient http, IMemoryCache cache, ILogger<PredictionClient> log) : IPredictionClient
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null };

    public async Task<PhanHoiDuDoan> DuDoanAsync(IReadOnlyList<LeadFeatureDto> leads, CancellationToken ct = default)
    {
        if (leads.Count == 0) return new PhanHoiDuDoan("", 0, []);
        var res = await Gui(() => http.PostAsJsonAsync("predict", new { leads }, Json, ct));
        if (res.StatusCode == HttpStatusCode.UnprocessableEntity || res.StatusCode == HttpStatusCode.BadRequest)
        {
            var body = await res.Content.ReadAsStringAsync(ct);
            log.LogWarning("Dịch vụ dự đoán từ chối dữ liệu: {Body}", body);
            throw new DuLieuDuDoanKhongHopLeException("Dữ liệu đặc trưng của lead chưa hợp lệ (thiếu trường bắt buộc hoặc sai định dạng): " + TomTatLoi(body));
        }
        if (!res.IsSuccessStatusCode)
            throw new DichVuDuDoanKhongKhaDungException($"Dịch vụ dự đoán trả về lỗi HTTP {(int)res.StatusCode}.");
        return (await res.Content.ReadFromJsonAsync<PhanHoiDuDoan>(Json, ct))!;
    }

    public async Task<GiaiThichDuDoan?> GiaiThichAsync(LeadFeatureDto lead, CancellationToken ct = default)
    {
        var res = await Gui(() => http.PostAsJsonAsync("explain", lead, Json, ct));
        return res.IsSuccessStatusCode ? await res.Content.ReadFromJsonAsync<GiaiThichDuDoan>(cancellationToken: ct) : null;
    }

    public async Task<ThongTinMoHinh?> ThongTinMoHinhAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue("model-info", out ThongTinMoHinh? info)) return info;
        try
        {
            var res = await Gui(() => http.GetAsync("model-info", ct));
            if (!res.IsSuccessStatusCode) return null;
            info = await res.Content.ReadFromJsonAsync<ThongTinMoHinh>(cancellationToken: ct);
            cache.Set("model-info", info, TimeSpan.FromMinutes(10));
            return info;
        }
        catch (DichVuDuDoanKhongKhaDungException)
        {
            return null;
        }
    }

    public async Task<bool> KiemTraAsync(CancellationToken ct = default)
    {
        try
        {
            var res = await Gui(() => http.GetAsync("health", ct));
            return res.IsSuccessStatusCode;
        }
        catch (DichVuDuDoanKhongKhaDungException)
        {
            return false;
        }
    }

    private async Task<HttpResponseMessage> Gui(Func<Task<HttpResponseMessage>> goi)
    {
        try
        {
            return await goi();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or TimeoutException)
        {
            log.LogError(ex, "Không gọi được dịch vụ dự đoán tại {BaseAddress}", http.BaseAddress);
            throw new DichVuDuDoanKhongKhaDungException("Dịch vụ dự đoán tạm thời không phản hồi.", ex);
        }
    }

    private static string TomTatLoi(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.Array)
                return string.Join("; ", d.EnumerateArray().Take(3).Select(e =>
                    $"{string.Join('.', e.GetProperty("loc").EnumerateArray().Select(x => x.ToString()).Skip(2))}: {e.GetProperty("msg").GetString()}"));
        }
        catch (JsonException) { }
        return body.Length > 200 ? body[..200] : body;
    }
}
