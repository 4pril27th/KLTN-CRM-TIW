using System.Text.RegularExpressions;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Rules;

/// <summary>Quy tắc chuyển trạng thái lead trong pipeline tư vấn (mục 3.1.3, UC_07, UAT_12/16/17).</summary>
public static class PipelineRules
{
    // Mới -> Đang tư vấn -> Đã hẹn test -> Đã chuyển đổi / Rời bỏ. "Đã chuyển đổi" chỉ đạt được qua luồng chuyển đổi (UC_07).
    private static readonly Dictionary<string, string[]> HopLe = new()
    {
        [TrangThaiLead.Moi] = [TrangThaiLead.DangTuVan, TrangThaiLead.DaHenTest, TrangThaiLead.RoiBo],
        [TrangThaiLead.DangTuVan] = [TrangThaiLead.DaHenTest, TrangThaiLead.RoiBo],
        [TrangThaiLead.DaHenTest] = [TrangThaiLead.DangTuVan, TrangThaiLead.RoiBo],
        [TrangThaiLead.DaChuyenDoi] = [],
        [TrangThaiLead.RoiBo] = [],
    };

    public static bool CoTheChuyen(string tu, string den) => HopLe.TryGetValue(tu, out var ds) && ds.Contains(den);

    public static IReadOnlyList<string> TrangThaiTiepTheo(string tu) => HopLe.TryGetValue(tu, out var ds) ? ds : [];

    /// <summary>Chỉ lead đang tư vấn hoặc đã hẹn test mới được chuyển đổi thành học viên (UAT_16, UAT_17).</summary>
    public static bool CoTheChuyenDoi(string trangThai) => trangThai is TrangThaiLead.DangTuVan or TrangThaiLead.DaHenTest;

    /// <summary>Trạng thái tự động sau khi ghi nhận một tương tác (mục 3.3.2 - quy ước ghi LichSuChamSoc).</summary>
    public static string? TrangThaiSauTuongTac(string hienTai, string? ketQua)
    {
        if (TrangThaiLead.DaKetThuc(hienTai)) return null;
        if (ketQua == DanhMuc.KetQuaHenTest && hienTai != TrangThaiLead.DaHenTest) return TrangThaiLead.DaHenTest;
        if (hienTai == TrangThaiLead.Moi) return TrangThaiLead.DangTuVan;
        return null;
    }
}

/// <summary>Quy tắc xác định khách hàng theo độ tuổi học viên tại thời điểm chuyển đổi (mục 3.3.3, UT_01/UT_02).</summary>
public static class KhachHangRules
{
    public const int TuoiTruongThanh = 18;

    /// <summary>Tuổi tròn theo ngày sinh nhật (dùng cho quy tắc pháp lý về người giám hộ).</summary>
    public static int TuoiDayDu(DateTime ngaySinh, DateTime tai)
    {
        var t = tai.Year - ngaySinh.Year;
        if (tai.Date < ngaySinh.Date.AddYears(t)) t--;
        return t;
    }

    /// <summary>True nếu học viên đủ 18 tuổi: chính học viên là khách hàng (QuanHeVoiHocVien = "Bản thân").</summary>
    public static bool HocVienTuLaKhachHang(DateTime ngaySinhHocVien, DateTime thoiDiemChuyenDoi) =>
        TuoiDayDu(ngaySinhHocVien, thoiDiemChuyenDoi) >= TuoiTruongThanh;

    public static string HangThanhVien(int soKhoaDaDangKy, NghiepVuOptions o) =>
        soKhoaDaDangKy >= o.SoKhoaHangVip ? "VIP" : soKhoaDaDangKy >= o.SoKhoaHangThanThiet ? "Thân thiết" : "Thường";

    public static int CapHang(string hang) => hang switch { "VIP" => 3, "Thân thiết" => 2, _ => 1 };
}

/// <summary>Tính các cột dẫn xuất của ChiTietLead (Bảng 3.21) - khớp công thức trong notebook huấn luyện.</summary>
public static class LeadFeatureCalculator
{
    /// <summary>Tuổi dùng làm đặc trưng: floor(số ngày / 365,25) như notebook (Phần 3.1).</summary>
    public static int? TuoiDacTrung(DateTime? ngaySinh, DateTime quanSat) =>
        ngaySinh is null ? null : (int)Math.Floor(Math.Floor((quanSat - ngaySinh.Value).TotalDays) / 365.25);

