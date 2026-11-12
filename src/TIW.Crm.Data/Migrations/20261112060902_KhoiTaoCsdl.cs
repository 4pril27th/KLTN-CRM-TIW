using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTaoCsdl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "Seq_CoSo");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_GhiDanh");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_HoatDongTriAn");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_HocVien");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_KhachHang");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_KhoaHoc");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_Lead");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_LichSuChamSoc");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_LichSuTriAn");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_LichSuXuLyYeuCau");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_LopHoc");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_NguoiDung");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_YeuCauHoTro");

            migrationBuilder.CreateTable(
                name: "CoSo",
                columns: table => new
                {
                    MaCoSo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    TenCoSo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoSo", x => x.MaCoSo);
                });

            migrationBuilder.CreateTable(
                name: "DanhMucNguonLead",
                columns: table => new
                {
                    TenNguon = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DangSuDung = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhMucNguonLead", x => x.TenNguon);
                });

            migrationBuilder.CreateTable(
                name: "HoatDongTriAn",
                columns: table => new
                {
                    MaHoatDong = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    TenHoatDong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DieuKienApDung = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Đang áp dụng")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoatDongTriAn", x => x.MaHoatDong);
                    table.CheckConstraint("CK_HoatDongTriAn_TrangThai", "[TrangThai] IN (N'Đang áp dụng', N'Tạm dừng')");
                });

            migrationBuilder.CreateTable(
                name: "KhoaHoc",
                columns: table => new
                {
                    MaKhoaHoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    TenKhoaHoc = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DonGia = table.Column<decimal>(type: "decimal(9,0)", precision: 9, scale: 0, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhoaHoc", x => x.MaKhoaHoc);
                    table.CheckConstraint("CK_KhoaHoc_DonGia", "[DonGia] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "VaiTro",
                columns: table => new
                {
                    MaVaiTro = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    TenVaiTro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro", x => x.MaVaiTro);
                });

            migrationBuilder.CreateTable(
                name: "LopHoc",
                columns: table => new
                {
                    MaLopHoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CaHoc = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    NgayTrongTuan = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    NgayBatDau = table.Column<DateTime>(type: "date", nullable: true),
                    SiSoToiDa = table.Column<int>(type: "int", nullable: false, defaultValue: 20),
                    MaKhoaHoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaCoSo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopHoc", x => x.MaLopHoc);
                    table.CheckConstraint("CK_LopHoc_SiSo", "[SiSoToiDa] > 0");
                    table.ForeignKey(
                        name: "FK_LopHoc_CoSo_MaCoSo",
                        column: x => x.MaCoSo,
                        principalTable: "CoSo",
                        principalColumn: "MaCoSo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LopHoc_KhoaHoc_MaKhoaHoc",
                        column: x => x.MaKhoaHoc,
                        principalTable: "KhoaHoc",
                        principalColumn: "MaKhoaHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GioiTinh = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NgaySinh = table.Column<DateTime>(type: "date", nullable: false),
                    TaiKhoan = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    MatKhau = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: false),
                    CCCD = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    SDT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MaVaiTro = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaCoSo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BatBuocDoiMatKhau = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.MaNguoiDung);
                    table.CheckConstraint("CK_NguoiDung_TrangThai", "[TrangThai] IN (N'Hoạt động', N'Đã khóa', N'Ngừng hoạt động')");
                    table.ForeignKey(
                        name: "FK_NguoiDung_CoSo_MaCoSo",
                        column: x => x.MaCoSo,
                        principalTable: "CoSo",
                        principalColumn: "MaCoSo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NguoiDung_VaiTro_MaVaiTro",
                        column: x => x.MaVaiTro,
                        principalTable: "VaiTro",
                        principalColumn: "MaVaiTro",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChiTietLead",
                columns: table => new
                {
                    MaLead = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NguonLead = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    KenhTiepCan = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    DaTungLaKhachHang = table.Column<bool>(type: "bit", nullable: false),
                    DaLamTestDauVao = table.Column<bool>(type: "bit", nullable: false),
                    BandDiemHienTai = table.Column<decimal>(type: "decimal(2,1)", precision: 2, scale: 1, nullable: true),
                    MucTieuBandDiem = table.Column<decimal>(type: "decimal(2,1)", precision: 2, scale: 1, nullable: true),
                    DoiTuong = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Tuoi = table.Column<int>(type: "int", nullable: true),
                    SoNgayDenHanThi = table.Column<int>(type: "int", nullable: true),
                    SoLanTuongTac = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    SoNgayTuLanTuongTacGanNhat = table.Column<int>(type: "int", nullable: true),
                    SoNgayTuKhiTaoLead = table.Column<int>(type: "int", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChiTietLead", x => x.MaLead);
                    table.CheckConstraint("CK_ChiTietLead_BandHienTai", "[BandDiemHienTai] BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_ChiTietLead_DoiTuong", "[DoiTuong] IN (N'Học sinh', N'Sinh viên', N'Người đi làm')");
                    table.CheckConstraint("CK_ChiTietLead_MucTieu", "[MucTieuBandDiem] BETWEEN 0 AND 9");
                    table.CheckConstraint("CK_ChiTietLead_Tuoi", "[Tuoi] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "GhiDanh",
                columns: table => new
                {
                    MaGhiDanh = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NgayDangKy = table.Column<DateTime>(type: "date", nullable: false),
                    TrangThaiThanhToan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaHocVien = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaLopHoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GhiDanh", x => x.MaGhiDanh);
                    table.CheckConstraint("CK_GhiDanh_TrangThaiThanhToan", "[TrangThaiThanhToan] IN (N'Chưa thanh toán', N'Thanh toán một phần', N'Đã thanh toán')");
                    table.ForeignKey(
                        name: "FK_GhiDanh_LopHoc_MaLopHoc",
                        column: x => x.MaLopHoc,
                        principalTable: "LopHoc",
                        principalColumn: "MaLopHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HocVien",
                columns: table => new
                {
                    MaHocVien = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GioiTinh = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NgaySinh = table.Column<DateTime>(type: "date", nullable: false),
                    MaKhachHang = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaCoSo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaLopHoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    SoKhoaDaHoc = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaLead = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HocVien", x => x.MaHocVien);
                    table.CheckConstraint("CK_HocVien_TrangThai", "[TrangThai] IN (N'Đang học', N'Đã hoàn thành', N'Bảo lưu')");
                    table.ForeignKey(
                        name: "FK_HocVien_CoSo_MaCoSo",
                        column: x => x.MaCoSo,
                        principalTable: "CoSo",
                        principalColumn: "MaCoSo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HocVien_LopHoc_MaLopHoc",
                        column: x => x.MaLopHoc,
                        principalTable: "LopHoc",
                        principalColumn: "MaLopHoc",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KhachHang",
                columns: table => new
                {
                    MaKhachHang = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GioiTinh = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SDT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    CCCD = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    QuanHeVoiHocVien = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    MaLead = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    NgayDangKyLanDau = table.Column<DateTime>(type: "date", nullable: false),
                    SoKhoaHocDaDK = table.Column<int>(type: "int", nullable: false),
                    HangThanhVien = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KhachHang", x => x.MaKhachHang);
                    table.CheckConstraint("CK_KhachHang_Hang", "[HangThanhVien] IN (N'Thường', N'Thân thiết', N'VIP')");
                });

            migrationBuilder.CreateTable(
                name: "Lead",
                columns: table => new
                {
                    MaLead = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GioiTinh = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    SDT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    HoTenHocVien = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NgaySinhHocVien = table.Column<DateTime>(type: "date", nullable: true),
                    ThoiHanThi = table.Column<DateTime>(type: "date", nullable: true),
                    DiemDuDoan = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: true),
                    NgayDuDoan = table.Column<DateTime>(type: "datetime", nullable: true),
                    PhienBanModel = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaCoSo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaKhachHang = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lead", x => x.MaLead);
                    table.CheckConstraint("CK_Lead_DiemDuDoan", "[DiemDuDoan] IS NULL OR ([DiemDuDoan] >= 0 AND [DiemDuDoan] <= 1)");
                    table.CheckConstraint("CK_Lead_TrangThai", "[TrangThai] IN (N'Mới', N'Đang tư vấn', N'Đã hẹn test', N'Đã chuyển đổi', N'Rời bỏ')");
                    table.ForeignKey(
                        name: "FK_Lead_CoSo_MaCoSo",
                        column: x => x.MaCoSo,
                        principalTable: "CoSo",
                        principalColumn: "MaCoSo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lead_KhachHang_MaKhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "KhachHang",
                        principalColumn: "MaKhachHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lead_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LichSuTriAn",
                columns: table => new
                {
                    MaLichSuTriAn = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaKhachHang = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaHoatDong = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NgayThucHien = table.Column<DateTime>(type: "date", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuTriAn", x => x.MaLichSuTriAn);
                    table.ForeignKey(
                        name: "FK_LichSuTriAn_HoatDongTriAn_MaHoatDong",
                        column: x => x.MaHoatDong,
                        principalTable: "HoatDongTriAn",
                        principalColumn: "MaHoatDong",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuTriAn_KhachHang_MaKhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "KhachHang",
                        principalColumn: "MaKhachHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuTriAn_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "YeuCauHoTro",
                columns: table => new
                {
                    MaYeuCau = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaKhachHang = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()"),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Mới"),
                    NgayGiaiQuyet = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauHoTro", x => x.MaYeuCau);
                    table.CheckConstraint("CK_YeuCauHoTro_NgayGiaiQuyet", "[NgayGiaiQuyet] IS NULL OR [NgayGiaiQuyet] >= [NgayTao]");
                    table.CheckConstraint("CK_YeuCauHoTro_TrangThai", "[TrangThai] IN (N'Mới', N'Đang xử lý', N'Đã giải quyết')");
                    table.ForeignKey(
                        name: "FK_YeuCauHoTro_KhachHang_MaKhachHang",
                        column: x => x.MaKhachHang,
                        principalTable: "KhachHang",
                        principalColumn: "MaKhachHang",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_YeuCauHoTro_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LichSuChamSoc",
                columns: table => new
                {
                    MaLichSuChamSoc = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaLead = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NgayTuongTac = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()"),
                    HinhThuc = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KetQua = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuChamSoc", x => x.MaLichSuChamSoc);
                    table.CheckConstraint("CK_LichSuChamSoc_HinhThuc", "[HinhThuc] IN (N'Gọi điện', N'Nhắn tin', N'Gặp trực tiếp')");
                    table.ForeignKey(
                        name: "FK_LichSuChamSoc_Lead_MaLead",
                        column: x => x.MaLead,
                        principalTable: "Lead",
                        principalColumn: "MaLead",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuChamSoc_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LichSuXuLyYeuCau",
                columns: table => new
                {
                    MaLichSuXuLyYeuCau = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaYeuCau = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()"),
                    TrangThaiMoi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuXuLyYeuCau", x => x.MaLichSuXuLyYeuCau);
                    table.CheckConstraint("CK_LichSuXuLyYeuCau_TrangThaiMoi", "[TrangThaiMoi] IN (N'Đang xử lý', N'Đã giải quyết')");
                    table.ForeignKey(
                        name: "FK_LichSuXuLyYeuCau_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LichSuXuLyYeuCau_YeuCauHoTro_MaYeuCau",
                        column: x => x.MaYeuCau,
                        principalTable: "YeuCauHoTro",
                        principalColumn: "MaYeuCau",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GhiDanh_MaHocVien_MaLopHoc",
                table: "GhiDanh",
                columns: new[] { "MaHocVien", "MaLopHoc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GhiDanh_MaLopHoc",
                table: "GhiDanh",
                column: "MaLopHoc");

            migrationBuilder.CreateIndex(
                name: "IX_HocVien_MaCoSo",
                table: "HocVien",
                column: "MaCoSo");

            migrationBuilder.CreateIndex(
                name: "IX_HocVien_MaKhachHang",
                table: "HocVien",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_HocVien_MaLead",
                table: "HocVien",
                column: "MaLead",
                unique: true,
                filter: "[MaLead] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HocVien_MaLopHoc",
                table: "HocVien",
                column: "MaLopHoc");

            migrationBuilder.CreateIndex(
                name: "IX_KhachHang_CCCD",
                table: "KhachHang",
                column: "CCCD",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KhachHang_MaLead",
                table: "KhachHang",
                column: "MaLead",
                unique: true,
                filter: "[MaLead] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KhachHang_SDT",
                table: "KhachHang",
                column: "SDT");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_MaCoSo_NgayTao",
                table: "Lead",
                columns: new[] { "MaCoSo", "NgayTao" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_MaKhachHang",
                table: "Lead",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_MaNguoiDung_TrangThai",
                table: "Lead",
                columns: new[] { "MaNguoiDung", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_Lead_SDT",
                table: "Lead",
                column: "SDT",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LichSuChamSoc_MaLead_NgayTuongTac",
                table: "LichSuChamSoc",
                columns: new[] { "MaLead", "NgayTuongTac" });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuChamSoc_MaNguoiDung",
                table: "LichSuChamSoc",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTriAn_MaHoatDong",
                table: "LichSuTriAn",
                column: "MaHoatDong");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTriAn_MaKhachHang_NgayThucHien",
                table: "LichSuTriAn",
                columns: new[] { "MaKhachHang", "NgayThucHien" });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTriAn_MaNguoiDung",
                table: "LichSuTriAn",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuXuLyYeuCau_MaNguoiDung",
                table: "LichSuXuLyYeuCau",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuXuLyYeuCau_MaYeuCau_NgayXuLy",
                table: "LichSuXuLyYeuCau",
                columns: new[] { "MaYeuCau", "NgayXuLy" });

            migrationBuilder.CreateIndex(
                name: "IX_LopHoc_MaCoSo",
                table: "LopHoc",
                column: "MaCoSo");

            migrationBuilder.CreateIndex(
                name: "IX_LopHoc_MaKhoaHoc",
                table: "LopHoc",
                column: "MaKhoaHoc");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_CCCD",
                table: "NguoiDung",
                column: "CCCD",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_MaCoSo",
                table: "NguoiDung",
                column: "MaCoSo");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_MaVaiTro",
                table: "NguoiDung",
                column: "MaVaiTro");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_SDT",
                table: "NguoiDung",
                column: "SDT",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_TaiKhoan",
                table: "NguoiDung",
                column: "TaiKhoan",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHoTro_MaKhachHang",
                table: "YeuCauHoTro",
                column: "MaKhachHang");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHoTro_MaNguoiDung",
                table: "YeuCauHoTro",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHoTro_TrangThai_NgayTao",
                table: "YeuCauHoTro",
                columns: new[] { "TrangThai", "NgayTao" });

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietLead_Lead_MaLead",
                table: "ChiTietLead",
                column: "MaLead",
                principalTable: "Lead",
                principalColumn: "MaLead",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_GhiDanh_HocVien_MaHocVien",
                table: "GhiDanh",
                column: "MaHocVien",
                principalTable: "HocVien",
                principalColumn: "MaHocVien",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_HocVien_KhachHang_MaKhachHang",
                table: "HocVien",
                column: "MaKhachHang",
                principalTable: "KhachHang",
                principalColumn: "MaKhachHang",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_HocVien_Lead_MaLead",
                table: "HocVien",
                column: "MaLead",
                principalTable: "Lead",
                principalColumn: "MaLead",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KhachHang_Lead_MaLead",
                table: "KhachHang",
                column: "MaLead",
                principalTable: "Lead",
                principalColumn: "MaLead",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KhachHang_Lead_MaLead",
                table: "KhachHang");

            migrationBuilder.DropTable(
                name: "ChiTietLead");

            migrationBuilder.DropTable(
                name: "DanhMucNguonLead");

            migrationBuilder.DropTable(
                name: "GhiDanh");

            migrationBuilder.DropTable(
                name: "LichSuChamSoc");

            migrationBuilder.DropTable(
                name: "LichSuTriAn");

            migrationBuilder.DropTable(
                name: "LichSuXuLyYeuCau");

            migrationBuilder.DropTable(
                name: "HocVien");

            migrationBuilder.DropTable(
                name: "HoatDongTriAn");

            migrationBuilder.DropTable(
                name: "YeuCauHoTro");

            migrationBuilder.DropTable(
                name: "LopHoc");

            migrationBuilder.DropTable(
                name: "KhoaHoc");

            migrationBuilder.DropTable(
                name: "Lead");

            migrationBuilder.DropTable(
                name: "KhachHang");

            migrationBuilder.DropTable(
                name: "NguoiDung");

            migrationBuilder.DropTable(
                name: "CoSo");

            migrationBuilder.DropTable(
                name: "VaiTro");

            migrationBuilder.DropSequence(
                name: "Seq_CoSo");

            migrationBuilder.DropSequence(
                name: "Seq_GhiDanh");

            migrationBuilder.DropSequence(
                name: "Seq_HoatDongTriAn");

            migrationBuilder.DropSequence(
                name: "Seq_HocVien");

            migrationBuilder.DropSequence(
                name: "Seq_KhachHang");

            migrationBuilder.DropSequence(
                name: "Seq_KhoaHoc");

            migrationBuilder.DropSequence(
                name: "Seq_Lead");

            migrationBuilder.DropSequence(
                name: "Seq_LichSuChamSoc");

            migrationBuilder.DropSequence(
                name: "Seq_LichSuTriAn");

            migrationBuilder.DropSequence(
                name: "Seq_LichSuXuLyYeuCau");

            migrationBuilder.DropSequence(
                name: "Seq_LopHoc");

            migrationBuilder.DropSequence(
                name: "Seq_NguoiDung");

            migrationBuilder.DropSequence(
                name: "Seq_YeuCauHoTro");
        }
    }
}
