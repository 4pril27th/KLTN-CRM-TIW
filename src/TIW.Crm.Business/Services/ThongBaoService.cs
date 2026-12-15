using Microsoft.EntityFrameworkCore;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record ThongBaoItem(string MaThongBao, string NoiDung, string? LienKet, DateTime NgayTao, bool DaDoc);

/// <summary>
/// Thông báo gửi tới từng người dùng (bảng ThongBao): điều chuyển lead giữa tư vấn viên, điều chuyển yêu cầu hỗ trợ giữa
/// nhân viên CSKH, học viên mới ghi danh sau chuyển đổi. Thông báo được ghi cùng giao dịch với thao tác phát sinh nó.
/// </summary>
public sealed class ThongBaoService(CrmDbContext db, IIdGenerator ids, IClock clock)
{
    /// <summary>Thêm thông báo vào change tracker; người gọi tự SaveChanges (cùng giao dịch với nghiệp vụ chính).</summary>
    public async Task ThemAsync(string maNguoiDung, string noiDung, string? lienKet, CancellationToken ct = default)
    {
        db.ThongBaos.Add(new ThongBao
        {
            MaThongBao = await ids.TaoMaAsync(LoaiMa.ThongBao, ct), MaNguoiDung = maNguoiDung,
            NoiDung = noiDung.Length > 255 ? noiDung[..252] + "..." : noiDung, LienKet = lienKet, NgayTao = clock.Now, DaDoc = false,
        });
    }

    public Task<List<ThongBaoItem>> MoiNhatAsync(UserScope u, int top, bool chiChuaDoc = false, CancellationToken ct = default) =>
        db.ThongBaos.AsNoTracking().Where(t => t.MaNguoiDung == u.MaNguoiDung && (!chiChuaDoc || !t.DaDoc))
            .OrderByDescending(t => t.NgayTao).ThenByDescending(t => t.MaThongBao).Take(top)
            .Select(t => new ThongBaoItem(t.MaThongBao, t.NoiDung, t.LienKet, t.NgayTao, t.DaDoc)).ToListAsync(ct);

    public Task<int> DemChuaDocAsync(UserScope u, CancellationToken ct = default) =>
        db.ThongBaos.CountAsync(t => t.MaNguoiDung == u.MaNguoiDung && !t.DaDoc, ct);

    /// <summary>Mở một thông báo: đánh dấu đã đọc và trả về đường dẫn liên quan. Chỉ người nhận mới mở được.</summary>
    public async Task<string?> MoAsync(UserScope u, string ma, CancellationToken ct = default)
    {
        var t = await db.ThongBaos.FirstOrDefaultAsync(x => x.MaThongBao == ma && x.MaNguoiDung == u.MaNguoiDung, ct)
                ?? throw new KhongTimThayException("Không tìm thấy thông báo.");
        if (!t.DaDoc) { t.DaDoc = true; await db.SaveChangesAsync(ct); }
        return t.LienKet;
    }

    public async Task<int> DocTatCaAsync(UserScope u, CancellationToken ct = default)
    {
        var ds = await db.ThongBaos.Where(t => t.MaNguoiDung == u.MaNguoiDung && !t.DaDoc).ToListAsync(ct);
        foreach (var t in ds) t.DaDoc = true;
        await db.SaveChangesAsync(ct);
        return ds.Count;
    }
}
