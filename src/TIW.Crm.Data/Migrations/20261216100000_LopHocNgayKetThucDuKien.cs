using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <inheritdoc />
    public partial class LopHocNgayKetThucDuKien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayKetThucDuKien",
                table: "LopHoc",
                type: "date",
                nullable: true);

            // lớp đã có: ngày dự kiến kết thúc = ngày khai giảng + 12 tuần (thời lượng khóa học mặc định)
            migrationBuilder.Sql("UPDATE LopHoc SET NgayKetThucDuKien = DATEADD(day, 84, NgayBatDau) WHERE NgayBatDau IS NOT NULL;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LopHoc_NgayKetThuc",
                table: "LopHoc",
                sql: "[NgayKetThucDuKien] IS NULL OR [NgayKetThucDuKien] > [NgayBatDau]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LopHoc_NgayKetThuc",
                table: "LopHoc");

            migrationBuilder.DropColumn(
                name: "NgayKetThucDuKien",
                table: "LopHoc");
        }
    }
}
