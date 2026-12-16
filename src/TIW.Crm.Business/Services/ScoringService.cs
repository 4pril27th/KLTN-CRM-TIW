using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Prediction;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed record KetQuaChamDiem(bool DichVuKhaDung, int SoLeadDaCham, string? ThongBao);
public sealed record DiemTheoNgay(DateTime Ngay, decimal Diem);

/// <summary>
/// Chấm điểm lead (mục 3.4.7.3): tổng hợp đặc trưng hiện tại, gọi dịch vụ dự đoán, ghi đè DiemDuDoan/NgayDuDoan.
/// Chỉ lead ĐANG XỬ LÝ được tính lại đặc trưng; lead đã có kết quả giữ nguyên NgayCapNhat (mục 3.3.2).
/// </summary>
public sealed class ScoringService(CrmDbContext db, IPredictionClient client, IClock clock, IOptions<DuDoanOptions> opt, ILogger<ScoringService> log)
{
    private DuDoanOptions O => opt.Value;

    /// <summary>Mốc cập nhật gần nhất (06:00 hôm nay, hoặc hôm qua nếu chưa tới 06:00).</summary>
    public DateTime MocCapNhatGanNhat()
    {
        var moc = clock.Now.Date + O.GioCapNhat;
        return clock.Now >= moc ? moc : moc.AddDays(-1);
    }

    /// <summary>Điểm "cũ" khi chưa được chấm từ mốc cập nhật gần nhất hoặc đặc trưng đã đổi sau lần chấm.</summary>
    public bool DiemDaCu(Lead l) =>
        l.NgayDuDoan is null || l.NgayDuDoan < MocCapNhatGanNhat() || (l.ChiTiet != null && l.ChiTiet.NgayCapNhat > l.NgayDuDoan);

    /// <summary>Tính lại đặc trưng (lead đang xử lý) tại thời điểm hiện tại. Không lưu.
    /// <paramref name="chotKetQua"/> = true khi gọi ngay trước lúc chốt lead (chuyển đổi, rời bỏ): bỏ lần tương tác chốt khỏi đặc trưng liên lạc.</summary>
    public async Task TinhLaiDacTrungAsync(IReadOnlyList<Lead> leads, CancellationToken ct = default, bool chotKetQua = false)
    {
        var dangXuLy = leads.Where(l => !TrangThaiLead.DaKetThuc(l.TrangThai) && l.ChiTiet != null).ToList();
        if (dangXuLy.Count == 0) return;
        var ma = dangXuLy.Select(l => l.MaLead).ToList();
        var theoLead = await LichSuTheoLeadAsync(ma, ct);
        var now = clock.Now;
        foreach (var l in dangXuLy)
            LeadFeatureCalculator.TinhLai(l.ChiTiet!, l, theoLead[l.MaLead], now, chotKetQua);
    }

    /// <summary>Lịch sử chăm sóc (thời điểm, kết quả) của các lead, sắp theo thời gian rồi theo mã (cùng thứ tự với dữ liệu huấn luyện).</summary>
    private async Task<ILookup<string, (DateTime Ngay, string? KetQua)>> LichSuTheoLeadAsync(List<string> ma, CancellationToken ct)
    {
        var tuongTac = await db.LichSuChamSocs.AsNoTracking().Where(x => ma.Contains(x.MaLead))
            .OrderBy(x => x.NgayTuongTac).ThenBy(x => x.MaLichSuChamSoc)
            .Select(x => new { x.MaLead, x.NgayTuongTac, x.KetQua }).ToListAsync(ct);
        return tuongTac.ToLookup(x => x.MaLead, x => (x.NgayTuongTac, x.KetQua));
    }

