using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed class ChuyenDoiInput
{
    public string? MaKhoaHoc { get; set; }
    public string? MaLopHoc { get; set; }
    /// <summary>Với lead từ khách hàng cũ: chọn học viên đã có (học tiếp khóa mới) hoặc để trống để tạo học viên mới.</summary>
    public string? MaHocVienCu { get; set; }
    public string? HoTenHocVien { get; set; }
    public string? GioiTinhHocVien { get; set; }
    public DateTime? NgaySinhHocVien { get; set; }
    // Thông tin khách hàng (người giám hộ nếu học viên dưới 18 tuổi; chính học viên nếu từ đủ 18 tuổi)
    public string? HoTenKhachHang { get; set; }
    public string? GioiTinhKhachHang { get; set; }
    public string? SdtKhachHang { get; set; }
    public string? CccdKhachHang { get; set; }
    public string? QuanHe { get; set; }
    public string? DiaChi { get; set; }
    /// <summary>Thanh toán học phí khi chuyển đổi: "Thanh toán một phần" hoặc "Đã thanh toán". Chưa thanh toán thì không được chuyển đổi.</summary>
    public string? TrangThaiThanhToan { get; set; }
}

public sealed record LopConCho(string MaLopHoc, string MaKhoaHoc, string TenKhoaHoc, DateTime? NgayBatDau, string? NgayTrongTuan, string? CaHoc, int SiSo, int SiSoToiDa);

public sealed record ThongTinChuyenDoi(Lead Lead, KhachHang? KhachHangCu, List<HocVien> HocVienCu, List<KhoaHoc> KhoaHoc, List<LopConCho> Lop);

public sealed record KetQuaChuyenDoi(string MaKhachHang, string MaHocVien, bool KhachHangMoi, bool HocVienMoi, string MaGhiDanh, string MaLopHoc,
    string TrangThaiThanhToan);