    /// <summary>
    /// Cập nhật các cột dẫn xuất tại thời điểm quan sát <paramref name="quanSat"/> (Bảng 3.21).
    /// <paramref name="tuongTac"/>: lịch sử chăm sóc (thời điểm, kết quả) đã sắp theo thời gian.
    /// <paramref name="chotKetQua"/> = true khi lead đang được chốt (chuyển đổi hoặc rời bỏ): lần tương tác cuối mang kết quả chốt
    /// không tính vào hai đặc trưng liên lạc, như dữ liệu huấn luyện.
    /// </summary>
    public static void TinhLai(ChiTietLead ct, Lead lead, IEnumerable<(DateTime Ngay, string? KetQua)> tuongTac, DateTime quanSat, bool chotKetQua = false)
    {
        var ds = tuongTac.Where(t => t.Ngay <= quanSat).ToList();
        ct.DaTungLaKhachHang = lead.MaKhachHang != null;
        ct.KhachHangQuayLai = ct.KhachHangQuayLai || lead.MaKhachHang != null;   // khách hàng cũ luôn là khách hàng quay lại
        ct.Tuoi = TuoiDacTrung(lead.NgaySinhHocVien, quanSat);
        ct.SoNgayDenHanThi = lead.ThoiHanThi is null ? null : (int)(lead.ThoiHanThi.Value.Date - lead.NgayTao.Date).TotalDays;
        ct.SoLanTuongTac = ds.Count;
        ct.SoNgayTuLanTuongTacGanNhat = ds.Count == 0 ? null : (int)(quanSat.Date - ds.Max(t => t.Ngay).Date).TotalDays;
        ct.SoNgayTuKhiTaoLead = Math.Max(0, (int)(quanSat.Date - lead.NgayTao.Date).TotalDays);
        (ct.SoNgayTuLanLienLacDuocGanNhat, ct.SoLanKhongNgheMayLienTiep) = DacTrungLienLac(ds, lead.NgayTao, quanSat, chotKetQua);
        ct.NgayCapNhat = quanSat;
    }

    /// <summary>
    /// Hai đặc trưng liên lạc (cùng công thức với app/features.py::dac_trung_lien_lac):
    /// số ngày từ lần liên lạc được gần nhất (chưa liên lạc được lần nào thì tính từ ngày tạo lead) và
    /// số lần không liên lạc được liên tiếp tính từ lần tương tác gần nhất trở về trước.
    /// </summary>
    public static (int SoNgay, int LienTiep) DacTrungLienLac(IReadOnlyList<(DateTime Ngay, string? KetQua)> ds, DateTime ngayTao, DateTime quanSat, bool chotKetQua)
    {
        var xet = ds.Where(t => t.Ngay <= quanSat).ToList();
        if (chotKetQua && xet.Count > 0 && DanhMuc.KetQuaChot.Contains(xet[^1].KetQua)) xet.RemoveAt(xet.Count - 1);
        var lienTiep = 0;
        for (var i = xet.Count - 1; i >= 0 && DanhMuc.KetQuaKhongLienLac.Contains(xet[i].KetQua); i--) lienTiep++;
        var duoc = xet.Where(t => !DanhMuc.KetQuaKhongLienLac.Contains(t.KetQua)).Select(t => t.Ngay).ToList();
        var moc = duoc.Count > 0 ? duoc.Max() : ngayTao;
        return (Math.Max(0, (int)(quanSat.Date - moc.Date).TotalDays), lienTiep);
    }
}

public enum DipTriAn { SinhNhat, HoanThanhKhoa, DinhKy }

/// <summary>Điều kiện áp dụng hoạt động tri ân, lưu dạng văn bản chuẩn trong HoatDongTriAn.DieuKienApDung.</summary>
public sealed record DieuKienTriAn(string HangToiThieu, DipTriAn Dip, int SoNgay)
{
    private static readonly Regex Mau = new(@"^Hạng (?<hang>Thường|Thân thiết|VIP) trở lên;\s*(?<dip>Sinh nhật học viên|Hoàn thành khóa học|Định kỳ (?<n>\d+) ngày)$");

    public override string ToString() => $"Hạng {HangToiThieu} trở lên; " + Dip switch
    {
        DipTriAn.SinhNhat => "Sinh nhật học viên",
        DipTriAn.HoanThanhKhoa => "Hoàn thành khóa học",
        _ => $"Định kỳ {SoNgay} ngày",
    };

    public string MoTaDip => Dip switch
    {
        DipTriAn.SinhNhat => "Sinh nhật học viên",
        DipTriAn.HoanThanhKhoa => "Khi hoàn thành khóa học",
        _ => $"Chưa được tri ân quá {SoNgay} ngày",
    };

    public static DieuKienTriAn? Parse(string? s)
    {
        var m = Mau.Match((s ?? "").Trim());
        if (!m.Success) return null;
        var dip = m.Groups["dip"].Value;
        return dip.StartsWith("Sinh") ? new(m.Groups["hang"].Value, DipTriAn.SinhNhat, 0)
            : dip.StartsWith("Hoàn") ? new(m.Groups["hang"].Value, DipTriAn.HoanThanhKhoa, 0)
            : new(m.Groups["hang"].Value, DipTriAn.DinhKy, int.Parse(m.Groups["n"].Value));
    }
}

public static class Validate
{
    private static readonly Regex Sdt = new(@"^0\d{9}$");
    private static readonly Regex Cccd = new(@"^\d{12}$");

    public static string ChuanHoaSdt(string? s) => new string((s ?? "").Where(char.IsDigit).ToArray());
    public static bool LaSdt(string s) => Sdt.IsMatch(s);
    public static bool LaCccd(string? s) => s != null && Cccd.IsMatch(s);

    /// <summary>Mật khẩu tối thiểu 8 ký tự, gồm cả chữ và số (UAT_04).</summary>
    public static bool MatKhauDuManh(string? s) => s != null && s.Length >= 8 && s.Any(char.IsLetter) && s.Any(char.IsDigit);

    public static void BatBuoc(string? v, string ten, string truong)
    {
        if (string.IsNullOrWhiteSpace(v)) throw new NghiepVuException($"Vui lòng nhập {ten}.", truong);
    }
}
