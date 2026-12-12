using Microsoft.EntityFrameworkCore;
using TIW.Crm.Business;
using TIW.Crm.Business.Rules;
using TIW.Crm.Business.Services;
using TIW.Crm.Data.Entities;
using Xunit;

namespace TIW.Crm.Tests;

/// <summary>Kiểm thử đơn vị logic nghiệp vụ (Bảng 3.44: UT_01 - UT_03) và các quy tắc liên quan.</summary>
public class KiemThuDonVi
{
    // ---------------- UT_01 / UT_02: xác định khách hàng theo độ tuổi ----------------
    [Fact(DisplayName = "UT_01 Học viên 20 tuổi tự là khách hàng")]
    public void UT01_HocVien20Tuoi_TuLaKhachHang() =>
        Assert.True(KhachHangRules.HocVienTuLaKhachHang(new DateTime(2006, 5, 1), new DateTime(2026, 11, 12)));

    [Fact(DisplayName = "UT_02 Học viên 15 tuổi cần người giám hộ là khách hàng")]
    public void UT02_HocVien15Tuoi_CanGiamHo() =>
        Assert.False(KhachHangRules.HocVienTuLaKhachHang(new DateTime(2011, 5, 1), new DateTime(2026, 11, 12)));

    [Theory(DisplayName = "Tuổi tròn tính theo ngày sinh nhật (biên 18 tuổi)")]
    [InlineData("2008-11-12", true)]   // đúng sinh nhật 18 hôm nay
    [InlineData("2008-11-13", false)]  // ngày mai mới đủ 18
    public void TuoiBien18(string ngaySinh, bool duTuoi) =>
        Assert.Equal(duTuoi, KhachHangRules.HocVienTuLaKhachHang(DateTime.Parse(ngaySinh), new DateTime(2026, 11, 12)));

    // ---------------- quy tắc pipeline ----------------
    [Theory(DisplayName = "Chuyển trạng thái pipeline hợp lệ / không hợp lệ")]
    [InlineData("Mới", "Đang tư vấn", true)]
    [InlineData("Đang tư vấn", "Đã hẹn test", true)]
    [InlineData("Đã hẹn test", "Rời bỏ", true)]
    [InlineData("Đang tư vấn", "Đã chuyển đổi", false)]   // chỉ qua luồng chuyển đổi
    [InlineData("Rời bỏ", "Đang tư vấn", false)]
    [InlineData("Đã chuyển đổi", "Rời bỏ", false)]
    public void ChuyenTrangThai(string tu, string den, bool hopLe) => Assert.Equal(hopLe, PipelineRules.CoTheChuyen(tu, den));

    [Theory(DisplayName = "Chỉ lead Đang tư vấn / Đã hẹn test được chuyển đổi (UAT_16, UAT_17)")]
    [InlineData("Đang tư vấn", true)]
    [InlineData("Đã hẹn test", true)]
    [InlineData("Mới", false)]
    [InlineData("Đã chuyển đổi", false)]
    [InlineData("Rời bỏ", false)]
    public void CoTheChuyenDoi(string tt, bool ok) => Assert.Equal(ok, PipelineRules.CoTheChuyenDoi(tt));

    [Fact(DisplayName = "Ghi nhận tương tác: Mới -> Đang tư vấn; kết quả 'Đã hẹn test' -> Đã hẹn test")]
    public void TrangThaiSauTuongTac()
    {
        Assert.Equal("Đang tư vấn", PipelineRules.TrangThaiSauTuongTac("Mới", "Cần gọi lại"));
        Assert.Equal("Đã hẹn test", PipelineRules.TrangThaiSauTuongTac("Đang tư vấn", "Đã hẹn test"));
        Assert.Null(PipelineRules.TrangThaiSauTuongTac("Đang tư vấn", "Cần gọi lại"));
        Assert.Null(PipelineRules.TrangThaiSauTuongTac("Rời bỏ", "Đã hẹn test"));
    }

