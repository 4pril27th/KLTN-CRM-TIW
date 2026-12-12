using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <inheritdoc />
    public partial class TrangThaiNguoiDungDangHoatDong : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_NguoiDung_TrangThai",
                table: "NguoiDung");

            // UAT_31: tài khoản mới hiển thị trạng thái "Đang hoạt động"
            migrationBuilder.Sql("UPDATE [NguoiDung] SET [TrangThai] = N'Đang hoạt động' WHERE [TrangThai] = N'Hoạt động'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_NguoiDung_TrangThai",
                table: "NguoiDung",
                sql: "[TrangThai] IN (N'Đang hoạt động', N'Đã khóa', N'Ngừng hoạt động')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_NguoiDung_TrangThai",
                table: "NguoiDung");

            migrationBuilder.Sql("UPDATE [NguoiDung] SET [TrangThai] = N'Hoạt động' WHERE [TrangThai] = N'Đang hoạt động'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_NguoiDung_TrangThai",
                table: "NguoiDung",
                sql: "[TrangThai] IN (N'Hoạt động', N'Đã khóa', N'Ngừng hoạt động')");
        }
    }
}
