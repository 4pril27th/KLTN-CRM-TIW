using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TIW.Crm.Business;
using TIW.Crm.Business.Rules;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>UC_07 Quản lý lead, UC_08 Ghi nhận lịch sử chăm sóc, phân công và điều chuyển lead (QLCS), chuyển đổi lead.
/// Ban Giám đốc chỉ xem và tra cứu lead (không tạo, sửa, đổi trạng thái hay điều chuyển).</summary>
[Authorize(Roles = VaiTroMa.XemLead)]
public class LeadController(LeadService leads, ConversionService conversion, DaoTaoService daoTao) : CrmController
{
    /// <summary>Vai trò được ghi dữ liệu lead: tư vấn viên (lead của mình) và quản lý cơ sở.</summary>
    private const string GhiLead = VaiTroMa.TuVanVien + "," + VaiTroMa.QuanLyCoSo;

    public async Task<IActionResult> Index(LeadFilter f, BoLoc loc, string? chon)
    {
        var u = U;
        if (!u.LaTVV)
        {
            // bộ lọc chung: cơ sở (Ban Giám đốc) + tư vấn viên; vẫn nhận tham số MaTuVan / MaCoSo cũ
            f.MaCoSo = loc.CoSoLoc(u) ?? (u.LaBGD ? f.MaCoSo : null);
            f.MaTuVan = loc.NvLoc ?? f.MaTuVan;
            loc.CoSo ??= f.MaCoSo; loc.Nv ??= f.MaTuVan;
            await NapBoLocAsync(loc, VaiTroMa.TuVanVien);
        }
        var kq = await leads.LamMoiDiemAsync(u);
        ViewBag.DiemKhaDung = kq.DichVuKhaDung;
        ViewBag.ThongBaoDiem = kq.ThongBao;
        if (!u.LaTVV) f.PageSize = 15;
        var ds = await leads.TimKiemAsync(u, f);
        ViewBag.Dem = await leads.DemTheoTrangThaiAsync(u, f);
        ViewBag.Nguon = await leads.NguonLeadAsync(false);
        ViewBag.TuVan = u.LaTVV ? [] : await leads.TuVanVienAsync(u.LaBGD ? null : u.MaCoSo);
        ViewBag.Filter = f;
        var ma = chon ?? ds.Items.FirstOrDefault()?.MaLead;
        if (u.LaTVV && ma != null)
        {
            ViewBag.Chon = await leads.LayAsync(u, ma);
            var lichSu = await leads.LichSuAsync(ma);
            ViewBag.LichSu = lichSu.Take(3).ToList();
            ViewBag.SoLichSu = lichSu.Count;
        }
        return View(u.LaTVV ? "Index" : "QuanLy", ds);
    }

