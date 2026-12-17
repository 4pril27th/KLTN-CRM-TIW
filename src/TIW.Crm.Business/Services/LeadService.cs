using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TIW.Crm.Business.Rules;
using TIW.Crm.Data;
using TIW.Crm.Data.Entities;

namespace TIW.Crm.Business.Services;

public sealed class LeadFilter
{
    public string? TrangThai { get; set; }
    public string? NguonLead { get; set; }
    public string? MucDiem { get; set; }      // cao | trungbinh | thap | chuaco
    public string? TuongTac { get; set; }     // chua | quahan | ganday
    public string? SapXep { get; set; }       // diem_giam (mặc định) | diem_tang | moi_nhat | cu_nhat | tuong_tac
    public string? Q { get; set; }
    public string? MaTuVan { get; set; }
    public string? MaCoSo { get; set; }
    /// <summary>Khoảng ngày (yyyy-MM-dd hoặc dd/MM/yyyy), áp dụng theo <see cref="TheoNgay"/>: tao (ngày tạo, mặc định) | chot (ngày chốt kết quả) | tuongtac (có tương tác trong khoảng).</summary>
    public string? Tu { get; set; }
    public string? Den { get; set; }
    public string? TheoNgay { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;
}

public sealed record LeadListItem(
    string MaLead, string HoTen, string SDT, string NguonLead, decimal? BandHienTai, decimal? MucTieu, string TrangThai,
    decimal? DiemDuDoan, DateTime? NgayDuDoan, DateTime? LanTuongTacCuoi, int SoLanTuongTac, DateTime NgayTao,
    string MaNguoiDung, string TenTuVan, string DoiTuong, string? KetQuaCuoi, string? KenhTiepCan = null, string? TenCoSo = null);

public sealed class LeadInput
{
    public string? HoTen { get; set; }
    public string? GioiTinh { get; set; }
    public string? SDT { get; set; }
    public bool NguoiLienHeLaPhuHuynh { get; set; }
    public string? HoTenHocVien { get; set; }
    public DateTime? NgaySinhHocVien { get; set; }
    public string? NguonLead { get; set; }
    public string? KenhTiepCan { get; set; }
    public string? DoiTuong { get; set; }
    public decimal? BandDiemHienTai { get; set; }
    public decimal? MucTieuBandDiem { get; set; }
    public DateTime? ThoiHanThi { get; set; }
    public bool DaLamTestDauVao { get; set; }
    /// <summary>Do hệ thống tự xác định khi họ tên + SĐT trùng khách hàng đã có (ô "Khách hàng đăng ký lại"), người dùng không tự chọn.</summary>
    public string? MaKhachHang { get; set; }
    public string? MaNguoiDung { get; set; }
    /// <summary>Khóa học dự kiến (bắt buộc khi tạo hồ sơ lead).</summary>
    public string? MaKhoaHoc { get; set; }
    /// <summary>Lớp học dự kiến thuộc khóa học dự kiến (có thể chọn sau).</summary>
    public string? MaLopHoc { get; set; }
}

/// <summary>
/// Kết quả kiểm tra "Khách hàng quay lại" (ChiTietLead.KhachHangQuayLai): họ tên VÀ số điện thoại trùng một khách hàng đã có
/// hoặc một lead cũ đã kết thúc. Ô đánh dấu trên form chỉ do hệ thống tick, người dùng không tự tick được.
/// CanhBao: chỉ trùng số điện thoại (khác họ tên) với khách hàng hoặc lead cũ - không tính là khách hàng quay lại nhưng cần kiểm tra lại.
/// </summary>
public sealed record DangKyLai(bool La, string? MaKhachHang, string? MoTa, string? CanhBao = null);

public sealed class TuongTacInput
{
    public string? HinhThuc { get; set; }
    public string? NoiDung { get; set; }
    public string? KetQua { get; set; }
}

/// <summary>Kiểm tra SĐT khi tạo lead: TonTai = đã có một lead ĐANG XỬ LÝ cùng số (bị chặn, UAT_08).</summary>
public sealed record TrungSdt(bool TonTai, string? MaLead, string? HoTen, string? TenTuVan, string? TrangThai, bool CuaToi,
    string? MaKhachHang, string? TenKhachHang);

public sealed record DemTrangThai(int TatCa, IReadOnlyDictionary<string, int> TheoTrangThai);

/// <summary>Nghiệp vụ quản lý lead (UC_07), ghi nhận lịch sử chăm sóc (UC_08), phân công lead (UAT_25).</summary>
public sealed class LeadService(CrmDbContext db, IIdGenerator ids, IClock clock, ScoringService scoring, ThongBaoService thongBao,
    IOptions<NghiepVuOptions> nv, IOptions<DuDoanOptions> du)
{
    private NghiepVuOptions NV => nv.Value;
    private decimal NguongCao => du.Value.NguongCao;
    private decimal NguongThap => du.Value.NguongThap;

    /// <summary>Lead trong phạm vi được xem: TVV chỉ lead mình phụ trách; QLCS cả cơ sở; BGD toàn hệ thống.</summary>
    public IQueryable<Lead> PhamVi(UserScope u)
    {
        var q = db.Leads.AsQueryable();
        if (u.LaTVV) return q.Where(l => l.MaNguoiDung == u.MaNguoiDung);
        if (u.LaQLCS) return q.Where(l => l.MaCoSo == u.MaCoSo);
        if (u.LaBGD) return q;
        return q.Where(_ => false);
    }

    /// <summary>Giá trị lọc trạng thái gộp: mọi lead đang xử lý (Mới, Đang tư vấn, Đã hẹn test).</summary>
    public const string TrangThaiLocDangXuLy = "dangxuly";

    private IQueryable<Lead> Loc(UserScope u, LeadFilter f, bool boTrangThai)
    {
        var q = PhamVi(u);
        if (!string.IsNullOrEmpty(f.MaCoSo) && u.LaBGD) q = q.Where(l => l.MaCoSo == f.MaCoSo);
        if (!string.IsNullOrEmpty(f.MaTuVan) && !u.LaTVV) q = q.Where(l => l.MaNguoiDung == f.MaTuVan);
        if (!boTrangThai && f.TrangThai == TrangThaiLocDangXuLy) q = q.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai));
        else if (!boTrangThai && !string.IsNullOrEmpty(f.TrangThai)) q = q.Where(l => l.TrangThai == f.TrangThai);
        var (tu, den) = NgayLoc.Khoang(f.Tu, f.Den);
        if (tu != null || den != null)
        {
            var a = tu ?? DateTime.MinValue;
            var b = den ?? DateTime.MaxValue;
            q = f.TheoNgay switch
            {
                "chot" => q.Where(l => (l.TrangThai == TrangThaiLead.DaChuyenDoi || l.TrangThai == TrangThaiLead.RoiBo)
                                       && l.ChiTiet!.NgayCapNhat >= a && l.ChiTiet.NgayCapNhat < b),
                "tuongtac" => q.Where(l => l.LichSuChamSocs.Any(x => x.NgayTuongTac >= a && x.NgayTuongTac < b)),
                _ => q.Where(l => l.NgayTao >= a && l.NgayTao < b),
            };
        }
        if (!string.IsNullOrEmpty(f.NguonLead)) q = q.Where(l => l.ChiTiet!.NguonLead == f.NguonLead);
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var s = f.Q.Trim();
            var so = Validate.ChuanHoaSdt(s);
            q = q.Where(l => l.HoTen.Contains(s) || (l.HoTenHocVien != null && l.HoTenHocVien.Contains(s)) || l.MaLead == s
                             || (so.Length >= 3 && l.SDT.Contains(so)));
        }
        switch (f.MucDiem)
        {
            case "cao": q = q.Where(l => l.DiemDuDoan >= NguongCao); break;
            case "trungbinh": q = q.Where(l => l.DiemDuDoan >= NguongThap && l.DiemDuDoan < NguongCao); break;
            case "thap": q = q.Where(l => l.DiemDuDoan < NguongThap); break;
            case "chuaco": q = q.Where(l => l.DiemDuDoan == null); break;
        }
        var moc = clock.Now.Date.AddDays(-NV.SoNgayQuaHanTuongTac);
        switch (f.TuongTac)
        {
            case "chua": q = q.Where(l => !l.LichSuChamSocs.Any()); break;
            case "quahan": q = q.Where(l => l.LichSuChamSocs.Any() && l.LichSuChamSocs.Max(x => x.NgayTuongTac) < moc); break;
            case "ganday": q = q.Where(l => l.LichSuChamSocs.Any(x => x.NgayTuongTac >= moc)); break;
            case "chuahomnay":
                var homNay = clock.Now.Date;
                q = q.Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai) && !l.LichSuChamSocs.Any(x => x.NgayTuongTac >= homNay));
                break;
        }
        return q;
    }

    public Task<PagedResult<LeadListItem>> TimKiemAsync(UserScope u, LeadFilter f, CancellationToken ct = default) =>
        TimKiemAsync(Loc(u, f, false), f, ct);

    /// <summary>Phân trang + sắp xếp trên một tập lead đã lọc sẵn (dùng cho dashboard).</summary>
    public async Task<PagedResult<LeadListItem>> TimKiemAsync(IQueryable<Lead> q, LeadFilter f, CancellationToken ct = default)
    {
        var total = await q.CountAsync(ct);
        var proj = q.Select(l => new
        {
            l.MaLead, l.HoTen, l.SDT, l.ChiTiet!.NguonLead, l.ChiTiet.BandDiemHienTai, l.ChiTiet.MucTieuBandDiem, l.TrangThai,
            l.DiemDuDoan, l.NgayDuDoan, Cuoi = l.LichSuChamSocs.Max(x => (DateTime?)x.NgayTuongTac), SoLan = l.LichSuChamSocs.Count(),
            l.NgayTao, l.MaNguoiDung, TenTuVan = l.NguoiDung!.HoTen, l.ChiTiet.DoiTuong, l.ChiTiet.KenhTiepCan, TenCoSo = l.CoSo!.TenCoSo,
            KetQuaCuoi = l.LichSuChamSocs.OrderByDescending(x => x.NgayTuongTac).Select(x => x.KetQua).FirstOrDefault(),
        });
        // Lead đang xử lý luôn đứng trước lead đã kết thúc (điểm của lead đã kết thúc là điểm đã chốt, không còn để ưu tiên chăm sóc)
        var theoTt = proj.OrderBy(x => x.TrangThai == TrangThaiLead.DaChuyenDoi || x.TrangThai == TrangThaiLead.RoiBo ? 1 : 0);
        proj = f.SapXep switch
        {
            "diem_tang" => theoTt.ThenBy(x => x.DiemDuDoan == null).ThenBy(x => x.DiemDuDoan).ThenBy(x => x.MaLead),
            "moi_nhat" => proj.OrderByDescending(x => x.NgayTao),
            "cu_nhat" => proj.OrderBy(x => x.NgayTao).ThenBy(x => x.MaLead),   // chờ lâu nhất trước
            "tuong_tac" => theoTt.ThenBy(x => x.Cuoi == null ? 0 : 1).ThenBy(x => x.Cuoi),
            _ => theoTt.ThenBy(x => x.DiemDuDoan == null).ThenByDescending(x => x.DiemDuDoan).ThenBy(x => x.MaLead),
        };
        var page = Math.Max(1, f.Page);
        var rows = await proj.Skip((page - 1) * f.PageSize).Take(f.PageSize).ToListAsync(ct);
        var items = rows.Select(x => new LeadListItem(x.MaLead, x.HoTen, x.SDT, x.NguonLead, x.BandDiemHienTai, x.MucTieuBandDiem,
            x.TrangThai, x.DiemDuDoan, x.NgayDuDoan, x.Cuoi, x.SoLan, x.NgayTao, x.MaNguoiDung, x.TenTuVan, x.DoiTuong, x.KetQuaCuoi, x.KenhTiepCan, x.TenCoSo)).ToList();
        return new PagedResult<LeadListItem>(items, total, page, f.PageSize);
    }

    public async Task<DemTrangThai> DemTheoTrangThaiAsync(UserScope u, LeadFilter f, CancellationToken ct = default)
    {
        var d = await Loc(u, f, true).GroupBy(l => l.TrangThai).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        return new DemTrangThai(d.Sum(x => x.N), d.ToDictionary(x => x.Key, x => x.N));
    }

    /// <summary>Lấy lead (kèm ChiTiet) và kiểm tra quyền truy cập.</summary>
    public async Task<Lead> LayAsync(UserScope u, string maLead, bool theoDoi = false, CancellationToken ct = default)
    {
        var q = db.Leads.Include(l => l.ChiTiet).Include(l => l.NguoiDung).Include(l => l.CoSo).Include(l => l.KhachHang)
            .Include(l => l.KhoaHoc).Include(l => l.LopHoc).AsQueryable();
        if (!theoDoi) q = q.AsNoTracking();
        var lead = await q.FirstOrDefaultAsync(l => l.MaLead == maLead, ct) ?? throw new KhongTimThayException("Không tìm thấy lead.");
        if (!await PhamVi(u).AnyAsync(l => l.MaLead == maLead, ct)) throw new KhongCoQuyenException();
        return lead;
    }

    public Task<List<LichSuChamSoc>> LichSuAsync(string maLead, int? top = null, CancellationToken ct = default)
    {
        var q = db.LichSuChamSocs.AsNoTracking().Include(x => x.NguoiDung).Where(x => x.MaLead == maLead).OrderByDescending(x => x.NgayTuongTac);
        return (top.HasValue ? q.Take(top.Value) : q).ToListAsync(ct);
    }

    public async Task<TrungSdt> KiemTraSdtAsync(UserScope u, string? sdt, string? boQuaMaLead = null, CancellationToken ct = default)
    {
        var so = Validate.ChuanHoaSdt(sdt);
        // chỉ lead đang xử lý mới chặn trùng; lead đã kết thúc (chuyển đổi/rời bỏ) cho phép khách đăng ký lại bằng lead mới
        var lead = await db.Leads.AsNoTracking().Include(l => l.NguoiDung)
            .FirstOrDefaultAsync(l => l.SDT == so && l.MaLead != boQuaMaLead && TrangThaiLead.DangXuLy.Contains(l.TrangThai), ct);
        var kh = await db.KhachHangs.AsNoTracking().FirstOrDefaultAsync(k => k.SDT == so, ct);
        return new TrungSdt(lead != null, lead?.MaLead, lead?.HoTen, lead?.NguoiDung?.HoTen, lead?.TrangThai,
            lead?.MaNguoiDung == u.MaNguoiDung, kh?.MaKhachHang, kh?.HoTen);
    }

    private static string ChuanHoaTen(string? s) => string.Join(' ', (s ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));

    /// <summary>
    /// Ô "Khách hàng đăng ký lại": tick khi họ tên VÀ SĐT trùng một khách hàng đã có, hoặc trùng một lead cũ đã kết thúc.
    /// Trùng khách hàng thì lead mới được liên kết khách hàng đó (đặc trưng DaTungLaKhachHang = 1).
    /// </summary>
    public async Task<DangKyLai> KiemTraDangKyLaiAsync(string? hoTen, string? sdt, string? boQuaMaLead = null, CancellationToken ct = default)
    {
        var ten = ChuanHoaTen(hoTen);
        var so = Validate.ChuanHoaSdt(sdt);
        if (!Validate.LaSdt(so)) return new DangKyLai(false, null, null);
        if (ten.Length == 0) return new DangKyLai(false, null, null, await CanhBaoTrungSdtAsync(so, boQuaMaLead, ct));
        var kh = await db.KhachHangs.AsNoTracking().Where(k => k.SDT == so && k.HoTen == ten)
            .OrderBy(k => k.NgayDangKyLanDau).FirstOrDefaultAsync(ct);
        if (kh != null)
            return new DangKyLai(true, kh.MaKhachHang, $"Trùng khách hàng {kh.MaKhachHang} - {kh.HoTen} (đăng ký lần đầu {kh.NgayDangKyLanDau:dd/MM/yyyy}).");
        var cu = await db.Leads.AsNoTracking().Where(l => l.SDT == so && l.HoTen == ten && l.MaLead != boQuaMaLead
                                                         && (l.TrangThai == TrangThaiLead.DaChuyenDoi || l.TrangThai == TrangThaiLead.RoiBo))
            .OrderByDescending(l => l.NgayTao).FirstOrDefaultAsync(ct);
        if (cu == null) return new DangKyLai(false, null, null, await CanhBaoTrungSdtAsync(so, boQuaMaLead, ct));
        var khCuaLead = await db.KhachHangs.AsNoTracking().Where(k => k.MaLead == cu.MaLead).Select(k => k.MaKhachHang).FirstOrDefaultAsync(ct);
        return new DangKyLai(true, khCuaLead, $"Trùng lead cũ {cu.MaLead} - {cu.HoTen} (tạo {cu.NgayTao:dd/MM/yyyy}, trạng thái: {cu.TrangThai}).");
    }

    /// <summary>Cảnh báo khi số điện thoại trùng khách hàng hoặc lead cũ đã kết thúc nhưng khác họ tên (không chặn việc tạo lead).</summary>
    private async Task<string?> CanhBaoTrungSdtAsync(string so, string? boQuaMaLead, CancellationToken ct)
    {
        const string sau = "nhưng khác họ tên. Kiểm tra lại thông tin người liên hệ trước khi lưu (lead không được tính là khách hàng quay lại).";
        var kh = await db.KhachHangs.AsNoTracking().Where(k => k.SDT == so).OrderBy(k => k.NgayDangKyLanDau)
            .Select(k => new { k.MaKhachHang, k.HoTen }).FirstOrDefaultAsync(ct);
        if (kh != null) return $"Cảnh báo trùng số điện thoại: số này thuộc khách hàng {kh.MaKhachHang} - {kh.HoTen} {sau}";
        var cu = await db.Leads.AsNoTracking().Where(l => l.SDT == so && l.MaLead != boQuaMaLead
                                                         && (l.TrangThai == TrangThaiLead.DaChuyenDoi || l.TrangThai == TrangThaiLead.RoiBo))
            .OrderByDescending(l => l.NgayTao).Select(l => new { l.MaLead, l.HoTen, l.TrangThai }).FirstOrDefaultAsync(ct);
        return cu == null ? null : $"Cảnh báo trùng số điện thoại: số này thuộc lead cũ {cu.MaLead} - {cu.HoTen} ({cu.TrangThai}) {sau}";
    }

    /// <summary>Lớp học dự kiến cho form lead: lớp sắp khai giảng của cơ sở (null = mọi cơ sở), kèm sĩ số / sĩ số tối đa.</summary>
    public Task<List<LopHoc>> LopDuKienAsync(string? maCoSo, string? maKhoaHoc, CancellationToken ct = default)
    {
        var homNay = clock.Now.Date;
        return db.LopHocs.AsNoTracking().Where(l => (maCoSo == null || l.MaCoSo == maCoSo) && (maKhoaHoc == null || l.MaKhoaHoc == maKhoaHoc) && l.NgayBatDau >= homNay)
            .OrderBy(l => l.NgayBatDau).ThenBy(l => l.MaLopHoc).ToListAsync(ct);
    }

    public Task<List<NguoiDung>> TuVanVienAsync(string? maCoSo, CancellationToken ct = default) =>
        db.NguoiDungs.AsNoTracking().Where(n => n.MaVaiTro == VaiTroMa.TuVanVien && n.TrangThai == TrangThaiNguoiDung.HoatDong
            && (maCoSo == null || n.MaCoSo == maCoSo)).OrderBy(n => n.HoTen).ToListAsync(ct);

    public Task<List<string>> NguonLeadAsync(bool chiDangDung = true, CancellationToken ct = default) =>
        db.DanhMucNguonLeads.AsNoTracking().Where(n => !chiDangDung || n.DangSuDung).Select(n => n.TenNguon).ToListAsync(ct);

    /// <summary>Kiểm tra toàn bộ form lead; gom lỗi của mọi trường chưa hợp lệ để báo tại từng trường (UAT_09).</summary>
    private async Task KiemTraInputAsync(LeadInput i, string? maLeadHienTai, string maCoSo, CancellationToken ct)
    {
        var loi = new List<KeyValuePair<string, string>>();
        void Loi(string truong, string thongBao) { if (loi.All(x => x.Key != truong)) loi.Add(new(truong, thongBao)); }

        if (string.IsNullOrWhiteSpace(i.HoTen)) Loi(nameof(i.HoTen), "Vui lòng nhập họ tên người liên hệ.");
        else if (i.HoTen.Trim().Length > 30) Loi(nameof(i.HoTen), "Họ tên tối đa 30 ký tự.");
        var so = Validate.ChuanHoaSdt(i.SDT);
        if (!Validate.LaSdt(so)) Loi(nameof(i.SDT), "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.");
        else
        {
            var trung = await db.Leads.AsNoTracking().Include(l => l.NguoiDung)
                .FirstOrDefaultAsync(l => l.SDT == so && l.MaLead != maLeadHienTai && TrangThaiLead.DangXuLy.Contains(l.TrangThai), ct);
            if (trung != null)
                Loi(nameof(i.SDT), $"Số điện thoại đã tồn tại ở lead {trung.MaLead} - {trung.HoTen} (tư vấn viên phụ trách: {trung.NguoiDung?.HoTen}, trạng thái: {trung.TrangThai}).");
        }
        if (i.GioiTinh != null && !DanhMuc.GioiTinh.Contains(i.GioiTinh)) Loi(nameof(i.GioiTinh), "Giới tính không hợp lệ.");
        if (i.NguoiLienHeLaPhuHuynh && string.IsNullOrWhiteSpace(i.HoTenHocVien)) Loi(nameof(i.HoTenHocVien), "Vui lòng nhập họ tên học viên.");
        if (i.NgaySinhHocVien is { } ns && (ns.Date > clock.Now.Date || ns.Year < 1940))
            Loi(nameof(i.NgaySinhHocVien), "Ngày sinh học viên không hợp lệ (không được ở tương lai).");
        var nguon = await NguonLeadAsync(false, ct);
        if (string.IsNullOrEmpty(i.NguonLead) || !nguon.Contains(i.NguonLead)) Loi(nameof(i.NguonLead), "Vui lòng chọn nguồn lead trong danh mục.");
        if (i.KenhTiepCan != null && !DanhMuc.KenhTiepCan.Contains(i.KenhTiepCan)) Loi(nameof(i.KenhTiepCan), "Kênh tiếp cận không hợp lệ.");
        if (string.IsNullOrEmpty(i.DoiTuong) || !DanhMuc.DoiTuong.Contains(i.DoiTuong)) Loi(nameof(i.DoiTuong), "Vui lòng chọn đối tượng.");
        foreach (var (v, ten, f) in new[] { (i.BandDiemHienTai, "Band hiện tại", nameof(i.BandDiemHienTai)), (i.MucTieuBandDiem, "Band mục tiêu", nameof(i.MucTieuBandDiem)) })
            if (v is { } b && (b < 0 || b > 9 || b * 2 != Math.Floor(b * 2))) Loi(f, $"{ten} phải từ 0 đến 9, bước 0,5.");
        if (i.ThoiHanThi is { } th && th.Date < clock.Now.Date && maLeadHienTai == null)
            Loi(nameof(i.ThoiHanThi), "Thời hạn thi dự kiến không được nằm trong quá khứ.");
        if (string.IsNullOrEmpty(i.MaKhoaHoc) || !await db.KhoaHocs.AnyAsync(k => k.MaKhoaHoc == i.MaKhoaHoc, ct))
            Loi(nameof(i.MaKhoaHoc), "Vui lòng chọn khóa học dự kiến.");
        else if (!string.IsNullOrEmpty(i.MaLopHoc))
        {
            var lop = await db.LopHocs.AsNoTracking().FirstOrDefaultAsync(l => l.MaLopHoc == i.MaLopHoc, ct);
            if (lop == null || lop.MaKhoaHoc != i.MaKhoaHoc || lop.MaCoSo != maCoSo)
                Loi(nameof(i.MaLopHoc), "Lớp học dự kiến phải là lớp của khóa học đã chọn tại cơ sở phụ trách lead.");
            else if (maLeadHienTai == null && lop.SiSo >= lop.SiSoToiDa)
                Loi(nameof(i.MaLopHoc), $"Lớp {lop.MaLopHoc} đã kín chỗ ({lop.SiSo}/{lop.SiSoToiDa}), vui lòng chọn lớp khác.");
        }
        if (loi.Count > 0) throw new LoiDuLieuException(loi);
    }

    private static void GanThongTin(Lead l, ChiTietLead c, LeadInput i)
    {
        l.HoTen = i.HoTen!.Trim();
        l.GioiTinh = i.GioiTinh;
        l.SDT = Validate.ChuanHoaSdt(i.SDT);
        l.HoTenHocVien = i.NguoiLienHeLaPhuHuynh ? i.HoTenHocVien!.Trim() : l.HoTen;
        l.NgaySinhHocVien = i.NgaySinhHocVien?.Date;
        l.ThoiHanThi = i.ThoiHanThi?.Date;
        l.MaKhoaHoc = i.MaKhoaHoc;
        l.MaLopHoc = string.IsNullOrEmpty(i.MaLopHoc) ? null : i.MaLopHoc;
        c.NguonLead = i.NguonLead!;
        c.KenhTiepCan = string.IsNullOrEmpty(i.KenhTiepCan) ? null : i.KenhTiepCan;
        c.DoiTuong = i.DoiTuong!;
        c.BandDiemHienTai = i.BandDiemHienTai;
        c.MucTieuBandDiem = i.MucTieuBandDiem;
        c.DaLamTestDauVao = i.DaLamTestDauVao;
    }

    /// <summary>UC_07 luồng phụ 1 - Tạo lead mới (tư vấn viên, hoặc quản lý cơ sở tạo và phân công): ghi đồng thời Lead + ChiTietLead
    /// trong một giao dịch, rồi chấm điểm. Ban Giám đốc chỉ xem và tra cứu lead.</summary>
    public async Task<(Lead Lead, KetQuaChamDiem ChamDiem)> TaoAsync(UserScope u, LeadInput i, CancellationToken ct = default)
    {
        if (u.LaBGD) throw new KhongCoQuyenException("Ban Giám đốc chỉ xem và tra cứu lead, không tạo hay phân công lead.");
        if (!(u.LaTVV || u.LaQLCS)) throw new KhongCoQuyenException();
        string maTuVan, maCoSo;
        if (u.LaTVV) { maTuVan = u.MaNguoiDung; maCoSo = u.MaCoSo; }
        else
        {
            var tv = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == i.MaNguoiDung && n.MaVaiTro == VaiTroMa.TuVanVien
                                                                                  && n.TrangThai == TrangThaiNguoiDung.HoatDong, ct)
                     ?? throw new NghiepVuException("Vui lòng chọn tư vấn viên phụ trách.", nameof(i.MaNguoiDung));
            if (!u.ThayCoSo(tv.MaCoSo)) throw new KhongCoQuyenException();
            maTuVan = tv.MaNguoiDung; maCoSo = tv.MaCoSo;
        }
        await KiemTraInputAsync(i, null, maCoSo, ct);
        // ô "Khách hàng quay lại" do hệ thống xác định (bỏ qua giá trị gửi từ trình duyệt)
        var dkl = await KiemTraDangKyLaiAsync(i.HoTen, i.SDT, null, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var lead = new Lead
        {
            MaLead = await ids.TaoMaAsync(LoaiMa.Lead, ct), TrangThai = TrangThaiLead.Moi, MaNguoiDung = maTuVan, MaCoSo = maCoSo, NgayTao = clock.Now,
        };
        var ct2 = new ChiTietLead { MaLead = lead.MaLead };
        GanThongTin(lead, ct2, i);
        lead.MaKhachHang = dkl.MaKhachHang;
        ct2.KhachHangQuayLai = dkl.La;
        if (!u.LaTVV)
            await thongBao.ThemAsync(maTuVan, $"{u.HoTen} đã giao cho bạn lead mới {lead.MaLead} - {lead.HoTen}.", $"/Lead?chon={lead.MaLead}", ct);
        LeadFeatureCalculator.TinhLai(ct2, lead, [], clock.Now);
        lead.ChiTiet = ct2;
        db.Leads.Add(lead);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        var kq = await scoring.ChamDiemAsync([lead], false, ct);
        return (lead, kq);
    }

    /// <summary>UC_07 luồng phụ 2 - Cập nhật lead: kiểm tra hợp lệ, tính lại đặc trưng dẫn xuất và chấm lại điểm (UAT_10).</summary>
    public async Task<KetQuaChamDiem> CapNhatAsync(UserScope u, string maLead, LeadInput i, CancellationToken ct = default)
    {
        var lead = await LayAsync(u, maLead, true, ct);
        if (u.LaBGD) throw new KhongCoQuyenException("Ban Giám đốc chỉ xem lead, không chỉnh sửa.");
        if (TrangThaiLead.DaKetThuc(lead.TrangThai)) throw new NghiepVuException("Lead đã kết thúc (đã chuyển đổi/rời bỏ) nên không thể sửa hồ sơ.");
        await KiemTraInputAsync(i, maLead, lead.MaCoSo, ct);
        var doiDinhDanh = ChuanHoaTen(i.HoTen) != lead.HoTen || Validate.ChuanHoaSdt(i.SDT) != lead.SDT;
        GanThongTin(lead, lead.ChiTiet!, i);
        // đổi họ tên hoặc SĐT thì hệ thống xác định lại "Khách hàng quay lại"
        if (doiDinhDanh)
        {
            var dkl = await KiemTraDangKyLaiAsync(lead.HoTen, lead.SDT, maLead, ct);
            lead.MaKhachHang = dkl.MaKhachHang;
            lead.ChiTiet!.KhachHangQuayLai = dkl.La;
        }
        await scoring.TinhLaiDacTrungAsync([lead], ct);
        await db.SaveChangesAsync(ct);
        return await scoring.ChamDiemAsync([lead], false, ct);
    }

    /// <summary>Cập nhật trạng thái pipeline (UAT_12). "Đã chuyển đổi" phải đi qua luồng chuyển đổi.</summary>
    public async Task DoiTrangThaiAsync(UserScope u, string maLead, string trangThaiMoi, CancellationToken ct = default)
    {
        var lead = await LayAsync(u, maLead, true, ct);
        if (u.LaBGD) throw new KhongCoQuyenException("Ban Giám đốc chỉ xem lead.");
        if (lead.TrangThai == trangThaiMoi) return;
        if (trangThaiMoi == TrangThaiLead.DaChuyenDoi)
            throw new NghiepVuException("Dùng chức năng \"Chuyển đổi thành học viên\" để chuyển lead sang trạng thái Đã chuyển đổi.");
        if (!PipelineRules.CoTheChuyen(lead.TrangThai, trangThaiMoi))
            throw new NghiepVuException($"Không thể chuyển lead từ \"{lead.TrangThai}\" sang \"{trangThaiMoi}\".");
        if (trangThaiMoi == TrangThaiLead.RoiBo)
        {
            // chốt kết quả: tính đặc trưng lần cuối tại thời điểm chốt (bỏ lần tương tác chốt khỏi đặc trưng liên lạc), sau đó giữ cố định
            await scoring.TinhLaiDacTrungAsync([lead], ct, chotKetQua: true);
        }
        lead.TrangThai = trangThaiMoi;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>UC_08 - Ghi nhận lịch sử chăm sóc (một giao dịch: thêm nhật ký, chuyển giai đoạn, tính lại đặc trưng), sau đó chấm lại điểm.</summary>
    public async Task<KetQuaChamDiem> GhiNhanTuongTacAsync(UserScope u, string maLead, TuongTacInput i, CancellationToken ct = default)
    {
        var lead = await LayAsync(u, maLead, true, ct);
        if (!u.LaTVV || lead.MaNguoiDung != u.MaNguoiDung) throw new KhongCoQuyenException("Chỉ tư vấn viên phụ trách lead mới ghi nhận tương tác.");
        if (TrangThaiLead.DaKetThuc(lead.TrangThai)) throw new NghiepVuException("Lead đã kết thúc, không ghi nhận thêm tương tác.");
        if (string.IsNullOrEmpty(i.HinhThuc) || !DanhMuc.HinhThucTuongTac.Contains(i.HinhThuc))
            throw new NghiepVuException("Vui lòng chọn hình thức tương tác.", nameof(i.HinhThuc));
        Validate.BatBuoc(i.NoiDung, "nội dung trao đổi", nameof(i.NoiDung));
        Validate.BatBuoc(i.KetQua, "kết quả", nameof(i.KetQua));
        if (i.KetQua!.Length > 100) throw new NghiepVuException("Kết quả tối đa 100 ký tự.", nameof(i.KetQua));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.Now;
        db.LichSuChamSocs.Add(new LichSuChamSoc
        {
            MaLichSuChamSoc = await ids.TaoMaAsync(LoaiMa.LichSuChamSoc, ct), MaLead = maLead, MaNguoiDung = u.MaNguoiDung,
            NgayTuongTac = now, HinhThuc = i.HinhThuc, NoiDung = i.NoiDung!.Trim(), KetQua = i.KetQua.Trim(),
        });
        await db.SaveChangesAsync(ct);
        var moi = PipelineRules.TrangThaiSauTuongTac(lead.TrangThai, i.KetQua);
        if (moi != null) lead.TrangThai = moi;
        if (i.KetQua == DanhMuc.KetQuaDaLamTest) lead.ChiTiet!.DaLamTestDauVao = true;
        await scoring.TinhLaiDacTrungAsync([lead], ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await scoring.ChamDiemAsync([lead], false, ct);
    }

    /// <summary>
    /// UC_15 - Quản lý cơ sở điều chuyển lead giữa các tư vấn viên trong cơ sở (UAT_25); Ban Giám đốc chỉ xem và tra cứu.
    /// Trong cùng giao dịch: đổi người phụ trách, gửi thông báo cho tư vấn viên mới (lead được giao) và tư vấn viên cũ (lead đã chuyển đi).
    /// </summary>
    public async Task<int> PhanCongAsync(UserScope u, IReadOnlyList<string> maLeads, string maTuVan, CancellationToken ct = default)
    {
        if (!u.LaQLCS) throw new KhongCoQuyenException("Chỉ Quản lý cơ sở được điều chuyển lead.");
        var tv = await db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaNguoiDung == maTuVan && n.MaVaiTro == VaiTroMa.TuVanVien
                                                                           && n.TrangThai == TrangThaiNguoiDung.HoatDong, ct)
                 ?? throw new NghiepVuException("Tư vấn viên được chọn không hợp lệ hoặc đã bị khóa.");
        var leads = await PhamVi(u).Where(l => maLeads.Contains(l.MaLead)).ToListAsync(ct);
        if (leads.Count == 0) throw new NghiepVuException("Vui lòng chọn ít nhất một lead.");
        foreach (var l in leads)
        {
            if (TrangThaiLead.DaKetThuc(l.TrangThai)) throw new NghiepVuException($"Lead {l.MaLead} đã kết thúc, không điều chuyển được.");
            if (l.MaCoSo != tv.MaCoSo) throw new NghiepVuException($"Lead {l.MaLead} thuộc cơ sở khác với tư vấn viên được chọn.");
        }
        var doi = leads.Where(l => l.MaNguoiDung != tv.MaNguoiDung).ToList();
        if (doi.Count == 0) throw new NghiepVuException($"Các lead đã chọn đang do {tv.HoTen} phụ trách.");
        var tenCu = await db.NguoiDungs.AsNoTracking().Where(n => doi.Select(l => l.MaNguoiDung).Contains(n.MaNguoiDung))
            .ToDictionaryAsync(n => n.MaNguoiDung, n => n.HoTen, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var nhom in doi.GroupBy(l => l.MaNguoiDung))
        {
            var ds = nhom.ToList();
            var moTa = ds.Count == 1 ? $"lead {ds[0].MaLead} - {ds[0].HoTen}" : $"{ds.Count} lead ({string.Join(", ", ds.Take(3).Select(l => l.MaLead))}{(ds.Count > 3 ? ", ..." : "")})";
            await thongBao.ThemAsync(nhom.Key, $"{u.HoTen} đã điều chuyển {moTa} của bạn sang tư vấn viên {tv.HoTen}.", "/Lead", ct);
            await thongBao.ThemAsync(tv.MaNguoiDung, $"{u.HoTen} đã chuyển cho bạn {moTa} (trước đây do {tenCu.GetValueOrDefault(nhom.Key)} phụ trách).",
                ds.Count == 1 ? $"/Lead?chon={ds[0].MaLead}" : "/Lead", ct);
            foreach (var l in ds) l.MaNguoiDung = tv.MaNguoiDung;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return doi.Count;
    }

    /// <summary>
    /// Trước khi hiển thị danh sách lead (mục 3.4.7.3): chấm lại điểm các lead đang xử lý trong phạm vi
    /// mà điểm đã cũ (chưa chấm từ mốc 06:00 gần nhất hoặc đặc trưng đã đổi). Trả về trạng thái dịch vụ dự đoán.
    /// </summary>
    public async Task<KetQuaChamDiem> LamMoiDiemAsync(UserScope u, CancellationToken ct = default)
    {
        var dang = await PhamVi(u).Include(l => l.ChiTiet).Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai)).ToListAsync(ct);
        return await scoring.ChamDiemAsync(dang, true, ct);
    }

    /// <summary>Lead cần nhắc lịch chăm sóc: kết quả gần nhất cho thấy cần liên hệ lại (yêu cầu "Nhắc lịch để tiếp tục chăm sóc").</summary>
    public async Task<List<LeadListItem>> NhacLichAsync(UserScope u, int top, CancellationToken ct = default)
    {
        var q = PhamVi(u).Where(l => TrangThaiLead.DangXuLy.Contains(l.TrangThai)
            && DanhMuc.KetQuaCanLienHeLai.Contains(l.LichSuChamSocs.OrderByDescending(x => x.NgayTuongTac).Select(x => x.KetQua).FirstOrDefault()));
        var ds = await TimKiemAsync(q, new LeadFilter { SapXep = "tuong_tac", PageSize = top }, ct);
        return ds.Items.ToList();
    }
}
