using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TIW.Crm.Business;
using TIW.Crm.Business.Services;
using TIW.Crm.Web.Infrastructure;

namespace TIW.Crm.Web.Controllers;

/// <summary>UC_10 Quản lý khách hàng (CSKH) / UC_09 Tra cứu khách hàng (tư vấn viên, quản lý).</summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class KhachHangController(DaoTaoService daoTao, TriAnService triAn, YeuCauService yeuCau) : CrmController
{
    /// <param name="chuaTriAn">Chỉ khách thân thiết / VIP chưa được tri ân trong số ngày này (mở từ thẻ chỉ số).</param>
    public async Task<IActionResult> Index(string? q, string? hang, BoLoc loc, int? chuaTriAn, int page = 1)
    {
        ViewBag.Q = q; ViewBag.Hang = hang; ViewBag.ChuaTriAn = chuaTriAn;
        await NapBoLocAsync(loc, VaiTroMa.TuVanVien);
        return View(await daoTao.KhachHangAsync(U, q, hang, page, loc: loc, chuaTriAnNgay: chuaTriAn));
    }

    public async Task<IActionResult> ChiTiet(string id)
    {
        var kh = await daoTao.LayKhachHangAsync(U, id);
        ViewBag.TriAn = await triAn.LichSuAsync(U, null, id, 50);
        ViewBag.ChuongTrinh = await triAn.ChuongTrinhAsync(true);
        ViewBag.YeuCau = (await yeuCau.DanhSachAsync(U, null, null, null)).Where(y => y.MaKhachHang == id).OrderByDescending(y => y.NgayTao).ToList();
        return View(kh);
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Sua(string id, KhachHangInput input)
    {
        await daoTao.CapNhatKhachHangAsync(U, id, input);
        ThongBao("Đã cập nhật thông tin khách hàng.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    /// <summary>Nút "hiện số" (số mặc định được che): CSKH và quản lý xem số đầy đủ của khách hàng trong phạm vi cơ sở; tư vấn viên không được.</summary>
    [HttpGet, Authorize(Roles = VaiTroMa.Cskh + "," + VaiTroMa.QuanLy)]
    public async Task<IActionResult> Sdt(string id)
    {
        var kh = await daoTao.LayKhachHangAsync(U, id);
        return Json(new { sdt = Fmt.Sdt(kh.SDT) });
    }

    /// <summary>Gợi ý khách hàng cho ô tìm kiếm (form yêu cầu hỗ trợ, ghi nhận tri ân).</summary>
    [HttpGet]
    public async Task<IActionResult> GoiY(string? q)
    {
        var ds = await daoTao.KhachHangAsync(U, q, null, 1, 12);
        var xemSdt = U.LaCSKH || U.LaQuanLy;   // cùng quy tắc với nút hiện số: tư vấn viên chỉ thấy số đã che
        return Json(ds.Items.Select(k => new { ma = k.MaKhachHang, nhan = $"{k.MaKhachHang} · {k.HoTen} · {(xemSdt ? k.SDT : Fmt.MaskSdt(k.SDT))} · HV: {k.HocVien}", k.HangThanhVien }));
    }
}

/// <summary>UC_11 Quản lý học viên + xếp lớp (UAT_18).</summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class HocVienController(DaoTaoService daoTao, ConversionService conversion) : CrmController
{
    public async Task<IActionResult> Index(string? q, string? trangThai, BoLoc loc, bool moi = false, int page = 1)
    {
        ViewBag.Q = q; ViewBag.TrangThai = trangThai; ViewBag.Moi = moi;
        ViewBag.SoMoi = await daoTao.DemHocVienMoiAsync(U);
        await NapBoLocAsync(loc, VaiTroMa.TuVanVien);
        return View(await daoTao.HocVienAsync(U, q, trangThai, moi, page, loc: loc));
    }

    public async Task<IActionResult> ChiTiet(string id)
    {
        var hv = await daoTao.LayHocVienAsync(U, id);
        if (U.LaCSKH)
        {
            ViewBag.LopSap = await conversion.LopSapKhaiGiangAsync(hv.MaCoSo, null);
            ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
            ViewBag.MaKhoaHoc = hv.LopHoc?.MaKhoaHoc;
            ViewBag.LopChuyen = await daoTao.LopChuyenDuocAsync(hv);
        }
        return View(hv);
    }

    /// <summary>Gợi ý học viên của cơ sở theo tên cho ô "Ghi danh mới" (kèm mã học viên, SĐT liên hệ).</summary>
    [HttpGet, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> GoiY(string? q)
    {
        var ds = await daoTao.GoiYHocVienAsync(U, q);
        return Json(ds.Select(h => new { ma = h.MaHocVien, nhan = $"{h.HoTen} · {h.MaHocVien} · {Fmt.Sdt(h.SDT)} · {h.TrangThai} ({h.MaLopHoc} - {h.TenKhoaHoc})" }));
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Sua(string id, HocVienInput input)
    {
        await daoTao.CapNhatHocVienAsync(U, id, input);
        ThongBao("Đã cập nhật học viên.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    /// <summary>Ghi danh học viên (đã hoàn thành khóa) vào lớp mới: chọn khóa học, rồi lớp, tick "Đã thanh toán".</summary>
    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> GhiDanh(string id, string maLopHoc, bool daThanhToan)
    {
        await daoTao.GhiDanhAsync(U, id, maLopHoc, daThanhToan);
        ThongBao($"Đã ghi danh học viên {id} vào lớp {maLopHoc} (đã thanh toán).");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }

    /// <summary>Chuyển học viên đang học / bảo lưu sang lớp khác cùng khóa.</summary>
    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> ChuyenLop(string id, string maLopMoi)
    {
        await daoTao.ChuyenLopAsync(U, id, maLopMoi);
        ThongBao($"Đã chuyển học viên {id} sang lớp {maLopMoi}.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}

/// <summary>UC_05 Quản lý khóa học (BGD/QLCS) / tra cứu khóa học.</summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class KhoaHocController(DaoTaoService daoTao, Data.CrmDbContext db) : CrmController
{
    public async Task<IActionResult> Index(string? sua)
    {
        ViewBag.Sua = sua;
        ViewBag.SoLop = await db.LopHocs.GroupBy(l => l.MaKhoaHoc).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        return View(await daoTao.KhoaHocAsync());
    }

    [HttpPost, Authorize(Roles = VaiTroMa.QuanLy)]
    public async Task<IActionResult> Luu(string? ma, KhoaHocInput input)
    {
        var m = await daoTao.LuuKhoaHocAsync(U, string.IsNullOrEmpty(ma) ? null : ma, input);
        ThongBao(string.IsNullOrEmpty(ma) ? $"Đã thêm khóa học {m}." : $"Đã cập nhật khóa học {m}.");
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>UC_13 Quản lý lớp học.</summary>
[Authorize(Roles = VaiTroMa.TatCa)]
public class LopHocController(DaoTaoService daoTao) : CrmController
{
    public async Task<IActionResult> Index(string? khoa, BoLoc loc, string? thoiGian = "sap")
    {
        ViewBag.Khoa = khoa; ViewBag.ThoiGian = thoiGian;
        ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
        await NapBoLocAsync(loc);
        return View(await daoTao.LopHocAsync(U, khoa, thoiGian, loc));
    }

    public async Task<IActionResult> ChiTiet(string id)
    {
        ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
        return View(await daoTao.LayLopAsync(U, id));
    }

    [HttpGet, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Tao()
    {
        ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
        return View(new LopHocInput { NgayBatDau = DateTime.Today.AddDays(14), NgayKetThucDuKien = DateTime.Today.AddDays(14 + 84) });
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Tao(LopHocInput input)
    {
        try
        {
            var ma = await daoTao.LuuLopAsync(U, null, input);
            ThongBao($"Đã mở lớp {ma}.");
            return RedirectToAction(nameof(ChiTiet), new { id = ma });
        }
        catch (NghiepVuException ex)
        {
            GhiLoi(ex);
            ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
            return View(input);
        }
    }

    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Sua(string id, LopHocInput input)
    {
        await daoTao.LuuLopAsync(U, id, input);
        ThongBao("Đã cập nhật lớp học.");
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}

/// <summary>UC_12 Quản lý ghi danh (chỉ ghi danh khi đã thanh toán toàn bộ học phí).</summary>
[Authorize(Roles = VaiTroMa.Cskh + "," + VaiTroMa.QuanLy)]
public class GhiDanhController(DaoTaoService daoTao, ConversionService conversion) : CrmController
{
    public async Task<IActionResult> Index(string? q, string? lop, BoLoc loc, int page = 1)
    {
        ViewBag.Q = q; ViewBag.Lop = lop;
        if (U.LaCSKH)
        {
            ViewBag.LopConCho = await conversion.LopConChoAsync(U.MaCoSo, null);
            ViewBag.KhoaHoc = await daoTao.KhoaHocAsync();
        }
        await NapBoLocAsync(loc, VaiTroMa.TuVanVien);
        ViewBag.TongHocPhi = await daoTao.TongHocPhiAsync(U, q, lop, loc);
        return View(await daoTao.GhiDanhAsync(U, q, lop, page, loc: loc));
    }

    /// <summary>"Ghi danh mới": chọn học viên từ gợi ý theo tên (mã học viên gửi qua ô ẩn), chọn khóa học rồi lớp, tick "Đã thanh toán".</summary>
    [HttpPost, Authorize(Roles = VaiTroMa.Cskh)]
    public async Task<IActionResult> Tao(string? maHocVien, string maLopHoc, bool daThanhToan)
    {
        await daoTao.GhiDanhAsync(U, maHocVien?.Trim() ?? "", maLopHoc, daThanhToan);
        ThongBao($"Đã ghi danh học viên {maHocVien} vào lớp {maLopHoc} (đã thanh toán).");
        return RedirectToAction(nameof(Index));
    }
}