    [HttpGet]
    public async Task<IActionResult> KiemTraSdt(string sdt, string? ma)
    {
        var so = TIW.Crm.Business.Rules.Validate.ChuanHoaSdt(sdt);
        if (!TIW.Crm.Business.Rules.Validate.LaSdt(so)) return Json(new { hopLe = false, thongDiep = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0." });
        var t = await leads.KiemTraSdtAsync(U, so, ma);
        return Json(new
        {
            hopLe = !t.TonTai, trung = t.TonTai, t.MaLead, t.HoTen, t.TenTuVan, t.TrangThai, t.CuaToi, t.MaKhachHang, t.TenKhachHang,
            thongDiep = t.TonTai
                ? $"Đã tồn tại ở lead {t.MaLead} - {t.HoTen} (tư vấn viên: {t.TenTuVan}, trạng thái: {t.TrangThai})."
                : "Số điện thoại hợp lệ, không trùng lead đang xử lý.",
        });
    }

    /// <summary>Ô "Khách hàng quay lại" (chỉ đọc): hệ thống tự đánh dấu khi họ tên và SĐT trùng khách hàng hoặc lead cũ;
    /// chỉ trùng SĐT (khác họ tên) thì trả về cảnh báo trùng.</summary>
    [HttpGet]
    public async Task<IActionResult> KiemTraDangKyLai(string? hoTen, string? sdt, string? ma)
    {
        var t = await leads.KiemTraDangKyLaiAsync(hoTen, sdt, ma);
        return Json(new { la = t.La, maKhachHang = t.MaKhachHang, moTa = t.MoTa, canhBao = t.CanhBao });
    }

    /// <summary>Nút "hiện số" trên danh sách lead (số mặc định được che): trả về số đầy đủ của lead trong phạm vi được xem.</summary>
    [HttpGet]
    public async Task<IActionResult> Sdt(string id)
    {
        var lead = await leads.LayAsync(U, id);
        return Json(new { sdt = Fmt.Sdt(lead.SDT) });
    }

    [HttpGet, Authorize(Roles = GhiLead)]
    public async Task<IActionResult> Tao()
    {
        await NapDanhMuc();
        return View(new LeadInput { DoiTuong = "Học sinh" });
    }

    [HttpPost, Authorize(Roles = GhiLead)]
    public async Task<IActionResult> Tao(LeadInput input)
    {
        try
        {
            var (lead, kq) = await leads.TaoAsync(U, input);
            ThongBao($"Đã tạo lead {lead.MaLead} - {lead.HoTen} với trạng thái Mới.");
            var canhBao = new List<string>();
            // UAT_07: cảnh báo học viên chưa đủ 18 tuổi (khi chuyển đổi bắt buộc có người bảo hộ làm khách hàng)
            if (lead.NgaySinhHocVien is { } ns && KhachHangRules.TuoiDayDu(ns, lead.NgayTao) is var tuoi && tuoi < KhachHangRules.TuoiTruongThanh)
                canhBao.Add($"Học viên {tuoi} tuổi, chưa đủ 18 tuổi: khi chuyển đổi cần nhập thông tin người bảo hộ làm khách hàng.");
            if ((await leads.KiemTraDangKyLaiAsync(lead.HoTen, lead.SDT, lead.MaLead)).CanhBao is string trungSdt) canhBao.Add(trungSdt);
            if (kq.ThongBao != null) canhBao.Add(kq.ThongBao);
            if (canhBao.Count > 0) CanhBao(string.Join(" ", canhBao));
            return U.LaTVV ? RedirectToAction(nameof(Index), new { chon = lead.MaLead }) : RedirectToAction(nameof(ChiTiet), new { id = lead.MaLead });
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            await NapDanhMuc();
            return View(input);
        }
    }

    public async Task<IActionResult> ChiTiet(string id)
    {
        var lead = await leads.LayAsync(U, id);
        ViewBag.LichSu = await leads.LichSuAsync(id);
        ViewBag.DangKyLai = await leads.KiemTraDangKyLaiAsync(lead.HoTen, lead.SDT, lead.MaLead);
        if (U.LaQLCS && !TrangThaiLead.DaKetThuc(lead.TrangThai))
            ViewBag.TuVan = (await leads.TuVanVienAsync(lead.MaCoSo)).Where(t => t.MaNguoiDung != lead.MaNguoiDung).ToList();
        return View(lead);
    }

    [HttpGet, Authorize(Roles = GhiLead)]
    public async Task<IActionResult> Sua(string id)
    {
        var l = await leads.LayAsync(U, id);
        await NapDanhMuc(l.MaCoSo);
        ViewBag.Lead = l;
        var c = l.ChiTiet!;
        return View(new LeadInput
        {
            HoTen = l.HoTen, GioiTinh = l.GioiTinh, SDT = l.SDT, NguoiLienHeLaPhuHuynh = l.HoTenHocVien != null && l.HoTenHocVien != l.HoTen,
            HoTenHocVien = l.HoTenHocVien, NgaySinhHocVien = l.NgaySinhHocVien, NguonLead = c.NguonLead, KenhTiepCan = c.KenhTiepCan, DoiTuong = c.DoiTuong,
            BandDiemHienTai = c.BandDiemHienTai, MucTieuBandDiem = c.MucTieuBandDiem, ThoiHanThi = l.ThoiHanThi, DaLamTestDauVao = c.DaLamTestDauVao,
            MaKhachHang = l.MaKhachHang, MaNguoiDung = l.MaNguoiDung, MaKhoaHoc = l.MaKhoaHoc, MaLopHoc = l.MaLopHoc,
        });
    }

    [HttpPost, Authorize(Roles = GhiLead)]
    public async Task<IActionResult> Sua(string id, LeadInput input)
    {
        try
        {
            var kq = await leads.CapNhatAsync(U, id, input);
            ThongBao("Đã cập nhật thông tin lead, các đặc trưng dẫn xuất và điểm dự đoán đã được tính lại.");
            if (kq.ThongBao != null) CanhBao(kq.ThongBao);
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            var l = await leads.LayAsync(U, id);
            await NapDanhMuc(l.MaCoSo);
            ViewBag.Lead = l;
            return View(input);
        }
    }

    [HttpPost, Authorize(Roles = GhiLead)]
    public async Task<IActionResult> DoiTrangThai(string id, string trangThai)
    {
        await leads.DoiTrangThaiAsync(U, id, trangThai);
        ThongBao($"Đã cập nhật trạng thái lead {id} thành \"{trangThai}\".");
        return QuayLai(Url.Action(nameof(Index), new { chon = id })!);
    }

    [HttpPost, Authorize(Roles = VaiTroMa.TuVanVien)]
    public async Task<IActionResult> GhiNhanTuongTac(string id, TuongTacInput input)
    {
        var kq = await leads.GhiNhanTuongTacAsync(U, id, input);
        ThongBao("Đã ghi nhận tương tác mới vào lịch sử chăm sóc.");
        if (kq.ThongBao != null) CanhBao(kq.ThongBao);
        return QuayLai(Url.Action(nameof(Index), new { chon = id })!);
    }

    /// <summary>UC_15 - Quản lý cơ sở điều chuyển lead sang tư vấn viên khác trong cơ sở.</summary>
    [HttpPost, Authorize(Roles = VaiTroMa.QuanLyCoSo)]
    public async Task<IActionResult> PhanCong(List<string> maLeads, string maTuVan)
    {
        var n = await leads.PhanCongAsync(U, maLeads, maTuVan);
        ThongBao($"Đã điều chuyển {n} lead. Tư vấn viên cũ và tư vấn viên mới đều đã nhận được thông báo.");
        return QuayLai(Url.Action(nameof(Index))!);
    }

    [HttpGet, Authorize(Roles = VaiTroMa.TuVanVien)]
    public async Task<IActionResult> ChuyenDoi(string id)
    {
        var tt = await conversion.LayThongTinAsync(U, id);
        ViewBag.ThongTin = tt;
        var l = tt.Lead;
        return View(new ChuyenDoiInput
        {
            HoTenHocVien = l.HoTenHocVien ?? l.HoTen, NgaySinhHocVien = l.NgaySinhHocVien,
            GioiTinhHocVien = l.HoTenHocVien == null || l.HoTenHocVien == l.HoTen ? l.GioiTinh : null,
            HoTenKhachHang = l.HoTenHocVien != null && l.HoTenHocVien != l.HoTen ? l.HoTen : null,
            GioiTinhKhachHang = l.HoTenHocVien != null && l.HoTenHocVien != l.HoTen ? l.GioiTinh : null,
            QuanHe = l.GioiTinh == "Nữ" ? "Mẹ" : l.GioiTinh == "Nam" ? "Cha" : null, SdtKhachHang = l.SDT,
            MaKhoaHoc = l.MaKhoaHoc ?? GoiYKhoaHoc(l.ChiTiet?.MucTieuBandDiem),
            MaLopHoc = l.MaLopHoc,
        });
    }

    [HttpPost, Authorize(Roles = VaiTroMa.TuVanVien)]
    public async Task<IActionResult> ChuyenDoi(string id, ChuyenDoiInput input)
    {
        try
        {
            var kq = await conversion.ChuyenDoiAsync(U, id, input);
            ThongBao($"Đã chuyển đổi lead {id} thành học viên {kq.MaHocVien} (khách hàng {kq.MaKhachHang}), ghi danh lớp {kq.MaLopHoc} ({kq.MaGhiDanh}, đã thanh toán). Bộ phận CSKH đã nhận được thông báo.");
            return RedirectToAction(nameof(ChiTiet), new { id });
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            ViewBag.ThongTin = await conversion.LayThongTinAsync(U, id);
            return View(input);
        }
    }

    [HttpGet]
    public async Task<IActionResult> LopConCho(string maKhoaHoc)
    {
        var ds = await conversion.LopConChoAsync(U.MaCoSo, maKhoaHoc);
        return Json(ds.Select(l => new { l.MaLopHoc, ten = $"{l.MaLopHoc} · {l.NgayTrongTuan} {l.CaHoc} · khai giảng {Fmt.Ngay(l.NgayBatDau)} · {l.SiSo}/{l.SiSoToiDa}" }));
    }

    private static string? GoiYKhoaHoc(decimal? mucTieu) => mucTieu switch
    {
        null => null, <= 5.0m => "KHOA01", <= 5.5m => "KHOA02", <= 6.5m => "KHOA03", <= 7.0m => "KHOA04", _ => "KHOA05",
    };

    private async Task NapDanhMuc(string? maCoSoLead = null)
    {
        ViewBag.Nguon = await leads.NguonLeadAsync();
        ViewBag.TuVan = U.LaTVV ? [] : await leads.TuVanVienAsync(U.MaCoSo);
        ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
        // lớp dự kiến: lớp sắp khai giảng của cơ sở phụ trách lead
        ViewBag.LopDuKien = await leads.LopDuKienAsync(maCoSoLead ?? U.MaCoSo, null);
    }
}
