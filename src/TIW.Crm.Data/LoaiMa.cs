using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TIW.Crm.Data;

/// <summary>Quy ước sinh mã khóa chính VARCHAR(10): tiền tố + số thứ tự lấy từ SEQUENCE của SQL Server (an toàn khi ghi đồng thời).</summary>
public sealed record LoaiMa(string TenSequence, string TienTo, int SoChuSo)
{
    public static readonly LoaiMa CoSo = new("Seq_CoSo", "CS", 2);
    public static readonly LoaiMa NguoiDung = new("Seq_NguoiDung", "ND", 3);
    public static readonly LoaiMa Lead = new("Seq_Lead", "LD", 5);
    public static readonly LoaiMa LichSuChamSoc = new("Seq_LichSuChamSoc", "LS", 7);
    public static readonly LoaiMa KhoaHoc = new("Seq_KhoaHoc", "KHOA", 2);
    public static readonly LoaiMa LopHoc = new("Seq_LopHoc", "LH", 4);
    public static readonly LoaiMa GhiDanh = new("Seq_GhiDanh", "GD", 5);
    public static readonly LoaiMa KhachHang = new("Seq_KhachHang", "KH", 5);
    public static readonly LoaiMa HocVien = new("Seq_HocVien", "HV", 5);
    public static readonly LoaiMa YeuCauHoTro = new("Seq_YeuCauHoTro", "YC", 5);
    public static readonly LoaiMa LichSuXuLyYeuCau = new("Seq_LichSuXuLyYeuCau", "XL", 6);
    public static readonly LoaiMa HoatDongTriAn = new("Seq_HoatDongTriAn", "HD", 2);
    public static readonly LoaiMa LichSuTriAn = new("Seq_LichSuTriAn", "TA", 5);
    public static readonly LoaiMa ThongBao = new("Seq_ThongBao", "TB", 7);

    public static readonly IReadOnlyList<LoaiMa> TatCa =
        [CoSo, NguoiDung, Lead, LichSuChamSoc, KhoaHoc, LopHoc, GhiDanh, KhachHang, HocVien, YeuCauHoTro, LichSuXuLyYeuCau, HoatDongTriAn, LichSuTriAn, ThongBao];

    public string Format(long so) => TienTo + so.ToString().PadLeft(SoChuSo, '0');
}

public interface IIdGenerator
{
    Task<string> TaoMaAsync(LoaiMa loai, CancellationToken ct = default);
}

/// <summary>Sinh mã bằng NEXT VALUE FOR trên SEQUENCE (SQL Server).</summary>
public sealed class SqlSequenceIdGenerator(CrmDbContext db) : IIdGenerator
{
    public async Task<string> TaoMaAsync(LoaiMa loai, CancellationToken ct = default)
    {
        // NEXT VALUE FOR không được phép nằm trong subquery nên không dùng SqlQueryRaw (EF bọc thêm SELECT bên ngoài)
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await db.Database.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"SELECT NEXT VALUE FOR dbo.[{loai.TenSequence}]";   // tên sequence là hằng số nội bộ (LoaiMa)
        cmd.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        var so = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        return loai.Format(so);
    }
}