    // ---------------- đặc trưng dẫn xuất (Bảng 3.19) khớp dữ liệu huấn luyện ----------------
    [Fact(DisplayName = "Tính đặc trưng dẫn xuất khớp ChiTietLead của lead 1 trong file dữ liệu")]
    public void DacTrungKhopDuLieu()
    {
        // Lead 1: tạo 01/01/2026 09:02, hạn thi 07/10/2026, không có ngày sinh; 2 tương tác ngày 01/01; quan sát 06/01/2026 18:00
        var lead = new Lead { MaLead = "LD00001", NgayTao = new DateTime(2026, 1, 1, 9, 2, 0), ThoiHanThi = new DateTime(2026, 10, 7) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, [new DateTime(2026, 1, 1, 9, 50, 0), new DateTime(2026, 1, 1, 16, 22, 0)], new DateTime(2026, 1, 6, 18, 0, 0));
        Assert.Null(ct.Tuoi);
        Assert.Equal(279, ct.SoNgayDenHanThi);
        Assert.Equal(2, ct.SoLanTuongTac);
        Assert.Equal(5, ct.SoNgayTuLanTuongTacGanNhat);
        Assert.Equal(5, ct.SoNgayTuKhiTaoLead);
        Assert.False(ct.DaTungLaKhachHang);
    }

    [Fact(DisplayName = "Chỉ đếm tương tác không muộn hơn thời điểm quan sát; khách cũ -> DaTungLaKhachHang = 1")]
    public void DacTrungTheoThoiDiemQuanSat()
    {
        var lead = new Lead { NgayTao = new DateTime(2026, 3, 1), MaKhachHang = "KH00013", NgaySinhHocVien = new DateTime(2008, 3, 10) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, [new DateTime(2026, 3, 2), new DateTime(2026, 3, 20)], new DateTime(2026, 3, 10, 6, 0, 0));
        Assert.Equal(1, ct.SoLanTuongTac);
        Assert.Equal(8, ct.SoNgayTuLanTuongTacGanNhat);
        Assert.True(ct.DaTungLaKhachHang);
        Assert.Equal(17, ct.Tuoi);   // floor(6574 ngày / 365,25) = 17 (cách tính của notebook)
    }

    // ---------------- điều kiện tri ân, hạng thành viên ----------------
    [Theory(DisplayName = "Đọc / ghi điều kiện áp dụng tri ân dạng chuẩn")]
    [InlineData("Hạng Thường trở lên; Sinh nhật học viên", "Thường", DipTriAn.SinhNhat, 0)]
    [InlineData("Hạng Thân thiết trở lên; Hoàn thành khóa học", "Thân thiết", DipTriAn.HoanThanhKhoa, 0)]
    [InlineData("Hạng VIP trở lên; Định kỳ 90 ngày", "VIP", DipTriAn.DinhKy, 90)]
    public void DieuKienTriAnParse(string s, string hang, DipTriAn dip, int ngay)
    {
        var dk = DieuKienTriAn.Parse(s)!;
        Assert.Equal(new DieuKienTriAn(hang, dip, ngay), dk);
        Assert.Equal(s, dk.ToString());
    }

    [Theory(DisplayName = "Hạng thành viên theo số khóa đã đăng ký")]
    [InlineData(1, "Thường")]
    [InlineData(2, "Thân thiết")]
    [InlineData(4, "VIP")]
    public void HangThanhVien(int soKhoa, string hang) => Assert.Equal(hang, KhachHangRules.HangThanhVien(soKhoa, new NghiepVuOptions()));

