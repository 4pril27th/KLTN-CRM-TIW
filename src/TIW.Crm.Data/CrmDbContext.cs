using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Data;

/// <summary>Tầng dữ liệu (Data Layer) - ánh xạ đúng thiết kế CSDL mục 3.3 của khóa luận.</summary>
public class CrmDbContext(DbContextOptions<CrmDbContext> options) : DbContext(options)
{
    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<CoSo> CoSos => Set<CoSo>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<ChiTietLead> ChiTietLeads => Set<ChiTietLead>();
    public DbSet<LichSuChamSoc> LichSuChamSocs => Set<LichSuChamSoc>();
    public DbSet<DanhMucNguonLead> DanhMucNguonLeads => Set<DanhMucNguonLead>();
    public DbSet<KhoaHoc> KhoaHocs => Set<KhoaHoc>();
    public DbSet<LopHoc> LopHocs => Set<LopHoc>();
    public DbSet<GhiDanh> GhiDanhs => Set<GhiDanh>();
    public DbSet<KhachHang> KhachHangs => Set<KhachHang>();
    public DbSet<HocVien> HocViens => Set<HocVien>();
    public DbSet<YeuCauHoTro> YeuCauHoTros => Set<YeuCauHoTro>();
    public DbSet<LichSuXuLyYeuCau> LichSuXuLyYeuCaus => Set<LichSuXuLyYeuCau>();
    public DbSet<HoatDongTriAn> HoatDongTriAns => Set<HoatDongTriAn>();
    public DbSet<LichSuTriAn> LichSuTriAns => Set<LichSuTriAn>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        foreach (var loai in LoaiMa.TatCa)
            b.HasSequence<int>(loai.TenSequence).StartsAt(1).IncrementsBy(1);

        b.Entity<VaiTro>(e =>
        {
            e.ToTable("VaiTro");
            e.HasKey(x => x.MaVaiTro);
            Ma(e.Property(x => x.MaVaiTro));
            e.Property(x => x.TenVaiTro).HasMaxLength(50).IsRequired();
        });

        b.Entity<CoSo>(e =>
        {
            e.ToTable("CoSo");
            e.HasKey(x => x.MaCoSo);
            Ma(e.Property(x => x.MaCoSo));
            e.Property(x => x.TenCoSo).HasMaxLength(100).IsRequired();
            e.Property(x => x.DiaChi).HasMaxLength(255).IsRequired();
        });

