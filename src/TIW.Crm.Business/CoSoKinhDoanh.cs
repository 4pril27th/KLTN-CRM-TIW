using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business;

/// <summary>
/// Cơ sở kinh doanh: mọi cơ sở trừ văn phòng trung tâm. Văn phòng trung tâm là nơi đặt tài khoản Ban Giám đốc và không có lead hay lớp học.
/// Dùng cho phân tích, báo cáo so sánh giữa các cơ sở và bộ lọc theo cơ sở trên các danh sách tổng.
/// </summary>
public static class CoSoKinhDoanhExtensions
{
    public static IQueryable<CoSo> CoSoKinhDoanh(this CrmDbContext db) =>
        db.CoSos.Where(c => !(db.NguoiDungs.Any(n => n.MaCoSo == c.MaCoSo && n.MaVaiTro == VaiTroMa.BanGiamDoc)
                              && !db.Leads.Any(l => l.MaCoSo == c.MaCoSo) && !db.LopHocs.Any(l => l.MaCoSo == c.MaCoSo)));
}