    /// <summary>Chấm điểm các lead (đã include ChiTiet, đang được theo dõi bởi DbContext). Lưu vào CSDL.</summary>
    public async Task<KetQuaChamDiem> ChamDiemAsync(IReadOnlyList<Lead> leads, bool chiLeadDiemCu, CancellationToken ct = default)
    {
        var canCham = leads.Where(l => l.ChiTiet != null && !TrangThaiLead.DaKetThuc(l.TrangThai) && (!chiLeadDiemCu || DiemDaCu(l))).ToList();
        if (canCham.Count == 0)
        {
            var ok = await client.KiemTraAsync(ct);
            return new KetQuaChamDiem(ok, 0, ok ? null : "Điểm dự đoán tạm thời chưa khả dụng do dịch vụ dự đoán không phản hồi.");
        }
        await TinhLaiDacTrungAsync(canCham, ct);
        try
        {
            var kq = await client.DuDoanAsync(canCham.Select(l => LeadFeatureDto.Tu(l.ChiTiet!)).ToList(), ct);
            var theoMa = kq.KetQua.ToDictionary(x => x.MaLead);
            var now = clock.Now;
            foreach (var l in canCham)
            {
                if (!theoMa.TryGetValue(l.MaLead, out var r)) continue;
                l.DiemDuDoan = Math.Round((decimal)r.XacSuatChuyenDoi / 100m, 2);
                l.NgayDuDoan = now;
                l.PhienBanModel = kq.PhienBanModel;
            }
            await db.SaveChangesAsync(ct);
            return new KetQuaChamDiem(true, canCham.Count, null);
        }
        catch (DichVuDuDoanKhongKhaDungException ex)
        {
            await db.SaveChangesAsync(ct);   // vẫn lưu đặc trưng đã tính lại
            return new KetQuaChamDiem(false, 0, "Điểm dự đoán tạm thời chưa khả dụng: " + ex.Message);
        }
        catch (DuLieuDuDoanKhongHopLeException ex)
        {
            await db.SaveChangesAsync(ct);
            return new KetQuaChamDiem(true, 0, ex.Message);
        }
    }

    /// <summary>Tác vụ hằng ngày: chấm lại toàn bộ lead đang xử lý (theo lô 500).</summary>
    public async Task<KetQuaChamDiem> ChamDiemToanBoAsync(bool chiLeadDiemCu, CancellationToken ct = default)
    {
        var ma = await db.Leads.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai)).Select(l => l.MaLead).ToListAsync(ct);
        var tong = 0;
        foreach (var lo in ma.Chunk(500))
        {
            var leads = await db.Leads.Include(l => l.ChiTiet).Where(l => lo.Contains(l.MaLead)).ToListAsync(ct);
            var kq = await ChamDiemAsync(leads, chiLeadDiemCu, ct);
            if (!kq.DichVuKhaDung) return kq;
            tong += kq.SoLeadDaCham;
            db.ChangeTracker.Clear();
        }
        log.LogInformation("Đã chấm lại điểm cho {So} lead đang xử lý", tong);
        return new KetQuaChamDiem(true, tong, null);
    }

    /// <summary>
    /// Biến động điểm theo ngày: hệ thống chỉ lưu điểm mới nhất (mục 3.3.3) nên đường biến động được TÍNH LẠI
    /// từ lịch sử chăm sóc - đặc trưng tương tác tại 06:00 mỗi ngày, các thông tin hồ sơ lấy theo giá trị hiện tại.
    /// </summary>
    public async Task<List<DiemTheoNgay>> BienDongDiemAsync(Lead lead, int soNgay, CancellationToken ct = default)
    {
        if (lead.ChiTiet == null) return [];
        var lichSu = (await LichSuTheoLeadAsync([lead.MaLead], ct))[lead.MaLead].ToList();
        var daKetThuc = TrangThaiLead.DaKetThuc(lead.TrangThai);
        var ketThuc = daKetThuc ? lead.ChiTiet.NgayCapNhat : clock.Now;
        var batDau = lead.NgayTao.Date > ketThuc.Date.AddDays(-(soNgay - 1)) ? lead.NgayTao.Date : ketThuc.Date.AddDays(-(soNgay - 1));
        var dto = new List<LeadFeatureDto>();
        var moc = new List<DateTime>();
        for (var d = batDau; d <= ketThuc.Date; d = d.AddDays(1))
        {
            var t = d.Date + O.GioCapNhat;
            if (t > ketThuc) t = ketThuc;
            if (t < lead.NgayTao) t = lead.NgayTao;
            var ct2 = Clone(lead.ChiTiet);
            LeadFeatureCalculator.TinhLai(ct2, lead, lichSu, t, chotKetQua: daKetThuc && t == ketThuc);
            dto.Add(LeadFeatureDto.Tu(ct2, "d" + moc.Count));
            moc.Add(t);
        }
        var kq = await client.DuDoanAsync(dto, ct);
        return kq.KetQua.Select((r, i) => new DiemTheoNgay(moc[i], Math.Round((decimal)r.XacSuatChuyenDoi / 100m, 2))).ToList();
    }

    private static ChiTietLead Clone(ChiTietLead c) => new()
    {
        MaLead = c.MaLead, NguonLead = c.NguonLead, KenhTiepCan = c.KenhTiepCan, DaLamTestDauVao = c.DaLamTestDauVao,
        BandDiemHienTai = c.BandDiemHienTai, MucTieuBandDiem = c.MucTieuBandDiem, DoiTuong = c.DoiTuong,
        KhachHangQuayLai = c.KhachHangQuayLai,
    };
}
