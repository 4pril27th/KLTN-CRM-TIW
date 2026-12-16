using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TIW.Crm.Data.Migrations
{
    /// <summary>
    /// Mô hình v3.0: thêm vào ChiTietLead cột KhachHangQuayLai và hai đặc trưng liên lạc (SoNgayTuLanLienLacDuocGanNhat,
    /// SoLanKhongNgheMayLienTiep); SoNgayTuLanTuongTacGanNhat giữ lại để cảnh báo tư vấn viên.
    /// Bỏ trạng thái "Chưa thanh toán": chỉ ghi danh khi đã thanh toán toàn bộ học phí, dữ liệu cũ chuyển sang "Đã thanh toán".
    /// </summary>
    public partial class BoSungDacTrungLienLacVaBoChuaThanhToan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh");

            migrationBuilder.AlterColumn<string>(
                name: "TrangThaiThanhToan",
                table: "GhiDanh",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Đã thanh toán",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<bool>(
                name: "KhachHangQuayLai",
                table: "ChiTietLead",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SoLanKhongNgheMayLienTiep",
                table: "ChiTietLead",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SoNgayTuLanLienLacDuocGanNhat",
                table: "ChiTietLead",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("UPDATE [GhiDanh] SET [TrangThaiThanhToan] = N'Đã thanh toán' WHERE [TrangThaiThanhToan] <> N'Đã thanh toán';");
            // giá trị ban đầu cho lead đã có; lead đang xử lý được tính lại chính xác ở lần chấm điểm kế tiếp
            migrationBuilder.Sql("UPDATE [ChiTietLead] SET [KhachHangQuayLai] = [DaTungLaKhachHang], " +
                                 "[SoNgayTuLanLienLacDuocGanNhat] = COALESCE([SoNgayTuLanTuongTacGanNhat], [SoNgayTuKhiTaoLead]);");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh",
                sql: "[TrangThaiThanhToan] IN (N'Đã thanh toán')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChiTietLead_LienLac",
                table: "ChiTietLead",
                sql: "[SoNgayTuLanLienLacDuocGanNhat] >= 0 AND [SoLanKhongNgheMayLienTiep] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChiTietLead_LienLac",
                table: "ChiTietLead");

            migrationBuilder.DropColumn(
                name: "KhachHangQuayLai",
                table: "ChiTietLead");

            migrationBuilder.DropColumn(
                name: "SoLanKhongNgheMayLienTiep",
                table: "ChiTietLead");

            migrationBuilder.DropColumn(
                name: "SoNgayTuLanLienLacDuocGanNhat",
                table: "ChiTietLead");

            migrationBuilder.AlterColumn<string>(
                name: "TrangThaiThanhToan",
                table: "GhiDanh",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldDefaultValue: "Đã thanh toán");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GhiDanh_TrangThaiThanhToan",
                table: "GhiDanh",
                sql: "[TrangThaiThanhToan] IN (N'Chưa thanh toán', N'Đã thanh toán')");
        }
    }
}