        b.Entity<NguoiDung>(e =>
        {
            e.ToTable("NguoiDung", t => t.HasCheckConstraint("CK_NguoiDung_TrangThai",
                "[TrangThai] IN (N'Đang hoạt động', N'Đã khóa', N'Ngừng hoạt động')"));
            e.HasKey(x => x.MaNguoiDung);
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.HoTen).HasMaxLength(30).IsRequired();
            e.Property(x => x.GioiTinh).HasMaxLength(10).IsRequired();
            e.Property(x => x.NgaySinh).HasColumnType("date");
            e.Property(x => x.TaiKhoan).HasMaxLength(20).IsUnicode(false).IsRequired();
            e.Property(x => x.MatKhau).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(x => x.CCCD).HasMaxLength(12).IsUnicode(false).IsRequired();
            e.Property(x => x.SDT).HasMaxLength(15).IsUnicode(false).IsRequired();
            e.Property(x => x.DiaChi).HasMaxLength(255).IsRequired();
            Ma(e.Property(x => x.MaVaiTro));
            Ma(e.Property(x => x.MaCoSo));
            e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.TaiKhoan).IsUnique();
            e.HasIndex(x => x.SDT).IsUnique();
            e.HasIndex(x => x.CCCD).IsUnique();
            e.HasOne(x => x.VaiTro).WithMany(v => v.NguoiDungs).HasForeignKey(x => x.MaVaiTro);
            e.HasOne(x => x.CoSo).WithMany().HasForeignKey(x => x.MaCoSo);
        });

        b.Entity<Lead>(e =>
        {
            e.ToTable("Lead", t =>
            {
                t.HasCheckConstraint("CK_Lead_TrangThai",
                    "[TrangThai] IN (N'Mới', N'Đang tư vấn', N'Đã hẹn test', N'Đã chuyển đổi', N'Rời bỏ')");
                t.HasCheckConstraint("CK_Lead_DiemDuDoan", "[DiemDuDoan] IS NULL OR ([DiemDuDoan] >= 0 AND [DiemDuDoan] <= 1)");
            });
            e.HasKey(x => x.MaLead);
            Ma(e.Property(x => x.MaLead));
            e.Property(x => x.HoTen).HasMaxLength(30).IsRequired();
            e.Property(x => x.GioiTinh).HasMaxLength(10);
            e.Property(x => x.SDT).HasMaxLength(15).IsUnicode(false).IsRequired();
            e.Property(x => x.HoTenHocVien).HasMaxLength(30);
            e.Property(x => x.NgaySinhHocVien).HasColumnType("date");
            e.Property(x => x.ThoiHanThi).HasColumnType("date");
            e.Property(x => x.DiemDuDoan).HasPrecision(4, 2);
            e.Property(x => x.NgayDuDoan).HasColumnType("datetime");
            e.Property(x => x.PhienBanModel).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            Ma(e.Property(x => x.MaNguoiDung));
            Ma(e.Property(x => x.MaCoSo));
            Ma(e.Property(x => x.MaKhachHang), required: false);
            e.Property(x => x.NgayTao).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
            Ma(e.Property(x => x.MaKhoaHoc), required: false);
            Ma(e.Property(x => x.MaLopHoc), required: false);
            // chống nhập trùng: một SĐT chỉ có tối đa một lead ĐANG XỬ LÝ; lead đã kết thúc được phép đăng ký lại bằng lead mới
            e.HasIndex(x => x.SDT).IsUnique().HasFilter("[TrangThai] IN (N'Mới', N'Đang tư vấn', N'Đã hẹn test')");
            e.HasIndex(x => new { x.MaNguoiDung, x.TrangThai });
            e.HasIndex(x => new { x.MaCoSo, x.NgayTao });
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
            e.HasOne(x => x.CoSo).WithMany().HasForeignKey(x => x.MaCoSo);
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.MaKhachHang);
            e.HasOne(x => x.KhoaHoc).WithMany().HasForeignKey(x => x.MaKhoaHoc);
            e.HasOne(x => x.LopHoc).WithMany().HasForeignKey(x => x.MaLopHoc);
            e.HasOne(x => x.ChiTiet).WithOne(c => c.Lead).HasForeignKey<ChiTietLead>(c => c.MaLead);
        });

        b.Entity<ChiTietLead>(e =>
        {
            e.ToTable("ChiTietLead", t =>
            {
                t.HasCheckConstraint("CK_ChiTietLead_BandHienTai", "[BandDiemHienTai] BETWEEN 0 AND 9");
                t.HasCheckConstraint("CK_ChiTietLead_MucTieu", "[MucTieuBandDiem] BETWEEN 0 AND 9");
                t.HasCheckConstraint("CK_ChiTietLead_DoiTuong", "[DoiTuong] IN (N'Học sinh', N'Sinh viên', N'Người đi làm')");
                t.HasCheckConstraint("CK_ChiTietLead_Tuoi", "[Tuoi] >= 0");
                t.HasCheckConstraint("CK_ChiTietLead_LienLac", "[SoNgayTuLanLienLacDuocGanNhat] >= 0 AND [SoLanKhongNgheMayLienTiep] >= 0");
            });
            e.HasKey(x => x.MaLead);
            Ma(e.Property(x => x.MaLead));
            e.Property(x => x.NguonLead).HasMaxLength(30).IsRequired();
            e.Property(x => x.KenhTiepCan).HasMaxLength(30);
            e.Property(x => x.BandDiemHienTai).HasPrecision(2, 1);
            e.Property(x => x.MucTieuBandDiem).HasPrecision(2, 1);
            e.Property(x => x.DoiTuong).HasMaxLength(30).IsRequired();
            e.Property(x => x.SoLanTuongTac).HasDefaultValue(0);
            e.Property(x => x.KhachHangQuayLai).HasDefaultValue(false);
            e.Property(x => x.SoNgayTuLanLienLacDuocGanNhat).HasDefaultValue(0);
            e.Property(x => x.SoLanKhongNgheMayLienTiep).HasDefaultValue(0);
            e.Property(x => x.NgayCapNhat).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
        });

        b.Entity<LichSuChamSoc>(e =>
        {
            e.ToTable("LichSuChamSoc", t => t.HasCheckConstraint("CK_LichSuChamSoc_HinhThuc",
                "[HinhThuc] IN (N'Gọi điện', N'Nhắn tin', N'Gặp trực tiếp')"));
            e.HasKey(x => x.MaLichSuChamSoc);
            Ma(e.Property(x => x.MaLichSuChamSoc));
            Ma(e.Property(x => x.MaLead));
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.NgayTuongTac).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
            e.Property(x => x.HinhThuc).HasMaxLength(30).IsRequired();
            e.Property(x => x.KetQua).HasMaxLength(100);
            e.HasIndex(x => new { x.MaLead, x.NgayTuongTac });       // lịch sử theo thời gian, lần tương tác gần nhất
            e.HasOne(x => x.Lead).WithMany(l => l.LichSuChamSocs).HasForeignKey(x => x.MaLead);
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
        });

        b.Entity<DanhMucNguonLead>(e =>
        {
            e.ToTable("DanhMucNguonLead");
            e.HasKey(x => x.TenNguon);
            e.Property(x => x.TenNguon).HasMaxLength(30);
        });

        b.Entity<KhoaHoc>(e =>
        {
            e.ToTable("KhoaHoc", t => t.HasCheckConstraint("CK_KhoaHoc_DonGia", "[DonGia] >= 0"));
            e.HasKey(x => x.MaKhoaHoc);
            Ma(e.Property(x => x.MaKhoaHoc));
            e.Property(x => x.TenKhoaHoc).HasMaxLength(50).IsRequired();
            e.Property(x => x.DonGia).HasPrecision(9, 0);
        });

        b.Entity<LopHoc>(e =>
        {
            e.ToTable("LopHoc", t =>
            {
                t.HasCheckConstraint("CK_LopHoc_SiSo", "[SiSoToiDa] > 0");
                t.HasCheckConstraint("CK_LopHoc_SiSoHienTai", "[SiSo] >= 0 AND [SiSo] <= [SiSoToiDa]");
                t.HasCheckConstraint("CK_LopHoc_NgayKetThuc", "[NgayKetThucDuKien] IS NULL OR [NgayKetThucDuKien] > [NgayBatDau]");
            });
            e.HasKey(x => x.MaLopHoc);
            Ma(e.Property(x => x.MaLopHoc));
            e.Property(x => x.CaHoc).HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.NgayTrongTuan).HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.NgayBatDau).HasColumnType("date");
            e.Property(x => x.NgayKetThucDuKien).HasColumnType("date");
            e.Property(x => x.SiSo).HasDefaultValue(0).IsConcurrencyToken();   // hai lượt ghi danh cùng lúc vào chỗ cuối: lượt sau bị từ chối
            e.Property(x => x.SiSoToiDa).HasDefaultValue(20);
            Ma(e.Property(x => x.MaKhoaHoc));
            Ma(e.Property(x => x.MaCoSo));
            e.HasOne(x => x.KhoaHoc).WithMany(k => k.LopHocs).HasForeignKey(x => x.MaKhoaHoc);
            e.HasOne(x => x.CoSo).WithMany().HasForeignKey(x => x.MaCoSo);
        });

        b.Entity<GhiDanh>(e =>
        {
            e.ToTable("GhiDanh", t => t.HasCheckConstraint("CK_GhiDanh_TrangThaiThanhToan",
                "[TrangThaiThanhToan] IN (N'Đã thanh toán')"));   // chỉ ghi danh khi đã thanh toán toàn bộ học phí
            e.HasKey(x => x.MaGhiDanh);
            Ma(e.Property(x => x.MaGhiDanh));
            e.Property(x => x.NgayDangKy).HasColumnType("date");
            e.Property(x => x.TrangThaiThanhToan).HasMaxLength(20).IsRequired().HasDefaultValue("Đã thanh toán");
            Ma(e.Property(x => x.MaHocVien));
            Ma(e.Property(x => x.MaLopHoc));
            e.HasIndex(x => new { x.MaHocVien, x.MaLopHoc }).IsUnique();   // một học viên ghi danh một lớp một lần
            e.HasOne(x => x.HocVien).WithMany(h => h.GhiDanhs).HasForeignKey(x => x.MaHocVien);
            e.HasOne(x => x.LopHoc).WithMany(l => l.GhiDanhs).HasForeignKey(x => x.MaLopHoc);
        });

        b.Entity<KhachHang>(e =>
        {
            e.ToTable("KhachHang", t => t.HasCheckConstraint("CK_KhachHang_Hang",
                "[HangThanhVien] IN (N'Thường', N'Thân thiết', N'VIP')"));
            e.HasKey(x => x.MaKhachHang);
            Ma(e.Property(x => x.MaKhachHang));
            e.Property(x => x.HoTen).HasMaxLength(30).IsRequired();
            e.Property(x => x.GioiTinh).HasMaxLength(10).IsRequired();
            e.Property(x => x.SDT).HasMaxLength(15).IsUnicode(false).IsRequired();
            e.Property(x => x.CCCD).HasMaxLength(12).IsUnicode(false).IsRequired();
            e.Property(x => x.QuanHeVoiHocVien).HasMaxLength(15);
            Ma(e.Property(x => x.MaLead), required: false);
            e.Property(x => x.NgayDangKyLanDau).HasColumnType("date");
            e.Property(x => x.HangThanhVien).HasMaxLength(10).IsRequired();
            e.Property(x => x.DiaChi).HasMaxLength(255);
            e.HasIndex(x => x.CCCD).IsUnique();
            e.HasIndex(x => x.SDT);
            e.HasIndex(x => x.MaLead).IsUnique().HasFilter("[MaLead] IS NOT NULL");
            e.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.MaLead);
        });

        b.Entity<HocVien>(e =>
        {
            e.ToTable("HocVien", t =>
            {
                t.HasCheckConstraint("CK_HocVien_TrangThai", "[TrangThai] IN (N'Đang học', N'Đã hoàn thành', N'Bảo lưu')");
                t.HasCheckConstraint("CK_HocVien_Band", "[BandDiemHienTai] BETWEEN 0 AND 9");
            });
            e.HasKey(x => x.MaHocVien);
            Ma(e.Property(x => x.MaHocVien));
            e.Property(x => x.HoTen).HasMaxLength(30).IsRequired();
            e.Property(x => x.GioiTinh).HasMaxLength(10).IsRequired();
            e.Property(x => x.NgaySinh).HasColumnType("date");
            Ma(e.Property(x => x.MaKhachHang));
            Ma(e.Property(x => x.MaCoSo));
            Ma(e.Property(x => x.MaLopHoc));
            e.Property(x => x.BandDiemHienTai).HasPrecision(2, 1);
            e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            Ma(e.Property(x => x.MaLead), required: false);
            e.HasIndex(x => x.MaLead).IsUnique().HasFilter("[MaLead] IS NOT NULL");
            e.HasOne(x => x.KhachHang).WithMany(k => k.HocViens).HasForeignKey(x => x.MaKhachHang);
            e.HasOne(x => x.CoSo).WithMany().HasForeignKey(x => x.MaCoSo);
            e.HasOne(x => x.LopHoc).WithMany().HasForeignKey(x => x.MaLopHoc);
            e.HasOne(x => x.Lead).WithMany().HasForeignKey(x => x.MaLead);
        });

        b.Entity<YeuCauHoTro>(e =>
        {
            e.ToTable("YeuCauHoTro", t =>
            {
                t.HasCheckConstraint("CK_YeuCauHoTro_TrangThai", "[TrangThai] IN (N'Mới', N'Đang xử lý', N'Đã giải quyết')");
                t.HasCheckConstraint("CK_YeuCauHoTro_NgayGiaiQuyet", "[NgayGiaiQuyet] IS NULL OR [NgayGiaiQuyet] >= [NgayTao]");
            });
            e.HasKey(x => x.MaYeuCau);
            Ma(e.Property(x => x.MaYeuCau));
            Ma(e.Property(x => x.MaKhachHang));
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.NgayTao).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
            e.Property(x => x.TrangThai).HasMaxLength(20).HasDefaultValue("Mới").IsRequired();
            e.Property(x => x.NgayGiaiQuyet).HasColumnType("datetime");
            e.HasIndex(x => new { x.TrangThai, x.NgayTao });
            e.HasIndex(x => new { x.MaNguoiDung, x.TrangThai });     // danh sách yêu cầu của từng nhân viên CSKH
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.MaKhachHang);
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
        });

        b.Entity<LichSuXuLyYeuCau>(e =>
        {
            e.ToTable("LichSuXuLyYeuCau", t => t.HasCheckConstraint("CK_LichSuXuLyYeuCau_TrangThaiMoi",
                "[TrangThaiMoi] IN (N'Đang xử lý', N'Đã giải quyết')"));
            e.HasKey(x => x.MaLichSuXuLyYeuCau);
            Ma(e.Property(x => x.MaLichSuXuLyYeuCau));
            Ma(e.Property(x => x.MaYeuCau));
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.NgayXuLy).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
            e.Property(x => x.TrangThaiMoi).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.MaYeuCau, x.NgayXuLy });
            e.HasOne(x => x.YeuCau).WithMany(y => y.LichSuXuLys).HasForeignKey(x => x.MaYeuCau);
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
        });

        b.Entity<HoatDongTriAn>(e =>
        {
            e.ToTable("HoatDongTriAn", t => t.HasCheckConstraint("CK_HoatDongTriAn_TrangThai",
                "[TrangThai] IN (N'Đang áp dụng', N'Tạm dừng')"));
            e.HasKey(x => x.MaHoatDong);
            Ma(e.Property(x => x.MaHoatDong));
            e.Property(x => x.TenHoatDong).HasMaxLength(100).IsRequired();
            e.Property(x => x.DieuKienApDung).HasMaxLength(255).IsRequired();
            e.Property(x => x.MoTa).HasMaxLength(255);
            e.Property(x => x.TrangThai).HasMaxLength(20).HasDefaultValue("Đang áp dụng").IsRequired();
        });

        b.Entity<LichSuTriAn>(e =>
        {
            e.ToTable("LichSuTriAn");
            e.HasKey(x => x.MaLichSuTriAn);
            Ma(e.Property(x => x.MaLichSuTriAn));
            Ma(e.Property(x => x.MaKhachHang));
            Ma(e.Property(x => x.MaHoatDong));
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.NgayThucHien).HasColumnType("date");
            e.HasIndex(x => new { x.MaKhachHang, x.NgayThucHien });   // lần tri ân gần nhất của khách hàng
            e.HasOne(x => x.KhachHang).WithMany().HasForeignKey(x => x.MaKhachHang);
            e.HasOne(x => x.HoatDong).WithMany().HasForeignKey(x => x.MaHoatDong);
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
        });

        b.Entity<ThongBao>(e =>
        {
            e.ToTable("ThongBao");
            e.HasKey(x => x.MaThongBao);
            Ma(e.Property(x => x.MaThongBao));
            Ma(e.Property(x => x.MaNguoiDung));
            e.Property(x => x.NoiDung).HasMaxLength(255).IsRequired();
            e.Property(x => x.LienKet).HasMaxLength(255).IsUnicode(false);
            e.Property(x => x.NgayTao).HasColumnType("datetime").HasDefaultValueSql("GETDATE()");
            e.HasIndex(x => new { x.MaNguoiDung, x.DaDoc, x.NgayTao });   // thông báo chưa đọc mới nhất của một người
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung);
        });

        // Toàn bộ khóa ngoại dùng NO ACTION: không xóa dây chuyền, bảo toàn lịch sử (mục 3.3.3)
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static void Ma(PropertyBuilder<string> p) => p.HasMaxLength(10).IsUnicode(false).IsRequired();
    private static void Ma(PropertyBuilder<string?> p, bool required) => p.HasMaxLength(10).IsUnicode(false).IsRequired(required);
}
