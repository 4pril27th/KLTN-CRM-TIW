using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <summary>
    /// Bỏ hình thức thanh toán một phần: các lượt ghi danh "Thanh toán một phần" được cập nhật thành "Đã thanh toán" (thanh toán toàn bộ),
    /// ràng buộc trạng thái thanh toán chỉ còn "Chưa thanh toán" / "Đã thanh toán".
    /// </summary>
    public partial class BoThanhToanMotPhan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh");

            migrationBuilder.Sql("UPDATE [GhiDanh] SET [TrangThaiThanhToan] = N'Đã thanh toán' WHERE [TrangThaiThanhToan] = N'Thanh toán một phần';");
            migrationBuilder.Sql("UPDATE [ThongBao] SET [NoiDung] = REPLACE([NoiDung], N'(thanh toán một phần)', N'(đã thanh toán)') WHERE [NoiDung] LIKE N'%(thanh toán một phần)%';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh",
                sql: "[TrangThaiThanhToan] IN (N'Chưa thanh toán', N'Đã thanh toán')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh",
                sql: "[TrangThaiThanhToan] IN (N'Chưa thanh toán', N'Thanh toán một phần', N'Đã thanh toán')");
        }
    }
}
