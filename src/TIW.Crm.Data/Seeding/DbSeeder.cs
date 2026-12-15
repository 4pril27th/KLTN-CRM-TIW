using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Data.Seeding;

/// <summary>Nạp dữ liệu mô phỏng (thư mục SeedData, sinh bởi tools/seed/generate_seed.py) khi CSDL còn trống.</summary>
public static class DbSeeder
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    // Bảng / cột khóa dùng để đặt lại SEQUENCE sau khi nạp dữ liệu
    private static readonly (LoaiMa Loai, string Bang, string Cot)[] KhoaChinh =
    [
        (LoaiMa.CoSo, "CoSo", "MaCoSo"), (LoaiMa.NguoiDung, "NguoiDung", "MaNguoiDung"), (LoaiMa.Lead, "Lead", "MaLead"),
        (LoaiMa.LichSuChamSoc, "LichSuChamSoc", "MaLichSuChamSoc"), (LoaiMa.KhoaHoc, "KhoaHoc", "MaKhoaHoc"),
        (LoaiMa.LopHoc, "LopHoc", "MaLopHoc"), (LoaiMa.GhiDanh, "GhiDanh", "MaGhiDanh"), (LoaiMa.KhachHang, "KhachHang", "MaKhachHang"),
        (LoaiMa.HocVien, "HocVien", "MaHocVien"), (LoaiMa.YeuCauHoTro, "YeuCauHoTro", "MaYeuCau"),
        (LoaiMa.LichSuXuLyYeuCau, "LichSuXuLyYeuCau", "MaLichSuXuLyYeuCau"), (LoaiMa.HoatDongTriAn, "HoatDongTriAn", "MaHoatDong"),
        (LoaiMa.LichSuTriAn, "LichSuTriAn", "MaLichSuTriAn"), (LoaiMa.ThongBao, "ThongBao", "MaThongBao"),
    ];

    public static async Task SeedAsync(CrmDbContext db, string thuMuc, Func<NguoiDung, string> bamMatKhau, ILogger log, CancellationToken ct = default)
    {
        if (await db.VaiTros.AnyAsync(ct))
        {
            log.LogInformation("CSDL đã có dữ liệu, bỏ qua bước nạp dữ liệu mô phỏng.");
            return;
        }
        if (!Directory.Exists(thuMuc))
        {
            log.LogWarning("Không tìm thấy thư mục dữ liệu mô phỏng {ThuMuc}", thuMuc);
            return;
        }
        log.LogInformation("Đang nạp dữ liệu mô phỏng từ {ThuMuc} ...", thuMuc);
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await Nap<VaiTro>(db, thuMuc, "VaiTro", ct);
        await Nap<CoSo>(db, thuMuc, "CoSo", ct);
        var nguoiDung = Doc<NguoiDung>(thuMuc, "NguoiDung");
        foreach (var nd in nguoiDung) nd.MatKhau = bamMatKhau(nd);
        db.AddRange(nguoiDung);
        await db.SaveChangesAsync(ct);
        await Nap<DanhMucNguonLead>(db, thuMuc, "DanhMucNguonLead", ct);
        await Nap<KhoaHoc>(db, thuMuc, "KhoaHoc", ct);
        await Nap<LopHoc>(db, thuMuc, "LopHoc", ct);
        await Nap<HoatDongTriAn>(db, thuMuc, "HoatDongTriAn", ct);

        // KhachHang <-> Lead tham chiếu vòng: nạp khách hàng chưa kèm MaLead, rồi lead, rồi cập nhật MaLead
        var khachHang = Doc<KhachHang>(thuMuc, "KhachHang");
        var maLeadGoc = khachHang.Where(k => k.MaLead != null).ToDictionary(k => k.MaKhachHang, k => k.MaLead!);
        foreach (var k in khachHang) k.MaLead = null;
        db.AddRange(khachHang);
        await db.SaveChangesAsync(ct);
        await Nap<Lead>(db, thuMuc, "Lead", ct);
        await Nap<ChiTietLead>(db, thuMuc, "ChiTietLead", ct);
        await Nap<LichSuChamSoc>(db, thuMuc, "LichSuChamSoc", ct);
        foreach (var k in khachHang.Where(k => maLeadGoc.ContainsKey(k.MaKhachHang)))
        {
            k.MaLead = maLeadGoc[k.MaKhachHang];
            db.Entry(k).Property(x => x.MaLead).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        await Nap<HocVien>(db, thuMuc, "HocVien", ct);
        await Nap<GhiDanh>(db, thuMuc, "GhiDanh", ct);
        await Nap<YeuCauHoTro>(db, thuMuc, "YeuCauHoTro", ct);
        await Nap<LichSuXuLyYeuCau>(db, thuMuc, "LichSuXuLyYeuCau", ct);
        await Nap<LichSuTriAn>(db, thuMuc, "LichSuTriAn", ct);
        await Nap<ThongBao>(db, thuMuc, "ThongBao", ct);

#pragma warning disable EF1002 // tên bảng/cột/sequence lấy từ hằng số nội bộ, không phải dữ liệu người dùng
        foreach (var (loai, bang, cot) in KhoaChinh)
        {
            var tiepTheo = await db.Database.SqlQueryRaw<int>(
                $"SELECT ISNULL(MAX(TRY_CAST(SUBSTRING([{cot}], {loai.TienTo.Length + 1}, 10) AS INT)), 0) + 1 AS [Value] FROM [{bang}]")
                .SingleAsync(ct);
            await db.Database.ExecuteSqlRawAsync($"ALTER SEQUENCE dbo.[{loai.TenSequence}] RESTART WITH {tiepTheo}", ct);
        }
#pragma warning restore EF1002
        await tx.CommitAsync(ct);
        db.ChangeTracker.AutoDetectChangesEnabled = true;
        log.LogInformation("Đã nạp xong dữ liệu mô phỏng.");
    }

    private static List<T> Doc<T>(string thuMuc, string ten)
    {
        var path = Path.Combine(thuMuc, ten + ".json");
        return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Json) ?? [];
    }

    private static async Task Nap<T>(CrmDbContext db, string thuMuc, string ten, CancellationToken ct) where T : class
    {
        var rows = Doc<T>(thuMuc, ten);
        foreach (var chunk in rows.Chunk(2000))
        {
            db.AddRange(chunk);
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
    }
}