    // ---------------- UT_03: chuyển trạng thái lead -> sinh HocVien + KhachHang ----------------
    [Fact(DisplayName = "UT_03 Chuyển đổi lead học viên 20 tuổi: tạo KhachHang 'Bản thân' + HocVien, lead Đã chuyển đổi")]
    public async Task UT03_ChuyenDoi_HocVienTruongThanh()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90001", TrangThaiLead.DangTuVan, new DateTime(2006, 5, 1));
        var kq = await mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90001", new ChuyenDoiInput
        {
            MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001", HoTenHocVien = "Trần Văn An", GioiTinhHocVien = "Nam", NgaySinhHocVien = new DateTime(2006, 5, 1),
            SdtKhachHang = "0912345678", CccdKhachHang = "001206012345",
        });
        var lead = await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90001");
        var kh = await mt.Db.KhachHangs.SingleAsync(k => k.MaKhachHang == kq.MaKhachHang);
        var hv = await mt.Db.HocViens.SingleAsync(h => h.MaHocVien == kq.MaHocVien);
        Assert.Equal(TrangThaiLead.DaChuyenDoi, lead.TrangThai);
        Assert.Null(lead.MaKhachHang);                    // không làm thay đổi đặc trưng DaTungLaKhachHang
        Assert.Equal("Bản thân", kh.QuanHeVoiHocVien);
        Assert.Equal("Trần Văn An", kh.HoTen);
        Assert.Equal("LD90001", kh.MaLead);
        Assert.Equal(kh.MaKhachHang, hv.MaKhachHang);
        Assert.Equal("LD90001", hv.MaLead);
        Assert.Equal("LH9001", hv.MaLopHoc);               // lớp dự kiến, chờ CSKH ghi danh
        Assert.False(await mt.Db.GhiDanhs.AnyAsync());
    }

    [Fact(DisplayName = "UT_02 (dịch vụ) Học viên 15 tuổi thiếu người giám hộ bị từ chối; có giám hộ thì khách hàng là người giám hộ")]
    public async Task UT02_ChuyenDoi_HocVienVithanhNien()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90002", TrangThaiLead.DaHenTest, new DateTime(2011, 5, 1));
        var input = new ChuyenDoiInput
        {
            MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001", HoTenHocVien = "Lê Bảo Châu", GioiTinhHocVien = "Nữ", NgaySinhHocVien = new DateTime(2011, 5, 1),
            SdtKhachHang = "0987654321", CccdKhachHang = "001185012345",
        };
        var ex = await Assert.ThrowsAsync<NghiepVuException>(() => mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90002", input));
        Assert.Contains("người giám hộ", ex.Message);
        mt.Db.ChangeTracker.Clear();
        input.HoTenKhachHang = "Lê Thị Hương"; input.GioiTinhKhachHang = "Nữ"; input.QuanHe = "Mẹ";
        var kq = await mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90002", input);
        var kh = await mt.Db.KhachHangs.SingleAsync(k => k.MaKhachHang == kq.MaKhachHang);
        Assert.Equal("Lê Thị Hương", kh.HoTen);
        Assert.Equal("Mẹ", kh.QuanHeVoiHocVien);
    }

    [Fact(DisplayName = "Lead đã kết thúc không thể chuyển đổi lại (UAT_17)")]
    public async Task ChuyenDoiLeadDaKetThuc()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90003", TrangThaiLead.RoiBo, new DateTime(2000, 1, 1));
        await Assert.ThrowsAsync<NghiepVuException>(() => mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90003",
            new ChuyenDoiInput { MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001" }));
    }

    [Fact(DisplayName = "Tư vấn viên không truy cập được lead của người khác (RBAC)")]
    public async Task KhongXemLeadNguoiKhac()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90004", TrangThaiLead.DangTuVan, null);
        var khac = mt.TuVan with { MaNguoiDung = "ND003" };
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.Leads.LayAsync(khac, "LD90004"));
    }

    [Fact(DisplayName = "Ghi nhận tương tác: thêm nhật ký, chuyển Mới -> Đang tư vấn, tính lại đặc trưng và chấm điểm")]
    public async Task GhiNhanTuongTac()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90005", TrangThaiLead.Moi, new DateTime(2009, 1, 1));
        var kq = await mt.Leads.GhiNhanTuongTacAsync(mt.TuVan, "LD90005", new TuongTacInput { HinhThuc = "Gọi điện", NoiDung = "Tư vấn lộ trình", KetQua = "Đã làm test đầu vào" });
        mt.Db.ChangeTracker.Clear();
        var lead = await mt.Db.Leads.Include(l => l.ChiTiet).SingleAsync(l => l.MaLead == "LD90005");
        Assert.True(kq.DichVuKhaDung);
        Assert.Equal(TrangThaiLead.DangTuVan, lead.TrangThai);
        Assert.Equal(1, lead.ChiTiet!.SoLanTuongTac);
        Assert.Equal(0, lead.ChiTiet.SoNgayTuLanTuongTacGanNhat);
        Assert.True(lead.ChiTiet.DaLamTestDauVao);
        Assert.Equal(0.55m, lead.DiemDuDoan);
        Assert.Equal(MoiTruong.Now, lead.NgayDuDoan);
    }

    [Fact(DisplayName = "UAT_09: form lead thiếu/sai nhiều trường -> báo lỗi tại từng trường, không lưu")]
    public async Task TaoLead_NhieuTruongSai_BaoLoiTungTruong()
    {
        using var mt = new MoiTruong();
        var soLeadTruoc = await mt.Db.Leads.CountAsync();
        var ex = await Assert.ThrowsAsync<LoiDuLieuException>(() => mt.Leads.TaoAsync(mt.TuVan, new LeadInput
        {
            HoTen = "", SDT = "123", NgaySinhHocVien = MoiTruong.Now.AddYears(1), NguonLead = "Ads", DoiTuong = "Sinh viên",
        }));
        var truong = ex.Loi.Select(x => x.Key).ToList();
        Assert.Contains(nameof(LeadInput.HoTen), truong);
        Assert.Contains(nameof(LeadInput.SDT), truong);
        Assert.Contains(nameof(LeadInput.NgaySinhHocVien), truong);
        Assert.Equal(soLeadTruoc, await mt.Db.Leads.CountAsync());
    }

    // ---------------- Tổng quan TVV: lead ưu tiên liên hệ hôm nay ----------------
    [Fact(DisplayName = "Tổng quan TVV: lead mới chưa liên hệ đứng đầu (chờ lâu nhất trước), sau đó theo điểm; kèm kênh tiếp cận")]
    public async Task TongQuanTuVan_LeadChuaLienHeDungDau_SauDoTheoDiem()
    {
        using var mt = new MoiTruong();
        foreach (var (ma, tt) in new[] { ("LD00011", TrangThaiLead.Moi), ("LD00012", TrangThaiLead.Moi), ("LD00013", TrangThaiLead.DangTuVan),
                     ("LD00014", TrangThaiLead.DaHenTest), ("LD00015", TrangThaiLead.DangTuVan), ("LD00016", TrangThaiLead.RoiBo) })
            mt.TaoLead(ma, tt, null);
        var ds = await mt.Db.Leads.Include(l => l.ChiTiet).ToDictionaryAsync(l => l.MaLead);
        ds["LD00011"].NgayTao = MoiTruong.Now.AddHours(-2);          // mới tạo sáng nay, chưa có điểm
        ds["LD00011"].ChiTiet!.KenhTiepCan = "Zalo";
        ds["LD00012"].NgayTao = MoiTruong.Now.AddDays(-3);           // chờ lâu hơn -> đứng trước
        ds["LD00012"].DiemDuDoan = 0.20m;
        ds["LD00013"].DiemDuDoan = 0.40m;
        ds["LD00014"].DiemDuDoan = 0.85m;
        ds["LD00015"].DiemDuDoan = 0.95m;                            // đã liên hệ hôm nay -> không cần nhắc
        ds["LD00016"].DiemDuDoan = 0.99m;                            // đã kết thúc -> không có trong danh sách
        LichSuChamSoc Ls(string ma, string lead, DateTime ngay) => new() { MaLichSuChamSoc = ma, MaLead = lead, MaNguoiDung = "ND002", NgayTuongTac = ngay, HinhThuc = "Gọi điện", KetQua = "Quan tâm" };
        mt.Db.LichSuChamSocs.AddRange(Ls("LS90001", "LD00013", MoiTruong.Now.AddDays(-2)), Ls("LS90002", "LD00014", MoiTruong.Now.AddDays(-1)),
            Ls("LS90003", "LD00015", MoiTruong.Now.AddHours(-1)), Ls("LS90004", "LD00016", MoiTruong.Now.AddDays(-5)));
        await mt.Db.SaveChangesAsync();
        mt.Db.ChangeTracker.Clear();

        var du = Microsoft.Extensions.Options.Options.Create(new DuDoanOptions());
        var nv = Microsoft.Extensions.Options.Options.Create(new NghiepVuOptions());
        var dash = new DashboardService(mt.Db, mt.Clock, mt.Leads, new ReportService(mt.Db, mt.Clock, du, nv), du, nv);
        var tq = await dash.TuVanVienAsync(mt.TuVan);

        Assert.Equal(new[] { "LD00012", "LD00011", "LD00014", "LD00013" }, tq.UuTien.Select(l => l.MaLead));
        Assert.Equal(2, tq.ChuaLienHe);
        Assert.Null(tq.UuTien[1].LanTuongTacCuoi);
        Assert.Equal("Zalo", tq.UuTien[1].KenhTiepCan);
        Assert.False(string.IsNullOrEmpty(tq.UuTien[1].SDT));
    }
}