/// <summary>
/// UC_07 luồng phụ 3 - Chuyển đổi lead thành khách hàng/học viên (sơ đồ hoạt động Hình 3.5, sơ đồ tuần tự Hình 3.7).
/// Quy tắc: chỉ chuyển đổi khi học viên đã thanh toán (toàn bộ hoặc một phần) học phí; học viên dưới 18 tuổi bắt buộc có khách hàng
/// là người giám hộ trên 18 tuổi, từ đủ 18 tuổi thì học viên có thể tự là khách hàng. Chuyển đổi thành công thì học viên được ghi danh
/// ngay vào lớp đã chọn (sĩ số lớp tăng 1) và nhân viên CSKH của cơ sở nhận thông báo.
/// </summary>
public sealed class ConversionService(CrmDbContext db, IIdGenerator ids, IClock clock, LeadService leads, ScoringService scoring,
    DaoTaoService daoTao, ThongBaoService thongBao)
{
    /// <summary>Lớp sắp khai giảng của cơ sở (kể cả lớp đã kín chỗ để hiển thị sĩ số); chỉ lớp còn chỗ mới chọn được.</summary>
    public async Task<List<LopConCho>> LopSapKhaiGiangAsync(string maCoSo, string? maKhoaHoc, CancellationToken ct = default)
    {
        var homNay = clock.Now.Date;
        return await db.LopHocs.AsNoTracking().Where(l => l.MaCoSo == maCoSo && (maKhoaHoc == null || l.MaKhoaHoc == maKhoaHoc)
                                                          && l.NgayBatDau != null && l.NgayBatDau >= homNay)
            .OrderBy(l => l.NgayBatDau).ThenBy(l => l.MaLopHoc)
            .Select(l => new LopConCho(l.MaLopHoc, l.MaKhoaHoc, l.KhoaHoc!.TenKhoaHoc, l.NgayBatDau, l.NgayTrongTuan, l.CaHoc, l.SiSo, l.SiSoToiDa))
            .ToListAsync(ct);
    }

    public async Task<List<LopConCho>> LopConChoAsync(string maCoSo, string? maKhoaHoc, CancellationToken ct = default) =>
        (await LopSapKhaiGiangAsync(maCoSo, maKhoaHoc, ct)).Where(l => l.SiSo < l.SiSoToiDa).ToList();

    public async Task<ThongTinChuyenDoi> LayThongTinAsync(UserScope u, string maLead, CancellationToken ct = default)
    {
        var lead = await leads.LayAsync(u, maLead, false, ct);
        var kh = lead.KhachHang;
        var hv = kh == null ? [] : await db.HocViens.AsNoTracking().Where(h => h.MaKhachHang == kh.MaKhachHang).ToListAsync(ct);
        var khoa = await db.KhoaHocs.AsNoTracking().OrderBy(k => k.MaKhoaHoc).ToListAsync(ct);
        return new ThongTinChuyenDoi(lead, kh, hv, khoa, await LopSapKhaiGiangAsync(lead.MaCoSo, null, ct));
    }

    public async Task<KetQuaChuyenDoi> ChuyenDoiAsync(UserScope u, string maLead, ChuyenDoiInput i, CancellationToken ct = default)
    {
        var lead = await leads.LayAsync(u, maLead, true, ct);
        if (!u.LaTVV || lead.MaNguoiDung != u.MaNguoiDung) throw new KhongCoQuyenException("Chỉ tư vấn viên phụ trách lead mới được chuyển đổi.");
        // Bước 1: kiểm tra trạng thái cho phép chuyển đổi
        if (!PipelineRules.CoTheChuyenDoi(lead.TrangThai))
            throw new NghiepVuException($"Lead đang ở trạng thái \"{lead.TrangThai}\" nên không thể chuyển đổi thành học viên.");

        // Bước 2: khóa học + lớp học (lớp phải còn chỗ; kín chỗ thì gợi ý lớp cùng khóa)
        var khoa = string.IsNullOrEmpty(i.MaKhoaHoc) ? null : await db.KhoaHocs.FirstOrDefaultAsync(k => k.MaKhoaHoc == i.MaKhoaHoc, ct);
        if (khoa == null) throw new NghiepVuException("Vui lòng xác nhận khóa học đăng ký.", nameof(i.MaKhoaHoc));
        var homNay = clock.Now.Date;
        var lop = string.IsNullOrEmpty(i.MaLopHoc) ? null
            : await db.LopHocs.FirstOrDefaultAsync(l => l.MaLopHoc == i.MaLopHoc && l.MaKhoaHoc == khoa.MaKhoaHoc && l.MaCoSo == lead.MaCoSo
                                                        && l.NgayBatDau >= homNay, ct);
        if (lop == null) throw new NghiepVuException("Vui lòng chọn lớp học sắp khai giảng của khóa học đã chọn.", nameof(i.MaLopHoc));
        if (lop.SiSo >= lop.SiSoToiDa) throw await daoTao.LoiLopKinChoAsync(lop, nameof(i.MaLopHoc), ct);

        // Bước 3: thanh toán học phí - chưa thanh toán thì không được chuyển đổi
        if (string.IsNullOrEmpty(i.TrangThaiThanhToan) || !TrangThaiThanhToan.ChoPhepChuyenDoi.Contains(i.TrangThaiThanhToan))
            throw new NghiepVuException($"Học viên chưa thanh toán học phí khóa {khoa.TenKhoaHoc} ({khoa.DonGia.ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}đ) nên chưa thể chuyển đổi. " +
                                        "Chỉ chuyển đổi khi đã thu toàn bộ hoặc một phần học phí.", nameof(i.TrangThaiThanhToan));

        var now = clock.Now;
        HocVien? hvCu = null;
        if (!string.IsNullOrEmpty(i.MaHocVienCu))
        {
            hvCu = await db.HocViens.Include(h => h.KhachHang).FirstOrDefaultAsync(h => h.MaHocVien == i.MaHocVienCu && h.MaKhachHang == lead.MaKhachHang, ct)
                   ?? throw new NghiepVuException("Học viên cũ được chọn không thuộc khách hàng của lead.", nameof(i.MaHocVienCu));
        }
        else
        {
            Validate.BatBuoc(i.HoTenHocVien, "họ tên học viên", nameof(i.HoTenHocVien));
            if (i.GioiTinhHocVien is null || !DanhMuc.GioiTinh.Contains(i.GioiTinhHocVien)) throw new NghiepVuException("Vui lòng chọn giới tính học viên.", nameof(i.GioiTinhHocVien));
            if (i.NgaySinhHocVien is null || i.NgaySinhHocVien > now.Date) throw new NghiepVuException("Vui lòng nhập ngày sinh hợp lệ của học viên.", nameof(i.NgaySinhHocVien));
        }
        var ngaySinh = hvCu?.NgaySinh ?? i.NgaySinhHocVien!.Value.Date;
        var tuLaKhachHang = KhachHangRules.HocVienTuLaKhachHang(ngaySinh, now);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // chốt kết quả: tính đặc trưng lần cuối tại thời điểm chuyển đổi (giữ cố định cho dữ liệu huấn luyện)
        await scoring.TinhLaiDacTrungAsync([lead], ct);

        // Bước 4: khách hàng
        KhachHang kh;
        var khMoi = false;
        if (lead.MaKhachHang != null)
        {
            kh = await db.KhachHangs.FirstAsync(k => k.MaKhachHang == lead.MaKhachHang, ct);
        }
        else
        {
            string hoTen, gioiTinh, quanHe;
            if (tuLaKhachHang)
            {
                hoTen = i.HoTenHocVien!.Trim(); gioiTinh = i.GioiTinhHocVien!; quanHe = "Bản thân";
            }
            else
            {
                // học viên dưới 18 tuổi -> bắt buộc thông tin người giám hộ (UAT_16)
                if (string.IsNullOrWhiteSpace(i.HoTenKhachHang) || i.GioiTinhKhachHang is null || i.QuanHe is null || !DanhMuc.QuanHeGiamHo.Contains(i.QuanHe))
                    throw new NghiepVuException($"Học viên {KhachHangRules.TuoiDayDu(ngaySinh, now)} tuổi (dưới 18): vui lòng nhập đầy đủ thông tin người giám hộ (họ tên, giới tính, quan hệ, SĐT, CCCD).", nameof(i.HoTenKhachHang));
                hoTen = i.HoTenKhachHang.Trim(); gioiTinh = i.GioiTinhKhachHang; quanHe = i.QuanHe;
            }
            var sdt = Validate.ChuanHoaSdt(string.IsNullOrWhiteSpace(i.SdtKhachHang) ? lead.SDT : i.SdtKhachHang);
            if (!Validate.LaSdt(sdt)) throw new NghiepVuException("Số điện thoại khách hàng không hợp lệ.", nameof(i.SdtKhachHang));
            if (!Validate.LaCccd(i.CccdKhachHang?.Trim())) throw new NghiepVuException("Số CCCD của khách hàng phải gồm 12 chữ số.", nameof(i.CccdKhachHang));
            var cccd = i.CccdKhachHang!.Trim();
            if (await db.KhachHangs.AnyAsync(k => k.CCCD == cccd, ct))
                throw new NghiepVuException("Số CCCD đã thuộc về một khách hàng khác trong hệ thống.", nameof(i.CccdKhachHang));
            kh = new KhachHang
            {
                MaKhachHang = await ids.TaoMaAsync(LoaiMa.KhachHang, ct), HoTen = hoTen, GioiTinh = gioiTinh, SDT = sdt, CCCD = cccd,
                QuanHeVoiHocVien = quanHe, MaLead = lead.MaLead, NgayDangKyLanDau = now.Date, SoKhoaHocDaDK = 0, HangThanhVien = "Thường",
                DiaChi = string.IsNullOrWhiteSpace(i.DiaChi) ? null : i.DiaChi.Trim(),
            };
            db.KhachHangs.Add(kh);
            khMoi = true;
        }

        // Bước 5: học viên (liên kết lead gốc + khách hàng), band điểm hiện tại lấy từ hồ sơ lead
        HocVien hv;
        var band = lead.ChiTiet?.BandDiemHienTai;
        if (hvCu != null)
        {
            hv = hvCu;
            hv.BandDiemHienTai ??= band;
        }
        else
        {
            hv = new HocVien
            {
                MaHocVien = await ids.TaoMaAsync(LoaiMa.HocVien, ct), HoTen = i.HoTenHocVien!.Trim(), GioiTinh = i.GioiTinhHocVien!,
                NgaySinh = ngaySinh, MaKhachHang = kh.MaKhachHang, MaCoSo = lead.MaCoSo, MaLopHoc = lop.MaLopHoc, SoKhoaDaHoc = 0,
                TrangThai = "Đang học", MaLead = lead.MaLead, BandDiemHienTai = band, KhachHang = kh,
            };
            db.HocViens.Add(hv);
        }

        // Bước 6: ghi danh vào lớp đã chọn với trạng thái thanh toán đã thu (sĩ số lớp tăng 1)
        var gd = await daoTao.GhiDanhVaoLopAsync(hv, lop, i.TrangThaiThanhToan, nameof(i.MaLopHoc), ct);

        // Bước 7: cập nhật lead (KHÔNG gán Lead.MaKhachHang: cột này chỉ phản ánh lead đến từ khách hàng cũ)
        lead.TrangThai = TrangThaiLead.DaChuyenDoi;
        lead.MaKhoaHoc = khoa.MaKhoaHoc;
        lead.MaLopHoc = lop.MaLopHoc;

        // Bước 8: thông báo cho nhân viên CSKH & quản lý lớp học của cơ sở (cùng giao dịch)
        var cskh = await db.NguoiDungs.AsNoTracking().Where(n => n.MaVaiTro == VaiTroMa.Cskh && n.MaCoSo == lead.MaCoSo
                                                                && n.TrangThai == TrangThaiNguoiDung.HoatDong).Select(n => n.MaNguoiDung).ToListAsync(ct);
        foreach (var ma in cskh)
            await thongBao.ThemAsync(ma, $"Học viên mới {hv.HoTen} ({hv.MaHocVien}) đã ghi danh lớp {lop.MaLopHoc} - {khoa.TenKhoaHoc}, " +
                                         $"{i.TrangThaiThanhToan.ToLowerInvariant()}. Tư vấn viên: {u.HoTen}.", $"/HocVien/ChiTiet/{hv.MaHocVien}", ct);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw DaoTaoService.LoiTranhChapSiSo(lop.MaLopHoc, nameof(i.MaLopHoc)); }
        await tx.CommitAsync(ct);
        return new KetQuaChuyenDoi(kh.MaKhachHang, hv.MaHocVien, khMoi, hvCu == null, gd.MaGhiDanh, lop.MaLopHoc, i.TrangThaiThanhToan);
    }
}
