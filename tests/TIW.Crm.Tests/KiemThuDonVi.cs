using Microsoft.EntityFrameworkCore;
using TIW.Crm.Business;
using TIW.Crm.Business.Rules;
using TIW.Crm.Business.Services;
using TIW.Crm.Data.Entities;
using Xunit;

namespace TIW.Crm.Tests;

/// <summary>Kiểm thử đơn vị logic nghiệp vụ (Bảng 3.47: UT_01 - UT_08) và các quy tắc liên quan.</summary>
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

    // ---------------- đặc trưng dẫn xuất (Bảng 3.21) khớp dữ liệu huấn luyện ----------------
    [Fact(DisplayName = "Tính đặc trưng dẫn xuất khớp ChiTietLead của lead 1 trong file dữ liệu")]
    public void DacTrungKhopDuLieu()
    {
        // Lead 1: tạo 01/01/2026 09:02, hạn thi 07/10/2026, không có ngày sinh; 2 tương tác ngày 01/01; quan sát 06/01/2026 18:00
        var lead = new Lead { MaLead = "LD00001", NgayTao = new DateTime(2026, 1, 1, 9, 2, 0), ThoiHanThi = new DateTime(2026, 10, 7) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, [(new DateTime(2026, 1, 1, 9, 50, 0), "Quan tâm, cần tư vấn thêm"), (new DateTime(2026, 1, 1, 16, 22, 0), "Đã gửi thông tin khóa học")],
            new DateTime(2026, 1, 6, 18, 0, 0));
        Assert.Null(ct.Tuoi);
        Assert.Equal(279, ct.SoNgayDenHanThi);
        Assert.Equal(2, ct.SoLanTuongTac);
        Assert.Equal(5, ct.SoNgayTuLanTuongTacGanNhat);
        Assert.Equal(5, ct.SoNgayTuKhiTaoLead);
        Assert.Equal(5, ct.SoNgayTuLanLienLacDuocGanNhat);
        Assert.Equal(0, ct.SoLanKhongNgheMayLienTiep);
        Assert.False(ct.DaTungLaKhachHang);
        Assert.False(ct.KhachHangQuayLai);
    }

    // Lead 90 trong file dữ liệu: tạo 08/01/2026, liên lạc được 2 lần ngày 08/01, không nghe máy 11/01 và 16/01, chốt "Lịch học không phù hợp" 18/01
    private static readonly (DateTime, string?)[] TuongTacLead90 =
    [
        (new DateTime(2026, 1, 8, 14, 28, 0), "Đã gửi thông tin khóa học"), (new DateTime(2026, 1, 8, 14, 50, 0), "Đã làm test đầu vào"),
        (new DateTime(2026, 1, 11, 16, 13, 0), "Không nghe máy"), (new DateTime(2026, 1, 16, 13, 38, 0), "Không nghe máy"),
        (new DateTime(2026, 1, 18, 11, 19, 0), "Lịch học không phù hợp"),
    ];

    [Fact(DisplayName = "Đặc trưng liên lạc khớp dữ liệu huấn luyện: bỏ lần tương tác chốt, đếm số lần không nghe máy liên tiếp")]
    public void DacTrungLienLac_KhopDuLieu()
    {
        var lead = new Lead { NgayTao = new DateTime(2026, 1, 8, 13, 39, 0) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, TuongTacLead90, new DateTime(2026, 1, 18, 18, 0, 0), chotKetQua: true);
        Assert.Equal(10, ct.SoNgayTuLanLienLacDuocGanNhat);   // khớp ChiTietLead của lead 90
        Assert.Equal(2, ct.SoLanKhongNgheMayLienTiep);
        Assert.Equal(5, ct.SoLanTuongTac);                    // cột cảnh báo vẫn tính mọi lần tương tác
        Assert.Equal(0, ct.SoNgayTuLanTuongTacGanNhat);
        // lead đang xử lý (chưa có lần chốt): gọi không nghe máy không làm mới "lần liên lạc được gần nhất"
        var dangXuLy = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(dangXuLy, lead, TuongTacLead90, new DateTime(2026, 1, 17, 6, 0, 0));
        Assert.Equal(1, dangXuLy.SoNgayTuLanTuongTacGanNhat);
        Assert.Equal(9, dangXuLy.SoNgayTuLanLienLacDuocGanNhat);
        Assert.Equal(2, dangXuLy.SoLanKhongNgheMayLienTiep);
    }

    [Fact(DisplayName = "Đặc trưng liên lạc: liên lạc được thì đặt lại số lần không nghe máy; chưa liên lạc được lần nào thì tính từ ngày tạo")]
    public void DacTrungLienLac_DatLai()
    {
        var lead = new Lead { NgayTao = new DateTime(2026, 1, 8, 13, 39, 0) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, [.. TuongTacLead90.Take(4), (new DateTime(2026, 1, 17, 9, 0, 0), "Quan tâm, cần tư vấn thêm")], new DateTime(2026, 1, 17, 18, 0, 0));
        Assert.Equal(0, ct.SoNgayTuLanLienLacDuocGanNhat);
        Assert.Equal(0, ct.SoLanKhongNgheMayLienTiep);
        var chuaLienLac = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(chuaLienLac, lead, [(new DateTime(2026, 1, 9, 9, 0, 0), "Không nghe máy"), (new DateTime(2026, 1, 10, 9, 0, 0), "Không liên lạc được")],
            new DateTime(2026, 1, 12, 6, 0, 0));
        Assert.Equal(4, chuaLienLac.SoNgayTuLanLienLacDuocGanNhat);
        Assert.Equal(2, chuaLienLac.SoLanKhongNgheMayLienTiep);
        Assert.Equal(2, chuaLienLac.SoNgayTuLanTuongTacGanNhat);
    }

    [Fact(DisplayName = "Chỉ đếm tương tác không muộn hơn thời điểm quan sát; khách cũ -> DaTungLaKhachHang = 1")]
    public void DacTrungTheoThoiDiemQuanSat()
    {
        var lead = new Lead { NgayTao = new DateTime(2026, 3, 1), MaKhachHang = "KH00013", NgaySinhHocVien = new DateTime(2008, 3, 10) };
        var ct = new ChiTietLead();
        LeadFeatureCalculator.TinhLai(ct, lead, [(new DateTime(2026, 3, 2), "Cần gọi lại"), (new DateTime(2026, 3, 20), "Không nghe máy")], new DateTime(2026, 3, 10, 6, 0, 0));
        Assert.Equal(1, ct.SoLanTuongTac);
        Assert.Equal(8, ct.SoNgayTuLanTuongTacGanNhat);
        Assert.True(ct.DaTungLaKhachHang);
        Assert.True(ct.KhachHangQuayLai);   // khách hàng cũ luôn là khách hàng quay lại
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
    private static ChuyenDoiInput ChuyenDoi20Tuoi(bool daThanhToan = true, string lop = "LH9001") => new()
    {
        MaKhoaHoc = "KHOA03", MaLopHoc = lop, HoTenHocVien = "Trần Văn An", GioiTinhHocVien = "Nam", NgaySinhHocVien = new DateTime(2006, 5, 1),
        SdtKhachHang = "0912345678", CccdKhachHang = "001206012345", DaThanhToan = daThanhToan,
    };

    [Fact(DisplayName = "UT_03 Chuyển đổi lead học viên 20 tuổi đã thanh toán: tạo KhachHang 'Bản thân' + HocVien + GhiDanh, lead Đã chuyển đổi, báo CSKH")]
    public async Task UT03_ChuyenDoi_HocVienTruongThanh()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90001", TrangThaiLead.DangTuVan, new DateTime(2006, 5, 1));
        var kq = await mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90001", ChuyenDoi20Tuoi());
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
        Assert.Equal("LH9001", hv.MaLopHoc);
        Assert.Equal("Đang học", hv.TrangThai);
        // ghi danh ngay khi chuyển đổi, kèm trạng thái thanh toán; sĩ số lớp tăng 1
        var gd = await mt.Db.GhiDanhs.SingleAsync();
        Assert.Equal(kq.MaGhiDanh, gd.MaGhiDanh);
        Assert.Equal(TrangThaiThanhToan.DaThanhToan, gd.TrangThaiThanhToan);
        Assert.Equal(1, (await mt.Db.LopHocs.SingleAsync(l => l.MaLopHoc == "LH9001")).SiSo);
        Assert.Equal("KHOA03", lead.MaKhoaHoc);
        // mọi nhân viên CSKH của cơ sở nhận thông báo học viên mới
        var nhan = await mt.Db.ThongBaos.Select(t => t.MaNguoiDung).OrderBy(x => x).ToListAsync();
        Assert.Equal(new[] { "ND007", "ND008" }, nhan);
    }

    [Fact(DisplayName = "UT_04 Chuyển đổi: chưa tick \"Đã thanh toán\" thì không chuyển đổi được, báo lỗi tại ô thanh toán, không phát sinh học viên")]
    public async Task ChuyenDoi_ChuaThanhToan_BiTuChoi()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90011", TrangThaiLead.DangTuVan, new DateTime(2006, 5, 1));
        var ex = await Assert.ThrowsAsync<NghiepVuException>(() => mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90011", ChuyenDoi20Tuoi(daThanhToan: false)));
        Assert.Equal(nameof(ChuyenDoiInput.DaThanhToan), ex.Truong);
        mt.Db.ChangeTracker.Clear();
        Assert.False(await mt.Db.HocViens.AnyAsync());
        Assert.False(await mt.Db.GhiDanhs.AnyAsync());
        Assert.Equal(TrangThaiLead.DangTuVan, (await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90011")).TrangThai);
        // đã thanh toán toàn bộ học phí thì được chuyển đổi
        var kq = await mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90011", ChuyenDoi20Tuoi(daThanhToan: true));
        Assert.Equal(TrangThaiThanhToan.DaThanhToan, (await mt.Db.GhiDanhs.SingleAsync()).TrangThaiThanhToan);
        Assert.Equal(TrangThaiThanhToan.DaThanhToan, kq.TrangThaiThanhToan);
    }

    [Fact(DisplayName = "UT_05 Chuyển đổi vào lớp đã kín chỗ bị từ chối và gợi ý lớp khác cùng khóa")]
    public async Task ChuyenDoi_LopKinCho_GoiYLopKhac()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90012", TrangThaiLead.DaHenTest, new DateTime(2006, 5, 1));
        var ex = await Assert.ThrowsAsync<NghiepVuException>(() => mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90012", ChuyenDoi20Tuoi(lop: "LH9002")));
        Assert.Contains("LH9001", ex.Message);
        Assert.False(await mt.Db.HocViens.AnyAsync());
    }

    [Fact(DisplayName = "UT_02 (dịch vụ) Học viên 15 tuổi thiếu người giám hộ bị từ chối; có giám hộ thì khách hàng là người giám hộ")]
    public async Task UT02_ChuyenDoi_HocVienVithanhNien()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90002", TrangThaiLead.DaHenTest, new DateTime(2011, 5, 1));
        var input = new ChuyenDoiInput
        {
            MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001", HoTenHocVien = "Lê Bảo Châu", GioiTinhHocVien = "Nữ", NgaySinhHocVien = new DateTime(2011, 5, 1),
            SdtKhachHang = "0987654321", CccdKhachHang = "001185012345", DaThanhToan = true,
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
    [Fact(DisplayName = "UT_06 Tổng quan TVV: toàn bộ lead chưa chăm sóc hôm nay, xếp theo số ngày chưa liên hệ giảm dần rồi theo điểm; kèm kênh tiếp cận")]
    public async Task TongQuanTuVan_XepTheoSoNgayChuaLienHe_RoiTheoDiem()
    {
        using var mt = new MoiTruong();
        foreach (var (ma, tt) in new[] { ("LD00011", TrangThaiLead.Moi), ("LD00012", TrangThaiLead.Moi), ("LD00013", TrangThaiLead.DangTuVan),
                     ("LD00014", TrangThaiLead.DaHenTest), ("LD00015", TrangThaiLead.DangTuVan), ("LD00016", TrangThaiLead.RoiBo), ("LD00017", TrangThaiLead.DangTuVan) })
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
        ds["LD00017"].DiemDuDoan = 0.90m;                            // cùng 2 ngày chưa liên hệ với LD00013 nhưng điểm cao hơn
        LichSuChamSoc Ls(string ma, string lead, DateTime ngay) => new() { MaLichSuChamSoc = ma, MaLead = lead, MaNguoiDung = "ND002", NgayTuongTac = ngay, HinhThuc = "Gọi điện", KetQua = "Quan tâm" };
        mt.Db.LichSuChamSocs.AddRange(Ls("LS90001", "LD00013", MoiTruong.Now.AddDays(-2)), Ls("LS90002", "LD00014", MoiTruong.Now.AddDays(-1)),
            Ls("LS90003", "LD00015", MoiTruong.Now.AddHours(-1)), Ls("LS90004", "LD00016", MoiTruong.Now.AddDays(-5)),
            Ls("LS90005", "LD00017", MoiTruong.Now.AddDays(-2)));
        await mt.Db.SaveChangesAsync();
        mt.Db.ChangeTracker.Clear();

        var du = Microsoft.Extensions.Options.Options.Create(new DuDoanOptions());
        var nv = Microsoft.Extensions.Options.Options.Create(new NghiepVuOptions());
        var dash = new DashboardService(mt.Db, mt.Clock, mt.Leads, new ReportService(mt.Db, mt.Clock, du, nv), du, nv);
        var tq = await dash.TuVanVienAsync(mt.TuVan);

        // 3 ngày (tạo 3 ngày trước, chưa liên hệ) > 2 ngày (điểm 0,90 trước 0,40) > 1 ngày > 0 ngày (mới tạo sáng nay)
        Assert.Equal(new[] { "LD00012", "LD00017", "LD00013", "LD00014", "LD00011" }, tq.UuTien.Select(l => l.MaLead));
        Assert.Equal(new[] { 3, 2, 2, 1, 0 }, tq.UuTien.Select(l => DashboardService.SoNgayChuaLienHe(l, MoiTruong.Now)));
        Assert.Equal(5, tq.CanLienHe);
        Assert.Equal(2, tq.ChuaLienHe);
        Assert.Null(tq.UuTien[4].LanTuongTacCuoi);
        Assert.Equal("Zalo", tq.UuTien[4].KenhTiepCan);
        Assert.False(string.IsNullOrEmpty(tq.UuTien[4].SDT));
    }

    // ---------------- Khách hàng đăng ký lại ----------------
    [Fact(DisplayName = "UT_07 Đăng ký lại: trùng họ tên và SĐT với lead cũ đã kết thúc thì hệ thống tự đánh dấu; khác họ tên thì không")]
    public async Task DangKyLai_TrungHoTenVaSdt()
    {
        using var mt = new MoiTruong();
        var cu = mt.TaoLead("LD90021", TrangThaiLead.RoiBo, null);
        var co = await mt.Leads.KiemTraDangKyLaiAsync("  " + cu.HoTen + " ", cu.SDT);
        Assert.True(co.La);
        Assert.Contains("LD90021", co.MoTa);
        Assert.Null(co.CanhBao);
        // chỉ trùng SĐT (khác họ tên): không tính là khách hàng quay lại nhưng có cảnh báo trùng
        var chiSdt = await mt.Leads.KiemTraDangKyLaiAsync("Người khác", cu.SDT);
        Assert.False(chiSdt.La);
        Assert.Contains("Cảnh báo trùng số điện thoại", chiSdt.CanhBao);
        Assert.Contains("LD90021", chiSdt.CanhBao);
        var khongTrung = await mt.Leads.KiemTraDangKyLaiAsync(cu.HoTen, "0999999999");
        Assert.False(khongTrung.La);
        Assert.Null(khongTrung.CanhBao);
        // tạo lead mới cùng SĐT với lead đã kết thúc: được phép (chống trùng chỉ áp dụng lead đang xử lý)
        var (moi, _) = await mt.Leads.TaoAsync(mt.TuVan, new LeadInput
        {
            HoTen = cu.HoTen, SDT = cu.SDT, NguonLead = "Fanpage", DoiTuong = "Học sinh", MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001",
            MaKhachHang = "KH_GIA_MAO",   // giá trị từ trình duyệt bị bỏ qua: ô đăng ký lại do hệ thống xác định
        });
        Assert.Null(moi.MaKhachHang);
        Assert.Equal("LH9001", moi.MaLopHoc);
        Assert.True((await mt.Db.ChiTietLeads.SingleAsync(c => c.MaLead == moi.MaLead)).KhachHangQuayLai);   // đặc trưng KhachHangQuayLai = Có
        // lead chỉ trùng SĐT với lead cũ (khác họ tên) thì KhachHangQuayLai = Không
        var cu2 = mt.TaoLead("LD90022", TrangThaiLead.RoiBo, null);
        var (moi2, _) = await mt.Leads.TaoAsync(mt.TuVan, new LeadInput
        {
            HoTen = "Một người khác", SDT = cu2.SDT, NguonLead = "Fanpage", DoiTuong = "Học sinh", MaKhoaHoc = "KHOA03", MaLopHoc = "LH9001",
        });
        Assert.False((await mt.Db.ChiTietLeads.SingleAsync(c => c.MaLead == moi2.MaLead)).KhachHangQuayLai);
    }

    // ---------------- UC_12: ghi danh lớp mới (bắt buộc đã thanh toán), chuyển lớp cùng khóa, gợi ý học viên theo tên ----------------
    /// <summary>Học viên HV90101 đang học lớp LH9001 (KHOA03); thêm lớp LH9003 cùng khóa còn chỗ và lớp LH9004 của khóa KHOA04.</summary>
    private static void NapHocVienDangHoc(MoiTruong mt, string trangThai = "Đang học")
    {
        mt.Db.KhoaHocs.Add(new KhoaHoc { MaKhoaHoc = "KHOA04", TenKhoaHoc = "IELTS Advanced", DonGia = 10900000 });
        mt.Db.LopHocs.AddRange(
            new LopHoc { MaLopHoc = "LH9003", MaKhoaHoc = "KHOA03", MaCoSo = "CS01", NgayBatDau = MoiTruong.Now.Date.AddDays(20), NgayKetThucDuKien = MoiTruong.Now.Date.AddDays(104), SiSoToiDa = 20, CaHoc = "19:30-21:30", NgayTrongTuan = "T3-T5" },
            new LopHoc { MaLopHoc = "LH9004", MaKhoaHoc = "KHOA04", MaCoSo = "CS01", NgayBatDau = MoiTruong.Now.Date.AddDays(15), NgayKetThucDuKien = MoiTruong.Now.Date.AddDays(99), SiSoToiDa = 20, CaHoc = "18:00-20:00", NgayTrongTuan = "T2-T4" });
        mt.Db.KhachHangs.Add(new KhachHang
        {
            MaKhachHang = "KH90101", HoTen = "Ngô Thị Lan", GioiTinh = "Nữ", SDT = "0933000101", CCCD = "001190090101", QuanHeVoiHocVien = "Mẹ",
            NgayDangKyLanDau = new DateTime(2026, 9, 1), SoKhoaHocDaDK = 1, HangThanhVien = "Thường",
        });
        mt.Db.HocViens.Add(new HocVien
        {
            MaHocVien = "HV90101", HoTen = "Ngô Minh Quân", GioiTinh = "Nam", NgaySinh = new DateTime(2010, 4, 2), MaKhachHang = "KH90101", MaCoSo = "CS01",
            MaLopHoc = "LH9001", SoKhoaDaHoc = 1, TrangThai = trangThai,
        });
        mt.Db.GhiDanhs.Add(new GhiDanh { MaGhiDanh = "GD90101", MaHocVien = "HV90101", MaLopHoc = "LH9001", NgayDangKy = new DateTime(2026, 9, 1), TrangThaiThanhToan = TrangThaiThanhToan.DaThanhToan });
        mt.Db.LopHocs.Find("LH9001")!.SiSo = 1;
        mt.Db.SaveChanges();
        mt.Db.ChangeTracker.Clear();
    }

    [Fact(DisplayName = "UC_12 Chuyển lớp cùng khóa: lượt ghi danh chuyển sang lớp mới, sĩ số lớp cũ giảm, lớp mới tăng, không phát sinh doanh thu mới")]
    public async Task ChuyenLop_CungKhoa()
    {
        using var mt = new MoiTruong();
        NapHocVienDangHoc(mt);
        await mt.DaoTao.ChuyenLopAsync(mt.Cskh, "HV90101", "LH9003");
        mt.Db.ChangeTracker.Clear();
        var gd = await mt.Db.GhiDanhs.SingleAsync();
        Assert.Equal("LH9003", gd.MaLopHoc);
        Assert.Equal(new DateTime(2026, 9, 1), gd.NgayDangKy);                   // giữ ngày đăng ký, học phí đã thu
        Assert.Equal(0, (await mt.Db.LopHocs.FindAsync("LH9001"))!.SiSo);
        Assert.Equal(1, (await mt.Db.LopHocs.FindAsync("LH9003"))!.SiSo);
        var hv = await mt.Db.HocViens.Include(h => h.KhachHang).SingleAsync();
        Assert.Equal("LH9003", hv.MaLopHoc);
        Assert.Equal(1, hv.SoKhoaDaHoc);
        Assert.Equal(1, hv.KhachHang!.SoKhoaHocDaDK);
        // khác khóa, lớp kín chỗ, người không phải CSKH: bị từ chối
        var khacKhoa = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.ChuyenLopAsync(mt.Cskh, "HV90101", "LH9004"));
        Assert.Contains("cùng khóa", khacKhoa.Message);
        mt.Db.ChangeTracker.Clear();
        var kin = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.ChuyenLopAsync(mt.Cskh, "HV90101", "LH9002"));
        Assert.Contains("LH9001", kin.Message);                                  // gợi ý lớp cùng khóa còn chỗ
        mt.Db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.DaoTao.ChuyenLopAsync(mt.TuVan, "HV90101", "LH9001"));
    }

    [Fact(DisplayName = "UC_12 Ghi danh lớp mới cho học viên đã hoàn thành khóa: bắt buộc tick \"Đã thanh toán\"; đang học cùng khóa thì phải chuyển lớp")]
    public async Task GhiDanh_BatBuocDaThanhToan()
    {
        using var mt = new MoiTruong();
        NapHocVienDangHoc(mt);
        // đang học KHOA03: ghi danh thêm lớp cùng khóa bị từ chối, hướng dẫn dùng "Chuyển lớp cùng khóa"
        var cungKhoa = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.GhiDanhAsync(mt.Cskh, "HV90101", "LH9003", true));
        Assert.Contains("Chuyển lớp", cungKhoa.Message);
        mt.Db.ChangeTracker.Clear();
        (await mt.Db.HocViens.FindAsync("HV90101"))!.TrangThai = "Đã hoàn thành";
        await mt.Db.SaveChangesAsync();
        mt.Db.ChangeTracker.Clear();
        var chuaTt = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.GhiDanhAsync(mt.Cskh, "HV90101", "LH9004", false));
        Assert.Equal("daThanhToan", chuaTt.Truong);
        mt.Db.ChangeTracker.Clear();
        Assert.Equal(1, await mt.Db.GhiDanhs.CountAsync());
        await mt.DaoTao.GhiDanhAsync(mt.Cskh, "HV90101", "LH9004", true);
        mt.Db.ChangeTracker.Clear();
        var moi = await mt.Db.GhiDanhs.SingleAsync(g => g.MaLopHoc == "LH9004");
        Assert.Equal(TrangThaiThanhToan.DaThanhToan, moi.TrangThaiThanhToan);
        Assert.Equal(MoiTruong.Now.Date, moi.NgayDangKy);
        Assert.Equal(1, (await mt.Db.LopHocs.FindAsync("LH9004"))!.SiSo);
        var hv = await mt.Db.HocViens.Include(h => h.KhachHang).SingleAsync();
        Assert.Equal(("Đang học", "LH9004", 2, 2), (hv.TrangThai, hv.MaLopHoc, hv.SoKhoaDaHoc, hv.KhachHang!.SoKhoaHocDaDK));
        // gợi ý học viên theo tên: kèm mã học viên và SĐT liên hệ
        var goiY = await mt.DaoTao.GoiYHocVienAsync(mt.Cskh, "Minh Quân");
        Assert.Equal(("HV90101", "0933000101"), (goiY.Single().MaHocVien, goiY.Single().SDT));
    }

    [Fact(DisplayName = "UT_05 Tạo lead: bắt buộc khóa học dự kiến; lớp dự kiến phải thuộc khóa học và còn chỗ")]
    public async Task TaoLead_KhoaHocLopDuKien()
    {
        using var mt = new MoiTruong();
        LeadInput Input(string? khoa, string? lop) => new() { HoTen = "Nguyễn Văn Bình", SDT = "0911222333", NguonLead = "Fanpage", DoiTuong = "Sinh viên", MaKhoaHoc = khoa, MaLopHoc = lop };
        var ex = await Assert.ThrowsAsync<LoiDuLieuException>(() => mt.Leads.TaoAsync(mt.TuVan, Input(null, null)));
        Assert.Contains(nameof(LeadInput.MaKhoaHoc), ex.Loi.Select(x => x.Key));
        ex = await Assert.ThrowsAsync<LoiDuLieuException>(() => mt.Leads.TaoAsync(mt.TuVan, Input("KHOA03", "LH9002")));
        Assert.Contains("kín chỗ", ex.Loi.Single(x => x.Key == nameof(LeadInput.MaLopHoc)).Value);
        var (lead, _) = await mt.Leads.TaoAsync(mt.TuVan, Input("KHOA03", null));
        Assert.Equal("KHOA03", lead.MaKhoaHoc);
        Assert.Null(lead.MaLopHoc);
    }

    // ---------------- Điều chuyển lead / yêu cầu hỗ trợ (QLCS) ----------------
    [Fact(DisplayName = "UT_08 QLCS điều chuyển lead: lead sang TVV mới, TVV cũ và TVV mới đều nhận thông báo")]
    public async Task DieuChuyenLead_ThongBaoHaiTuVanVien()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90031", TrangThaiLead.DangTuVan, null);
        var n = await mt.Leads.PhanCongAsync(mt.QuanLy, ["LD90031"], "ND003");
        Assert.Equal(1, n);
        mt.Db.ChangeTracker.Clear();
        Assert.Equal("ND003", (await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90031")).MaNguoiDung);
        var tb = await mt.Db.ThongBaos.ToListAsync();
        Assert.Contains(tb, t => t.MaNguoiDung == "ND002" && t.NoiDung.Contains("LD90031") && t.NoiDung.Contains("Trần Quang Vinh"));
        Assert.Contains(tb, t => t.MaNguoiDung == "ND003" && t.NoiDung.Contains("LD90031") && t.NoiDung.Contains("Nguyễn Thu Hà"));
        Assert.Equal(1, await mt.ThongBao.DemChuaDocAsync(mt.TuVan2));
        // TVV cũ không còn xem được lead
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.Leads.LayAsync(mt.TuVan, "LD90031"));
        // điều chuyển cho chính người đang phụ trách thì báo lỗi
        await Assert.ThrowsAsync<NghiepVuException>(() => mt.Leads.PhanCongAsync(mt.QuanLy, ["LD90031"], "ND003"));
    }

    [Fact(DisplayName = "UT_08 Yêu cầu hỗ trợ: CSKH tạo thì tự nhận, chỉ người phụ trách thấy và xử lý; QLCS điều chuyển kèm thông báo")]
    public async Task YeuCau_TuNhan_DieuChuyen()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90041", TrangThaiLead.DangTuVan, new DateTime(2006, 5, 1));
        var kq = await mt.Conversion.ChuyenDoiAsync(mt.TuVan, "LD90041", ChuyenDoi20Tuoi());
        mt.Db.ChangeTracker.Clear();
        var ma = await mt.YeuCau.TaoAsync(mt.Cskh, kq.MaKhachHang, "Xin đổi ca học");
        var yc = await mt.Db.YeuCauHoTros.SingleAsync(y => y.MaYeuCau == ma);
        Assert.Equal("ND007", yc.MaNguoiDung);
        Assert.Equal(TrangThaiYeuCau.Moi, yc.TrangThai);
        Assert.Single(await mt.YeuCau.DanhSachAsync(mt.Cskh, null, null, null, null));
        Assert.Empty(await mt.YeuCau.DanhSachAsync(mt.Cskh2, null, null, null, null));
        await Assert.ThrowsAsync<KhongTimThayException>(() => mt.YeuCau.XuLyAsync(mt.Cskh2, ma, TrangThaiYeuCau.DangXuLy, null));
        mt.Db.ChangeTracker.Clear();

        Assert.Equal(1, await mt.YeuCau.DieuChuyenAsync(mt.QuanLy, [ma], "ND008"));
        mt.Db.ChangeTracker.Clear();
        Assert.Equal("ND008", (await mt.Db.YeuCauHoTros.SingleAsync(y => y.MaYeuCau == ma)).MaNguoiDung);
        var tb = await mt.Db.ThongBaos.Where(t => t.NoiDung.Contains(ma)).ToListAsync();
        Assert.Contains(tb, t => t.MaNguoiDung == "ND007");
        Assert.Contains(tb, t => t.MaNguoiDung == "ND008");
        Assert.Empty(await mt.YeuCau.DanhSachAsync(mt.Cskh, null, null, null, null));   // người cũ không còn thấy
        // điều chuyển cho chính người đang phụ trách thì báo lỗi
        await Assert.ThrowsAsync<NghiepVuException>(() => mt.YeuCau.DieuChuyenAsync(mt.QuanLy, [ma], "ND008"));
        mt.Db.ChangeTracker.Clear();
        await mt.YeuCau.XuLyAsync(mt.Cskh2, ma, TrangThaiYeuCau.DaGiaiQuyet, "Đã đổi sang lớp tối");
        mt.Db.ChangeTracker.Clear();
        var daGq = await mt.Db.YeuCauHoTros.SingleAsync(y => y.MaYeuCau == ma);
        Assert.Equal(TrangThaiYeuCau.DaGiaiQuyet, daGq.TrangThai);
        Assert.NotNull(daGq.NgayGiaiQuyet);
        // CSKH không điều chuyển được
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.YeuCau.DieuChuyenAsync(mt.Cskh, [ma], "ND007"));
    }

    [Fact(DisplayName = "UT_08 Ban Giám đốc chỉ xem và tra cứu: không điều chuyển lead, yêu cầu hỗ trợ và không tạo lead")]
    public async Task BanGiamDoc_KhongDieuChuyen_KhongTaoLead()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90051", TrangThaiLead.DangTuVan, null);
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.Leads.PhanCongAsync(mt.BanGiamDoc, ["LD90051"], "ND003"));
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.YeuCau.DieuChuyenAsync(mt.BanGiamDoc, ["YC00001"], "ND008"));
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => mt.Leads.TaoAsync(mt.BanGiamDoc, new LeadInput
        {
            HoTen = "Lê Văn Xem", SDT = "0912345678", NguonLead = "Fanpage", DoiTuong = "Sinh viên", MaKhoaHoc = "KHOA03", MaNguoiDung = "ND002",
        }));
        mt.Db.ChangeTracker.Clear();
        Assert.Equal("ND002", (await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90051")).MaNguoiDung);
        Assert.False(await mt.Db.Leads.AnyAsync(l => l.HoTen == "Lê Văn Xem"));
        Assert.Empty(await mt.Db.ThongBaos.ToListAsync());
        // Ban Giám đốc vẫn xem được lead
        Assert.Equal("LD90051", (await mt.Leads.LayAsync(mt.BanGiamDoc, "LD90051")).MaLead);
    }

    // ---------------- Khóa tài khoản còn việc đang mở (UC_03 luồng phụ 2) ----------------
    [Fact(DisplayName = "Khóa tài khoản còn lead đang xử lý: chưa chọn người nhận thì bị từ chối; chọn người nhận thì lead chuyển sang, người nhận được báo, tài khoản bị khóa")]
    public async Task KhoaTaiKhoan_ConViec_PhaiChonNguoiNhan()
    {
        using var mt = new MoiTruong();
        mt.TaoLead("LD90051", TrangThaiLead.DangTuVan, null);
        mt.TaoLead("LD90052", TrangThaiLead.RoiBo, null);                      // lead đã kết thúc: không cần chuyển
        var auth = new AuthService(mt.Db, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()),
            Microsoft.Extensions.Options.Options.Create(new NghiepVuOptions()), new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthService>.Instance);
        var nd = new NguoiDungService(mt.Db, new IdGiaLap(), auth, mt.ThongBao);

        // chưa chọn người nhận -> từ chối, không thay đổi gì
        var ex = await Assert.ThrowsAsync<NghiepVuException>(() => nd.DoiTrangThaiAsync(mt.QuanLy, "ND002", TrangThaiNguoiDung.DaKhoa, null));
        Assert.Equal("chuyenLeadCho", ex.Truong);
        mt.Db.ChangeTracker.Clear();
        Assert.Equal(TrangThaiNguoiDung.HoatDong, (await mt.Db.NguoiDungs.SingleAsync(n => n.MaNguoiDung == "ND002")).TrangThai);
        // người nhận là CSKH (sai vai trò) -> từ chối
        await Assert.ThrowsAsync<NghiepVuException>(() => nd.DoiTrangThaiAsync(mt.QuanLy, "ND002", TrangThaiNguoiDung.DaKhoa, "ND007"));
        mt.Db.ChangeTracker.Clear();

        await nd.DoiTrangThaiAsync(mt.QuanLy, "ND002", TrangThaiNguoiDung.DaKhoa, "ND003");
        mt.Db.ChangeTracker.Clear();
        Assert.Equal(TrangThaiNguoiDung.DaKhoa, (await mt.Db.NguoiDungs.SingleAsync(n => n.MaNguoiDung == "ND002")).TrangThai);
        Assert.Equal("ND003", (await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90051")).MaNguoiDung);
        Assert.Equal("ND002", (await mt.Db.Leads.SingleAsync(l => l.MaLead == "LD90052")).MaNguoiDung);
        Assert.Contains(await mt.Db.ThongBaos.ToListAsync(), t => t.MaNguoiDung == "ND003" && t.NoiDung.Contains("Nguyễn Thu Hà"));
    }

    // ---------------- Sửa người dùng: đổi tên tài khoản (UC_03) ----------------
    [Fact(DisplayName = "Sửa người dùng: quản lý đổi được tên tài khoản; trùng tài khoản khác hoặc sai định dạng thì báo lỗi tại ô tên tài khoản, không lưu")]
    public async Task SuaNguoiDung_DoiTenTaiKhoan()
    {
        using var mt = new MoiTruong();
        var auth = new AuthService(mt.Db, new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()),
            Microsoft.Extensions.Options.Options.Create(new NghiepVuOptions()), new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<AuthService>.Instance);
        var nd = new NguoiDungService(mt.Db, new IdGiaLap(), auth, mt.ThongBao);
        NguoiDungInput Input(string tk) => new()
        {
            HoTen = "Nguyễn Thu Hà", GioiTinh = "Nữ", NgaySinh = new DateTime(1995, 5, 1), TaiKhoan = tk, CCCD = "001190000001", SDT = "0900000001",
            DiaChi = "HN", MaVaiTro = VaiTroMa.TuVanVien, MaCoSo = "CS01",
        };

        var ex = await Assert.ThrowsAsync<NghiepVuException>(() => nd.CapNhatAsync(mt.QuanLy, "ND002", Input("quangvinh")));   // tài khoản của ND003
        Assert.Equal(nameof(NguoiDungInput.TaiKhoan), ex.Truong);
        mt.Db.ChangeTracker.Clear();
        ex = await Assert.ThrowsAsync<NghiepVuException>(() => nd.CapNhatAsync(mt.QuanLy, "ND002", Input("thu hà")));
        Assert.Equal(nameof(NguoiDungInput.TaiKhoan), ex.Truong);
        mt.Db.ChangeTracker.Clear();
        Assert.Equal("thuha", (await mt.Db.NguoiDungs.SingleAsync(n => n.MaNguoiDung == "ND002")).TaiKhoan);

        await nd.CapNhatAsync(mt.QuanLy, "ND002", Input(" ThuHa.TVV "));
        mt.Db.ChangeTracker.Clear();
        Assert.Equal("thuha.tvv", (await mt.Db.NguoiDungs.SingleAsync(n => n.MaNguoiDung == "ND002")).TaiKhoan);
        await nd.CapNhatAsync(mt.QuanLy, "ND002", Input("thuha.tvv"));                // giữ tên hiện tại của chính mình không bị coi là trùng
    }
    // ---------------- Báo cáo bổ sung của Ban Giám đốc: BC_04 doanh thu, BC_05 so sánh cơ sở, BC_06 chăm sóc khách hàng ----------------
    private static readonly UserScope BanGiamDoc = new("ND009", "Hoàng Quốc Bảo", VaiTroMa.BanGiamDoc, "CS00");
    private static readonly KyBaoCao Thang11 = new(11, 2026);

    private static ReportService DichVuBaoCao(MoiTruong mt) => new(mt.Db, mt.Clock,
        Microsoft.Extensions.Options.Options.Create(new DuDoanOptions()), Microsoft.Extensions.Options.Options.Create(new NghiepVuOptions()));

    /// <summary>CS01: 1 ghi danh tháng 10 (lần đầu), 2 ghi danh tháng 11 (học viên cũ học tiếp + học viên mới); mọi lượt đều đã thanh toán;
    /// CS02: 1 ghi danh tháng 11. Yêu cầu hỗ trợ, tri ân của khách hàng hai cơ sở.</summary>
    private static void NapDuLieuBaoCao(MoiTruong mt)
    {
        mt.Db.CoSos.Add(new CoSo { MaCoSo = "CS02", TenCoSo = "Trần Khát Chân", DiaChi = "Hà Nội" });
        mt.Db.NguoiDungs.Add(new NguoiDung
        {
            MaNguoiDung = "ND018", HoTen = "Đào Ngọc Mai", GioiTinh = "Nữ", TaiKhoan = "ngocmai", MatKhau = "x", CCCD = "001190000099", SDT = "0900000099",
            DiaChi = "HN", MaVaiTro = "CSKH", MaCoSo = "CS02", TrangThai = TrangThaiNguoiDung.HoatDong,
        });
        mt.Db.LopHocs.Add(new LopHoc { MaLopHoc = "LH9101", MaKhoaHoc = "KHOA03", MaCoSo = "CS02", NgayBatDau = MoiTruong.Now.Date.AddDays(-5), NgayKetThucDuKien = MoiTruong.Now.Date.AddDays(-5).AddDays(84), SiSo = 1, SiSoToiDa = 20, CaHoc = "18:00-20:00", NgayTrongTuan = "T2-T4-T6" });
        KhachHang Kh(string ma, DateTime ngay) => new()
        {
            MaKhachHang = ma, HoTen = "Khách hàng " + ma, GioiTinh = "Nữ", SDT = "092" + ma[^5..].PadLeft(7, '0'), CCCD = "0011900" + ma[^5..],
            QuanHeVoiHocVien = "Bản thân", NgayDangKyLanDau = ngay, HangThanhVien = "Thường",
        };
        HocVien Hv(string ma, string kh, string cs, string lop) => new()
        {
            MaHocVien = ma, HoTen = "Học viên " + ma, GioiTinh = "Nữ", NgaySinh = new DateTime(2000, 1, 1), MaKhachHang = kh, MaCoSo = cs, MaLopHoc = lop, TrangThai = "Đang học",
        };
        GhiDanh Gd(string ma, string hv, string lop, DateTime ngay, string tt) => new() { MaGhiDanh = ma, MaHocVien = hv, MaLopHoc = lop, NgayDangKy = ngay, TrangThaiThanhToan = tt };
        mt.Db.KhachHangs.AddRange(Kh("KH90001", new(2026, 10, 5)), Kh("KH90002", new(2026, 11, 3)), Kh("KH90003", new(2026, 11, 4)));
        mt.Db.HocViens.AddRange(Hv("HV90001", "KH90001", "CS01", "LH9001"), Hv("HV90002", "KH90002", "CS01", "LH9001"), Hv("HV90003", "KH90003", "CS02", "LH9101"));
        mt.Db.GhiDanhs.AddRange(
            Gd("GD90001", "HV90001", "LH9001", new(2026, 10, 5), TrangThaiThanhToan.DaThanhToan),
            Gd("GD90002", "HV90001", "LH9001", new(2026, 11, 2), TrangThaiThanhToan.DaThanhToan),
            Gd("GD90003", "HV90002", "LH9001", new(2026, 11, 3), TrangThaiThanhToan.DaThanhToan),
            Gd("GD90004", "HV90003", "LH9101", new(2026, 11, 4), TrangThaiThanhToan.DaThanhToan));
        mt.Db.HoatDongTriAns.Add(new HoatDongTriAn { MaHoatDong = "HD01", TenHoatDong = "Tặng quà sinh nhật", DieuKienApDung = "Sinh nhật", TrangThai = "Đang áp dụng" });
        mt.Db.YeuCauHoTros.AddRange(
            new YeuCauHoTro { MaYeuCau = "YC90001", MaKhachHang = "KH90001", MaNguoiDung = "ND007", NgayTao = new(2026, 11, 1, 9, 0, 0), TrangThai = TrangThaiYeuCau.DaGiaiQuyet, NgayGiaiQuyet = new(2026, 11, 2, 9, 0, 0) },
            new YeuCauHoTro { MaYeuCau = "YC90002", MaKhachHang = "KH90002", MaNguoiDung = "ND007", NgayTao = new(2026, 11, 5, 9, 0, 0), TrangThai = TrangThaiYeuCau.DangXuLy },
            new YeuCauHoTro { MaYeuCau = "YC90003", MaKhachHang = "KH90003", MaNguoiDung = "ND018", NgayTao = new(2026, 11, 6, 9, 0, 0), TrangThai = TrangThaiYeuCau.Moi });
        mt.Db.LichSuTriAns.Add(new LichSuTriAn { MaLichSuTriAn = "TA90001", MaKhachHang = "KH90001", MaHoatDong = "HD01", MaNguoiDung = "ND007", NgayThucHien = new(2026, 11, 8) });
        mt.Db.SaveChanges();
        mt.Db.ChangeTracker.Clear();
    }

    private static DongSo Ma(IEnumerable<DongSo> ds, string ma) => ds.Single(d => d.MaSo == ma);

    [Fact(DisplayName = "BC_04 Doanh thu theo khóa học và theo loại ghi danh: 100 = 200, 310 = 311 + 312, quản lý chỉ thấy cơ sở mình")]
    public async Task BC04_DoanhThu()
    {
        using var mt = new MoiTruong();
        NapDuLieuBaoCao(mt);
        var bc = DichVuBaoCao(mt);
        var b = await bc.BaoCao04Async(mt.QuanLy, Thang11, "CS02");          // quản lý CS01 chọn CS02 vẫn chỉ ra CS01
        Assert.Equal(17_800_000m, Ma(b.TheoKhoaHoc, "100").KyNay);
        Assert.Equal(8_900_000m, Ma(b.TheoKhoaHoc, "100").KyTruoc);
        Assert.Equal(Ma(b.TheoKhoaHoc, "100").KyNay, Ma(b.TheoLoaiGhiDanh, "200").KyNay);
        Assert.Equal(Ma(b.TheoKhoaHoc, "100").KyTruoc, Ma(b.TheoLoaiGhiDanh, "200").KyTruoc);
        Assert.Equal(new[] { "210", "220", "200" }, b.TheoLoaiGhiDanh.Select(d => d.MaSo));
        Assert.Equal(8_900_000m, Ma(b.TheoLoaiGhiDanh, "210").KyNay);        // học viên mới ghi danh lần đầu
        Assert.Equal(8_900_000m, Ma(b.TheoLoaiGhiDanh, "220").KyNay);        // học viên cũ học tiếp
        Assert.DoesNotContain(b.ChiTieuKhac, d => d.MaSo == "330");         // không còn tỷ lệ đã thanh toán (luôn 100%)
        Assert.Equal(2m, Ma(b.ChiTieuKhac, "310").KyNay);
        Assert.Equal(1m, Ma(b.ChiTieuKhac, "311").KyNay);                    // học viên mới ghi danh lần đầu
        Assert.Equal(1m, Ma(b.ChiTieuKhac, "312").KyNay);                    // học viên cũ học tiếp
        Assert.Equal(1m, Ma(b.ChiTieuKhac, "311").KyTruoc);
        Assert.Equal(8_900_000m, Ma(b.ChiTieuKhac, "320").KyNay);
        Assert.Equal(26_700_000m, Ma((await bc.BaoCao04Async(BanGiamDoc, Thang11, null)).TheoKhoaHoc, "100").KyNay);
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => bc.BaoCao04Async(mt.TuVan, Thang11, null));
    }

    [Fact(DisplayName = "BC_05 So sánh cơ sở: chỉ Ban Giám đốc xem được; dòng tổng bằng tổng các dòng, tỷ trọng doanh thu cộng lại 100%")]
    public async Task BC05_SoSanhCoSo()
    {
        using var mt = new MoiTruong();
        NapDuLieuBaoCao(mt);
        mt.TaoLead("LD90061", TrangThaiLead.DaChuyenDoi, null);              // tạo trong tháng 11 tại CS01
        var bc = DichVuBaoCao(mt);
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => bc.BaoCao05Async(mt.QuanLy, Thang11));
        var b = await bc.BaoCao05Async(BanGiamDoc, Thang11);
        Assert.Equal(new[] { "CS01", "CS02" }, b.Dong.Select(d => d.MaCoSo));
        var cs01 = b.Dong[0];
        Assert.Equal((1, 1, 100m, 2), (cs01.LeadTiepNhan, cs01.DaChuyenDoi, cs01.TyLe, cs01.LuotGhiDanh));
        Assert.Equal((17_800_000m, 8_900_000m, 100m), (cs01.DoanhThu, cs01.DoanhThuKyTruoc, cs01.TangGiam!.Value));
        Assert.Null(b.Dong[1].TangGiam);                                     // kỳ trước chưa có doanh thu
        Assert.Equal(66.7m, cs01.TyTrong);
        Assert.Equal(100m, b.Dong.Sum(d => d.TyTrong));
        Assert.Equal(b.Dong.Sum(d => d.DoanhThu), b.Tong.DoanhThu);
        Assert.Equal(b.Dong.Sum(d => d.LuotGhiDanh), b.Tong.LuotGhiDanh);
        Assert.Equal(3, b.Tong.HocVienDangHoc);
    }

    [Fact(DisplayName = "BC_06 Chăm sóc khách hàng: 100 = 110 + 120 + 130, thời gian xử lý, tồn quá hạn, tri ân theo khách hàng của cơ sở")]
    public async Task BC06_ChamSocKhachHang()
    {
        using var mt = new MoiTruong();
        NapDuLieuBaoCao(mt);
        var bc = DichVuBaoCao(mt);
        var b = await bc.BaoCao06Async(mt.QuanLy, Thang11, null);            // khách hàng CS01: KH90001, KH90002
        Assert.Equal(new[] { 1m, 1m, 0m, 2m }, new[] { "110", "120", "130", "100" }.Select(m => Ma(b.YeuCau, m).KyNay));
        Assert.Equal(1m, Ma(b.XuLy, "210").KyNay);
        Assert.Equal(1.0m, Ma(b.XuLy, "220").KyNay);                         // 01/11 9:00 -> 02/11 9:00
        Assert.Equal(100m, Ma(b.XuLy, "230").KyNay);
        Assert.Equal(1m, Ma(b.XuLy, "240").KyNay);                           // YC90002 chưa giải quyết tại thời điểm lập
        Assert.Equal(1m, Ma(b.XuLy, "241").KyNay);                           // tồn 7 ngày >= 3 ngày
        Assert.Equal(1m, Ma(b.TriAn, "300").KyNay);
        Assert.Equal(new[] { 1m, 1m, 2m }, new[] { "410", "420", "430" }.Select(m => Ma(b.KhachHang, m).KyNay));
        Assert.Equal(1m, Ma(b.KhachHang, "410").KyTruoc);
        Assert.Equal(3m, Ma((await bc.BaoCao06Async(BanGiamDoc, Thang11, null)).YeuCau, "100").KyNay);
        await Assert.ThrowsAsync<KhongCoQuyenException>(() => bc.BaoCao06Async(mt.Cskh, Thang11, null));
    }

    [Fact(DisplayName = "KY_01 Kỳ chọn theo khoảng ngày: tính cả hai ngày, kỳ so sánh là kỳ liền trước cùng độ dài (trọn tháng thì so với tháng trước)")]
    public void KyBaoCao_KhoangNgay()
    {
        var ky = KyBaoCao.TuNgay(new DateTime(2026, 11, 10), new DateTime(2026, 11, 19));
        Assert.Equal(10, ky.SoNgay);
        Assert.True(ky.Chua(new DateTime(2026, 11, 19, 23, 0, 0)));
        Assert.False(ky.Chua(new DateTime(2026, 11, 20)));
        Assert.Equal(new DateTime(2026, 10, 31), ky.Truoc.Tu);
        Assert.Equal(new DateTime(2026, 11, 9), ky.Truoc.DenNgay);
        Assert.Equal("Từ ngày 10/11/2026 đến ngày 19/11/2026", ky.Ten);
        Assert.Equal("10/11 - 19/11/2026", ky.TenNgan);
        // chọn ngược thứ tự vẫn ra đúng kỳ; chọn trọn tháng thì là kỳ tháng
        Assert.Equal(ky, KyBaoCao.TuNgay(new DateTime(2026, 11, 19), new DateTime(2026, 11, 10)));
        var thang = KyBaoCao.TuNgay(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));
        Assert.True(thang.TronThang);
        Assert.Equal("Tháng 11/2026", thang.Ten);
        Assert.Equal(new KyBaoCao(10, 2026), thang.Truoc);
        // tham số ngày trên đường dẫn: yyyy-MM-dd hoặc dd/MM/yyyy; khoảng [từ, đến + 1 ngày)
        Assert.Equal(new DateTime(2026, 11, 5), NgayLoc.Doc("05/11/2026"));
        Assert.Null(NgayLoc.Doc("31/02/2026"));
        Assert.Equal((new DateTime(2026, 11, 1), new DateTime(2026, 11, 6)), NgayLoc.Khoang("2026-11-05", "2026-11-01"));
    }

    [Fact(DisplayName = "LOP_01 Mở lớp: bắt buộc ngày dự kiến kết thúc và phải sau ngày khai giảng; lớp lưu đúng ngày kết thúc")]
    public async Task MoLop_NgayKetThucDuKien()
    {
        using var mt = new MoiTruong();
        var kg = MoiTruong.Now.Date.AddDays(20);
        LopHocInput Lop(DateTime? kt) => new() { MaKhoaHoc = "KHOA03", NgayBatDau = kg, NgayKetThucDuKien = kt, NgayTrongTuan = "T2-T4-T6", CaHoc = "18:00-20:00", SiSoToiDa = 15 };
        var thieu = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.LuuLopAsync(mt.Cskh, null, Lop(null)));
        Assert.Equal(nameof(LopHocInput.NgayKetThucDuKien), thieu.Truong);
        var truoc = await Assert.ThrowsAsync<NghiepVuException>(() => mt.DaoTao.LuuLopAsync(mt.Cskh, null, Lop(kg)));
        Assert.Equal(nameof(LopHocInput.NgayKetThucDuKien), truoc.Truong);
        var ma = await mt.DaoTao.LuuLopAsync(mt.Cskh, null, Lop(kg.AddDays(84)));
        var lop = await mt.DaoTao.LayLopAsync(mt.Cskh, ma);
        Assert.Equal(kg.AddDays(84), lop.NgayKetThucDuKien);
        var dangHoc = await mt.DaoTao.LopHocAsync(mt.Cskh, null, "sap");
        Assert.Contains(dangHoc, l => l.MaLopHoc == ma && l.NgayKetThucDuKien == kg.AddDays(84));
    }

    [Fact(DisplayName = "LOC_01 Bộ lọc chung: Ban Giám đốc lọc theo cơ sở và tư vấn viên; quản lý cơ sở không xem được cơ sở khác dù truyền tham số")]
    public async Task BoLocChung_CoSoVaNhanVien()
    {
        using var mt = new MoiTruong();
        NapDuLieuBaoCao(mt);
        var tatCa = await mt.DaoTao.HocVienAsync(BanGiamDoc, null, null, false, 1, 50);
        Assert.Equal(3, tatCa.Total);
        Assert.Contains(tatCa.Items, h => h.TenCoSo == "Trần Khát Chân");
        var cs02 = await mt.DaoTao.HocVienAsync(BanGiamDoc, null, null, false, 1, 50, new BoLoc { CoSo = "CS02" });
        Assert.Equal(new[] { "HV90003" }, cs02.Items.Select(h => h.MaHocVien));
        var qlcs = await mt.DaoTao.HocVienAsync(mt.QuanLy, null, null, false, 1, 50, new BoLoc { CoSo = "CS02" });
        Assert.Equal(2, qlcs.Total);                                         // vẫn chỉ trong CS01
        var gd = await mt.DaoTao.GhiDanhAsync(BanGiamDoc, null, null, 1, 50, new BoLoc { CoSo = "CS01", Tu = "2026-11-01", Den = "30/11/2026" });
        Assert.Equal(new[] { "GD90002", "GD90003" }, gd.Items.Select(g => g.MaGhiDanh).OrderBy(x => x));
        Assert.Equal(17_800_000m, await mt.DaoTao.TongHocPhiAsync(BanGiamDoc, null, null, new BoLoc { CoSo = "CS01", Tu = "2026-11-01", Den = "2026-11-30" }));
    }
}
