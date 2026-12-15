using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <inheritdoc />
    public partial class BoSungThanhToanDieuChuyenThongBao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YeuCauHoTro_MaNguoiDung",
                table: "YeuCauHoTro");

            migrationBuilder.DropIndex(
                name: "IX_Lead_SDT",
                table: "Lead");

            migrationBuilder.CreateSequence<int>(
                name: "Seq_ThongBao");

            migrationBuilder.AlterColumn<string>(
                name: "MaNguoiDung",
                table: "YeuCauHoTro",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(10)",
                oldUnicode: false,
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SiSo",
                table: "LopHoc",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MaKhoaHoc",
                table: "Lead",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaLopHoc",
                table: "Lead",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BandDiemHienTai",
                table: "HocVien",
                type: "decimal(2,1)",
                precision: 2,
                scale: 1,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ThongBao",
                columns: table => new
                {
                    MaThongBao = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MaNguoiDung = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    LienKet = table.Column<string>(type: "varchar(255)", unicode: false, maxLength: 255, nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime", nullable: false, defaultValueSql: "GETDATE()"),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBao", x => x.MaThongBao);
                    table.ForeignKey(
                        name: "FK_ThongBao_NguoiDung_MaNguoiDung",
                        column: x => x.MaNguoiDung,
                        principalTable: "NguoiDung",
                        principalColumn: "MaNguoiDung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHoTro_MaNguoiDung_TrangThai",
                table: "YeuCauHoTro",
                columns: new[] { "MaNguoiDung", "TrangThai" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LopHoc_SiSoHienTai",
                table: "LopHoc",
                sql: "[SiSo] >= 0 AND [SiSo] <= [SiSoToiDa]");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_MaKhoaHoc",
                table: "Lead",
                column: "MaKhoaHoc");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_MaLopHoc",
                table: "Lead",
                column: "MaLopHoc");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_SDT",
                table: "Lead",
                column: "SDT",
                unique: true,
                filter: "[TrangThai] IN (N'Mới', N'Đang tư vấn', N'Đã hẹn test')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_HocVien_Band",
                table: "HocVien",
                sql: "[BandDiemHienTai] BETWEEN 0 AND 9");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_MaNguoiDung_DaDoc_NgayTao",
                table: "ThongBao",
                columns: new[] { "MaNguoiDung", "DaDoc", "NgayTao" });

            migrationBuilder.AddForeignKey(
                name: "FK_Lead_KhoaHoc_MaKhoaHoc",
                table: "Lead",
                column: "MaKhoaHoc",
                principalTable: "KhoaHoc",
                principalColumn: "MaKhoaHoc",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Lead_LopHoc_MaLopHoc",
                table: "Lead",
                column: "MaLopHoc",
                principalTable: "LopHoc",
                principalColumn: "MaLopHoc",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lead_KhoaHoc_MaKhoaHoc",
                table: "Lead");

            migrationBuilder.DropForeignKey(
                name: "FK_Lead_LopHoc_MaLopHoc",
                table: "Lead");

            migrationBuilder.DropTable(
                name: "ThongBao");

            migrationBuilder.DropIndex(
                name: "IX_YeuCauHoTro_MaNguoiDung_TrangThai",
                table: "YeuCauHoTro");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LopHoc_SiSoHienTai",
                table: "LopHoc");

            migrationBuilder.DropIndex(
                name: "IX_Lead_MaKhoaHoc",
                table: "Lead");

            migrationBuilder.DropIndex(
                name: "IX_Lead_MaLopHoc",
                table: "Lead");

            migrationBuilder.DropIndex(
                name: "IX_Lead_SDT",
                table: "Lead");

            migrationBuilder.DropCheckConstraint(
                name: "CK_HocVien_Band",
                table: "HocVien");

            migrationBuilder.DropColumn(
                name: "SiSo",
                table: "LopHoc");

            migrationBuilder.DropColumn(
                name: "MaKhoaHoc",
                table: "Lead");

            migrationBuilder.DropColumn(
                name: "MaLopHoc",
                table: "Lead");

            migrationBuilder.DropColumn(
                name: "BandDiemHienTai",
                table: "HocVien");

            migrationBuilder.DropSequence(
                name: "Seq_ThongBao");

            migrationBuilder.AlterColumn<string>(
                name: "MaNguoiDung",
                table: "YeuCauHoTro",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(10)",
                oldUnicode: false,
                oldMaxLength: 10);

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauHoTro_MaNguoiDung",
                table: "YeuCauHoTro",
                column: "MaNguoiDung");

            migrationBuilder.CreateIndex(
                name: "IX_Lead_SDT",
                table: "Lead",
                column: "SDT",
                unique: true);
        }
    }
}
