"""Kiểm thử chấp nhận người dùng (UAT_01 - UAT_41, khóa luận mục 3.5.2.3) chạy tự động trên ứng dụng đang chạy.

UAT_37 - UAT_41 kiểm thử các chức năng bổ sung: thanh toán khi chuyển đổi, khách hàng đăng ký lại,
danh sách ưu tiên liên hệ, điều chuyển xử lý yêu cầu hỗ trợ, phân tích theo vai trò.

Yêu cầu: web app tại http://localhost:5080 và dịch vụ dự đoán tại http://127.0.0.1:8000.
Chạy:
    ml-service\\.venv\\Scripts\\python.exe tests\\e2e\\kiem_thu_e2e.py            # UAT_01 - UAT_41 (trừ UAT_14)
    ml-service\\.venv\\Scripts\\python.exe tests\\e2e\\kiem_thu_e2e.py --khong-ml  # UAT_14: chạy khi ĐÃ TẮT dịch vụ dự đoán
Lưu ý: script TẠO DỮ LIỆU MỚI (lead, học viên, yêu cầu, tài khoản...) trong CSDL -> chạy xong nên drop DB để seed lại.
"""
import datetime as dt
import html as html_lib
import http.cookiejar
import json
import os
import random
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

# Console Windows mặc định cp1252/cp1258 không in được tiếng Việt -> ép UTF-8
sys.stdout.reconfigure(encoding="utf-8")
sys.stderr.reconfigure(encoding="utf-8")

THAM_SO = [a for a in sys.argv[1:] if not a.startswith("--")]
KHONG_ML = "--khong-ml" in sys.argv
BASE = THAM_SO[0] if THAM_SO else "http://localhost:5080"
MK = "Tiw@2026"
GOC = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HOM_NAY = dt.date.today()

# Mức ưu tiên theo khóa luận (Bảng 3.49 - 3.54)
UU_TIEN = {1: "Cao", 2: "Cao", 3: "Cao", 4: "Trung bình", 5: "Cao", 6: "Cao", 7: "Cao", 8: "Cao", 9: "Trung bình", 10: "Trung bình",
           11: "Cao", 12: "Cao", 13: "Cao", 14: "Cao", 15: "Cao", 16: "Cao", 17: "Cao", 18: "Cao", 19: "Cao", 20: "Cao", 21: "Cao",
           22: "Trung bình", 23: "Trung bình", 24: "Trung bình", 25: "Cao", 26: "Trung bình", 27: "Cao", 28: "Cao", 29: "Cao", 30: "Thấp",
           31: "Cao", 32: "Cao", 33: "Trung bình", 34: "Cao", 35: "Trung bình", 36: "Trung bình",
           # Ca bổ sung ở đợt chỉnh sửa khóa luận (đã đưa vào các Bảng 3.49 - 3.53)
           37: "Cao", 38: "Trung bình", 39: "Cao", 40: "Cao", 41: "Trung bình"}
ket_qua = []


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


class Phien:
    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar), NoRedirect())

    def get(self, path):
        return self._req(urllib.request.Request(BASE + path))

    def post(self, path, data, token_from=None):
        html = self.get(token_from or path)[1] if token_from is not False else ""
        tok = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html)
        if tok:
            data = {**data, "__RequestVerificationToken": tok.group(1)}
        body = urllib.parse.urlencode(data, doseq=True).encode()
        return self._req(urllib.request.Request(BASE + path, data=body, headers={"Referer": BASE + (token_from or path)}))

    def _req(self, req):
        try:
            with self.op.open(req, timeout=60) as r:
                return r.status, r.read().decode("utf-8", "replace"), r.headers.get("Location")
        except urllib.error.HTTPError as e:
            return e.code, e.read().decode("utf-8", "replace"), e.headers.get("Location")


def kiem(ten, dk, chi_tiet=""):
    ket_qua.append((ten, bool(dk)))
    print(("  [ĐẠT]       " if dk else "  [KHÔNG ĐẠT] ") + ten + ("" if dk else f"  -> {chi_tiet}"))
    return bool(dk)


def dang_nhap(tk, mk=MK):
    p = Phien()
    st, html, loc = p.post("/TaiKhoan/DangNhap", {"taiKhoan": tk, "matKhau": mk})
    return p, st, loc, html


def trang_ok(p, path, chua=None):
    st, html, loc = p.get(path)
    ok = st == 200 and "Unhandled" not in html and "Exception" not in html and (chua is None or chua in html)
    kiem(f"  (trang) GET {path} -> {st}", ok, f"status={st} loc={loc} {'thiếu: ' + chua if chua and chua not in html else ''}")
    return html


def so(s):
    """Số định dạng vi-VN: 1.234,5 -> 1234.5"""
    return float(s.replace(".", "").replace(",", "."))


def ngau_nhien(n):
    return "".join(random.choice("0123456789") for _ in range(n))


def doi_mat_khau(p, cu, moi):
    return p.post("/TaiKhoan/DoiMatKhau", {"matKhauHienTai": cu, "matKhauMoi": moi, "xacNhanMatKhau": moi}, token_from="/TaiKhoan/DoiMatKhau")


def dem_tab(html, ten):
    m = re.search(re.escape(ten) + r' <span class="count">(\d+)</span>', html)
    return int(m.group(1)) if m else None


def tong_hien_thi(html):
    m = re.search(r"trên ([\d.]+) ", html)
    return int(m.group(1).replace(".", "")) if m else 0


def tao_lead(p, ho_ten, sdt, **them):
    data = {"HoTen": ho_ten, "SDT": sdt, "GioiTinh": "Nữ", "NguoiLienHeLaPhuHuynh": "false", "HoTenHocVien": "", "NgaySinhHocVien": "",
            "NguonLead": "Fanpage", "KenhTiepCan": "Messenger", "DoiTuong": "Sinh viên", "BandDiemHienTai": "5.0", "MucTieuBandDiem": "6.5",
            "ThoiHanThi": (HOM_NAY + dt.timedelta(days=150)).isoformat(), "DaLamTestDauVao": "false", "MaKhachHang": "",
            "MaKhoaHoc": "KHOA03", "MaLopHoc": ""}
    data.update(them)
    st, html, loc = p.post("/Lead/Tao", data, token_from="/Lead/Tao")
    m = re.search(r"chon=(LD\d+)", loc or "") or re.search(r"/Lead/ChiTiet/(LD\d+)", loc or "")
    return (m.group(1) if m else None), st, html, loc


def lop_con_cho(html, khoa=None):
    """Các lớp chọn được trong ô chọn lớp (lớp kín chỗ có thuộc tính disabled nên bị loại)."""
    return [(m, k) for m, k in re.findall(r'<option value="(LH\d+)" data-khoa="(KHOA\d+)"(?: selected="selected")?>', html) if khoa in (None, k)]


def thong_bao(p):
    """Nội dung các thông báo trên trang /ThongBao của người dùng."""
    return [html_lib.unescape(t) for t in re.findall(r'<a href="/ThongBao/Mo/TB\d+">([^<]+)</a>', p.get("/ThongBao")[1])]


def tao_tai_khoan(bgd, ho_ten, vai_tro, mk_tam="TamThoi123"):
    cccd, sdt = "001" + ngau_nhien(9), "03" + ngau_nhien(8)
    data = {"HoTen": ho_ten, "GioiTinh": "Nam", "NgaySinh": "1998-05-05", "CCCD": cccd, "SDT": sdt, "DiaChi": "Hà Nội",
            "MaVaiTro": vai_tro, "MaCoSo": "CS01", "TaiKhoan": "", "MatKhauTam": mk_tam}
    st, html, loc = bgd.post("/NguoiDung/Tao", data, token_from="/NguoiDung/Tao")
    trang = bgd.get(loc)[1] if loc else ""
    tk = re.search(r"tài khoản <b>([a-z0-9._]+)</b> · mật khẩu tạm", trang)
    ds = bgd.get("/NguoiDung?q=" + urllib.parse.quote(ho_ten))[1]
    ma = re.search(r"/NguoiDung/Sua/(ND\d+)", ds)
    return {"st": st, "html": html, "tk": tk.group(1) if tk else None, "ma": ma.group(1) if ma else None, "ds": ds, "data": data}


# ===================================================================================================
if KHONG_ML:
    print("== UAT_14: dịch vụ dự đoán KHÔNG phản hồi (đã tắt FastAPI) ==")
    log_path = os.path.join(GOC, "src", "TIW.Crm.Web", "logs", f"tiw-crm-{HOM_NAY:%Y%m%d}.log")
    co_truoc = os.path.getsize(log_path) if os.path.exists(log_path) else 0
    p, st, loc, _ = dang_nhap("thuha")
    t0 = time.time()
    st, html, _ = p.get("/Lead")
    tg = time.time() - t0
    kiem("UAT_14 Danh sách lead vẫn hiển thị đầy đủ (không treo giao diện)", st == 200 and len(re.findall(r"chon=(LD\d+)", html)) > 0 and tg < 10, f"{st} {tg:.1f}s")
    kiem("UAT_14 Không kèm điểm, có thông báo điểm tạm thời chưa khả dụng",
         "tạm thời chưa khả dụng" in html and "<span class='pct'>" not in html, "thiếu thông báo hoặc vẫn hiện điểm")
    ma, st, html, loc = tao_lead(p, "Kiểm Thử Mất Kết Nối", "09" + ngau_nhien(8))
    kiem("UAT_14 Vẫn tạo lead được khi dịch vụ dự đoán ngừng", ma is not None, f"{st} {loc}")
    if ma:
        st, _, _ = p.post(f"/Lead/GhiNhanTuongTac/{ma}", {"HinhThuc": "Gọi điện", "NoiDung": "Gọi lần đầu (UAT_14).", "KetQua": "Cần gọi lại"},
                          token_from=f"/Lead?chon={ma}")
        html = p.get(f"/Lead/ChiTiet/{ma}")[1]
        kiem("UAT_14 Vẫn ghi nhận chăm sóc được khi dịch vụ dự đoán ngừng", st == 302 and "Gọi lần đầu (UAT_14)" in html, st)
    time.sleep(1.5)
    noi_dung_log = open(log_path, encoding="utf-8", errors="replace").read()[co_truoc:] if os.path.exists(log_path) else ""
    kiem("UAT_14 Lỗi được ghi vào nhật ký ứng dụng", "dịch vụ dự đoán" in noi_dung_log.lower(), log_path)
    dat = sum(1 for _, d in ket_qua if d)
    print(f"\nKẾT QUẢ UAT_14: {dat}/{len(ket_qua)} kiểm tra đạt")
    sys.exit(0 if dat == len(ket_qua) else 1)

# ===================================================================================================
print("== Nhóm 1: Chức năng chung (Bảng 3.49) ==")
p, st, loc, _ = dang_nhap("thuha")
html = p.get("/")[1] if st == 302 else ""
kiem("UAT_01 Đăng nhập hợp lệ (tư vấn viên) chuyển tới Tổng quan", st == 302 and loc in ("/", "/TongQuan"), f"{st} {loc}")
kiem("UAT_01 Họ tên và vai trò hiển thị đúng trên thanh điều hướng",
     '<div class="name">Nguyễn Thu Hà</div>' in html and "Tư vấn viên" in html and "Lead của tôi" in html)

sai, st, loc, html = dang_nhap("thuha", "sai-mat-khau1")
kiem("UAT_02 Sai mật khẩu bị từ chối, báo lỗi chung (không nói sai tên hay mật khẩu)",
     st == 200 and "Đăng nhập không thành công" in html and "Tên tài khoản hoặc mật khẩu không đúng" in html, st)
st, _, loc = sai.get("/")
kiem("UAT_02 Không tạo phiên làm việc (vào trang chủ bị đưa về đăng nhập)", st == 302 and "DangNhap" in (loc or ""), f"{st} {loc}")

cskh, *_ = dang_nhap("minhkhoa")
html = cskh.get("/")[1]
kiem("UAT_03 Thanh điều hướng CSKH chỉ có mục của CSKH & quản lý lớp học",
     all(x in html for x in ('href="/YeuCau"', 'href="/TriAn"', 'href="/LopHoc"')) and "Lead của tôi" not in html and 'href="/BaoCao"' not in html)
kiem("UC_06 CSKH có mục 'Chương trình tri ân' trên thanh điều hướng", 'href="/TriAn/ChuongTrinh"' in html)
html = trang_ok(cskh, "/TriAn/ChuongTrinh", "Danh mục chỉ để xem")
st_ct, _, loc_ct = cskh.post("/TriAn/LuuChuongTrinh", {"TenHoatDong": "Thử CSKH", "DieuKienApDung": "x", "MoTa": "x", "TrangThai": "Đang áp dụng"},
                             token_from="/TriAn")
kiem("UC_06 CSKH chỉ xem danh mục chương trình tri ân: không có form thêm/sửa, gửi thẳng bị chặn",
     "/TriAn/LuuChuongTrinh" not in html and "?sua=" not in html and (st_ct == 403 or "KhongCoQuyen" in (loc_ct or "")), f"{st_ct} {loc_ct}")
st, html, loc = cskh.get("/Lead")
kiem("UAT_03 CSKH truy cập trực tiếp trang Lead của tư vấn viên bị chặn", st == 403 or (st == 302 and "KhongCoQuyen" in (loc or "")), f"{st} {loc}")

# UAT_04 đổi mật khẩu (dùng tài khoản minhanh, cuối cùng đổi lại mật khẩu cũ)
mk_moi = "DoiMoi2026"
nv4, *_ = dang_nhap("minhanh")
st, html, _ = doi_mat_khau(nv4, "SaiHienTai99", mk_moi)
kiem("UAT_04 Bước 3: sai mật khẩu hiện tại bị từ chối", st == 200 and "Mật khẩu hiện tại không đúng" in html, st)
st, html, _ = doi_mat_khau(nv4, MK, "ngan1")
kiem("UAT_04 Mật khẩu mới yếu (dưới 8 ký tự) bị từ chối", st == 200 and "tối thiểu 8 ký tự" in html, st)
st, _, loc = doi_mat_khau(nv4, MK, mk_moi)
kiem("UAT_04 Bước 4: mật khẩu hợp lệ được cập nhật", st == 302, f"{st} {loc}")
nv4.post("/TaiKhoan/DangXuat", {}, token_from="/")
_, st_moi, _, _ = dang_nhap("minhanh", mk_moi)
_, st_cu, _, html_cu = dang_nhap("minhanh", MK)
kiem("UAT_04 Bước 5: đăng nhập bằng mật khẩu mới thành công, mật khẩu cũ không dùng được",
     st_moi == 302 and st_cu == 200 and "Đăng nhập không thành công" in html_cu, f"mới={st_moi} cũ={st_cu}")
nv4, *_ = dang_nhap("minhanh", mk_moi)
doi_mat_khau(nv4, mk_moi, MK)   # trả lại mật khẩu chung

print("== Nhóm 2: Tư vấn viên (Bảng 3.50) ==")
ql, *_ = dang_nhap("hongvan")
trang_ok(p, "/", "lead cần liên hệ")
html = trang_ok(p, "/Lead", "Danh sách lead được phân cho tôi")
ma_dau = re.findall(r"chon=(LD\d+)", html)
diem = [int(x) for x in re.findall(r"<span class='pct'>(\d+)%</span>", html)]
kiem("UAT_06 Danh sách có điểm dự đoán, mặc định xếp theo điểm giảm dần", len(diem) > 1 and diem == sorted(diem, reverse=True), diem[:10])
kiem("UC_07 Danh sách lead: bấm tên lead mở trang chi tiết, bấm vùng khác của dòng mở khung thông tin bên phải",
     ma_dau and f'<a class="lead-name" href="/Lead/ChiTiet/{ma_dau[0]}"' in html and "event.stopPropagation()" in html)
html_tv = p.get("/")[1]
html_ct_ta = trang_ok(p, "/TriAn/ChuongTrinh", "Danh mục chỉ để xem")
st_ta, _, loc_ta = p.post("/TriAn/LuuChuongTrinh", {"TenHoatDong": "Thử TVV", "HangToiThieu": "Thường", "Dip": "SinhNhat", "TrangThai": "Đang áp dụng"},
                          token_from="/TriAn/ChuongTrinh")
st_ls, _, loc_ls = p.get("/TriAn")
kiem("UC_06 Tư vấn viên có mục 'Chương trình tri ân' chỉ để xem: không có form thêm/sửa, gửi thẳng bị chặn, không mở được lịch sử tri ân",
     'href="/TriAn/ChuongTrinh"' in html_tv and "/TriAn/LuuChuongTrinh" not in html_ct_ta and "?sua=" not in html_ct_ta
     and (st_ta == 403 or "KhongCoQuyen" in (loc_ta or "")) and (st_ls == 403 or "KhongCoQuyen" in (loc_ls or "")),
     f"{st_ta} {loc_ta} | {st_ls} {loc_ls}")
lead_khac =re.search(r'name="maLeads" value="(LD\d+)"', ql.get("/Lead?MaTuVan=ND003")[1])
st, _, loc = p.get(f"/Lead/ChiTiet/{lead_khac.group(1)}") if lead_khac else (0, "", "")
kiem("UAT_06 Không xem được lead của tư vấn viên khác", st in (403, 404) or "KhongCoQuyen" in (loc or ""), f"{st} {loc}")
dang = dem_tab(html, "Đang tư vấn")
html_dang = p.get("/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn"))[1]
kiem("UAT_06 Số lượng ở thẻ trạng thái 'Đang tư vấn' đúng với danh sách", dang is not None and dang == tong_hien_thi(html_dang), f"thẻ={dang} ds={tong_hien_thi(html_dang)}")
html_loc = p.get("/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn") + "&NguonLead=Fanpage&MucDiem=cao")[1]
diem_loc = [int(x) for x in re.findall(r"<span class='pct'>(\d+)%</span>", html_loc)]
kiem("UAT_06 Lọc nguồn Fanpage + mức Cao chỉ còn lead mức Cao", tong_hien_thi(html_loc) <= tong_hien_thi(html_dang) and all(d >= 70 for d in diem_loc),
     diem_loc)
trang_ok(p, "/DuDoan", "Xếp hạng lead theo điểm")
st, html_ct, _ = p.get(f"/Lead?chon={ma_dau[0]}")
diem_ds = re.search(r'<div class="big">(\d+%)</div>', html_ct)
html = trang_ok(p, "/DuDoan/Lead/" + ma_dau[0], "Biến động điểm dự đoán")
kiem("UAT_13 Trang điểm có %, mức, biểu đồ biến động, dữ liệu đầu vào, mức độ quan trọng đặc trưng",
     "polyline" in html and "Mức độ quan trọng của đặc trưng" in html and re.search(r"Mức (cao|trung bình|thấp)", html) is not None)
kiem("UAT_13 Bảng dữ liệu đầu vào có đặc trưng liên lạc mới (ngày từ lần liên lạc được, không nghe máy liên tiếp, khách hàng quay lại); "
     "số ngày từ lần tương tác gần nhất chỉ để nhắc liên hệ",
     all(x in html for x in ("Ngày từ lần liên lạc được gần nhất", "Số lần không nghe máy liên tiếp", "Khách hàng quay lại</dt>",
                             "không đưa vào mô hình", "Đóng góp (điểm %)")))
kiem("UAT_13 Điểm ở danh sách và ở trang chi tiết là cùng một giá trị", diem_ds is not None and diem_ds.group(1) in html,
     diem_ds.group(1) if diem_ds else None)
for path in ["/KhachHang", "/HocVien", "/KhoaHoc", "/Lead/Tao"]:
    trang_ok(p, path)
# UC_09: tư vấn viên xem được số điện thoại khách hàng (dạng che, bấm biểu tượng mắt để hiện đủ)
h_kh_tvv = p.get("/KhachHang")[1]
ma_kh_tvv = re.search(r"data-sdt-url='/KhachHang/Sdt/(KH\d+)'", h_kh_tvv)
st_sdt, j_sdt, _ = p.get(f"/KhachHang/Sdt/{ma_kh_tvv.group(1)}") if ma_kh_tvv else (None, "", None)
kiem("UC_09 Tư vấn viên xem được số điện thoại khách hàng trong danh mục khách hàng (nút hiện số trả về số đầy đủ)",
     ma_kh_tvv is not None and st_sdt == 200 and re.search(r'"sdt":"0\d{3} \d{3} \d{3}"', j_sdt) is not None, f"{st_sdt} {j_sdt[:80]}")

# UAT_07 tạo lead mới (học viên 14 tuổi, phụ huynh liên hệ)
tab_truoc = p.get("/Lead")[1]
sdt = "09" + ngau_nhien(8)
ns14 = HOM_NAY.replace(year=HOM_NAY.year - 14) - dt.timedelta(days=30)
form_tao = p.get("/Lead/Tao")[1]
lop_dk = (lop_con_cho(form_tao, "KHOA02") or [("", "")])[0][0]
kiem("UAT_05 Form tạo lead có khóa học dự kiến (bắt buộc) và lớp học dự kiến kèm sĩ số",
     'name="MaKhoaHoc" required' in form_tao and 'name="MaLopHoc"' in form_tao and "sĩ số" in form_tao and lop_dk != "", lop_dk)
# UAT_05 lớp kín chỗ hiển thị "(sĩ số x/x · kín chỗ)" và bị khóa; cố gửi lớp kín chỗ thì báo lỗi tại ô lớp, không tạo lead
lop_kin = re.findall(r'<option value="(LH\d+)" data-khoa="(KHOA\d+)" disabled="disabled">LH\d+ \(sĩ số (\d+)/(\d+) · kín chỗ\)', form_tao)
kiem("UAT_05 Lớp kín chỗ hiển thị sĩ số đầy và không chọn được",
     len(lop_kin) > 0 and all(a == b for _, _, a, b in lop_kin), f"{len(lop_kin)} lớp kín chỗ")
kiem("UAT_05 Mỗi lớp gắn với khóa học của nó (ô lớp lọc theo khóa học đã chọn)",
     re.search(r'<option value="LH\d+" data-khoa="KHOA\d+"', form_tao) is not None and "Chỉ hiện các lớp của khóa học đã chọn" in form_tao)
if lop_kin:
    sdt_kin = "09" + ngau_nhien(8)
    ma_kin, st_kin, html_kin, _ = tao_lead(p, "Phan Minh Đức", sdt_kin, NguonLead="Fanpage", DoiTuong="Sinh viên",
                                           MaKhoaHoc=lop_kin[0][1], MaLopHoc=lop_kin[0][0])
    kiem("UAT_05 Gửi lớp đã kín chỗ -> báo lỗi tại ô lớp học dự kiến, không tạo lead",
         ma_kin is None and st_kin == 200 and "field-error" in html_kin and "kín chỗ" in html_kin, st_kin)
ma_moi, st, html, loc = tao_lead(p, "Lê Thị Hương", sdt, NguoiLienHeLaPhuHuynh=["true", "false"], HoTenHocVien="Nguyễn Bảo Châu",
                                 NgaySinhHocVien=ns14.isoformat(), NguonLead="Giới thiệu", KenhTiepCan="Zalo", DoiTuong="Học sinh",
                                 BandDiemHienTai="4.5", MucTieuBandDiem="6.5", ThoiHanThi="2027-06-30", MaKhoaHoc="KHOA02", MaLopHoc=lop_dk)
html = p.get(loc)[1] if loc else ""
kiem("UAT_07 Tạo lead hợp lệ -> trạng thái Mới, có trong 'Lead của tôi'", ma_moi is not None and "Lê Thị Hương" in html, f"{st} {loc}")
kiem("UAT_07 Cảnh báo học viên chưa đủ 18 tuổi", "chưa đủ 18 tuổi" in html)
if ma_moi:
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_07 Lưu cả Lead và ChiTietLead, gán tư vấn viên đang đăng nhập",
         ">Mới</span>" in ct and "Nguyễn Thu Hà" in ct and "Giới thiệu" in ct and re.search(r"Tuổi</dt><dd>14<", ct) is not None)
    kiem("UAT_05 Lưu khóa học dự kiến và lớp học dự kiến của lead",
         re.search(r"Khóa học dự kiến</dt><dd>IELTS Pre-Intermediate", ct) is not None and re.search(r"Lớp học dự kiến</dt><dd>" + lop_dk + " · ", ct) is not None)
    kiem("UAT_38 Lead mới (họ tên + SĐT chưa từng có) không bị đánh dấu khách hàng đăng ký lại",
         re.search(r"<dt>Khách hàng quay lại</dt><dd>Không</dd>", ct) is not None and 'type="checkbox" disabled' not in ct)
html = p.get("/Lead?Q=" + sdt[-6:])[1]
kiem("UAT_06 Tìm theo một phần số điện thoại", ma_moi is not None and ma_moi in html and tong_hien_thi(html) >= 1, tong_hien_thi(html))

# UAT_39 danh sách ưu tiên liên hệ: toàn bộ lead chưa chăm sóc hôm nay, xếp theo số ngày chưa liên hệ rồi mới theo điểm
tq = p.get("/")[1]
khung = re.search(r"Lead ưu tiên liên hệ hôm nay \((\d+)\)(.*?)</tbody>", tq, re.S)
dong39 = re.findall(r'<tr>\s*<td><a class="lead-name" href="/Lead\?chon=(LD\d+)">.*?<td class="nowrap[^"]*">(Hôm nay|\d+ ngày)</td>.*?</tr>', khung.group(2), re.S) if khung else []
ngay39 = [0 if n == "Hôm nay" else int(n.split()[0]) for _, n in dong39]
diem39 = [int(x.group(1)) if x else -1 for x in (re.search(r"<span class='pct'>(\d+)%</span>", r) for r in
                                                  re.findall(r'<tr>\s*<td><a class="lead-name".*?</tr>', khung.group(2), re.S))] if khung else []
dung_thu_tu = all(ngay39[i] > ngay39[i + 1] or (ngay39[i] == ngay39[i + 1] and diem39[i] >= diem39[i + 1]) for i in range(len(ngay39) - 1))
kiem("UAT_39 Danh sách ưu tiên xếp theo số ngày chưa liên hệ giảm dần, cùng số ngày thì theo điểm giảm dần",
     len(dong39) > 1 and dung_thu_tu, list(zip(ngay39, diem39))[:12])
dang_xu_ly = sum(dem_tab(p.get("/Lead")[1], t) or 0 for t in ("Mới", "Đang tư vấn", "Đã hẹn test"))
kiem("UAT_39 Hiển thị toàn bộ lead chưa được chăm sóc (không giới hạn vài dòng), gồm cả lead vừa tạo",
     khung is not None and int(khung.group(1)) == len(dong39) and ma_moi in [m for m, _ in dong39] and len(dong39) <= dang_xu_ly
     , f"hiển thị {len(dong39)} / đang xử lý {dang_xu_ly}")

st, html, _ = p.post("/Lead/Tao", {"HoTen": "Trùng Số", "SDT": sdt, "NguonLead": "Ads", "DoiTuong": "Sinh viên"}, token_from="/Lead/Tao")
kiem("UAT_08 Trùng SĐT bị từ chối, hiện lead trùng và tư vấn viên phụ trách", st == 200 and "đã tồn tại" in html and "Nguyễn Thu Hà" in html, st)
st, html, _ = p.post("/Lead/Tao", {"HoTen": "", "SDT": "123", "NguonLead": "Ads", "KenhTiepCan": "Hotline", "DoiTuong": "Sinh viên",
                                   "NgaySinhHocVien": "2030-01-01", "MucTieuBandDiem": "7.0"}, token_from="/Lead/Tao")
loi_truong = re.findall(r'<div class="field-error">([^<]+)</div>', html)
kiem("UAT_09 Thiếu/sai dữ liệu -> không lưu, báo lỗi tại TỪNG trường chưa hợp lệ",
     st == 200 and len(loi_truong) >= 2 and "Vui lòng nhập họ tên" in html and "10 chữ số" in html and "tương lai" in html
     and "Vui lòng chọn khóa học dự kiến" in html, loi_truong)
kiem("UAT_09 Dữ liệu đã nhập ở các trường khác được giữ nguyên",
     re.search(r'<option[^>]*selected[^>]*>Hotline</option>', html) is not None and re.search(r'value="7.0" selected', html) is not None)

if ma_moi:
    trang_ok(p, f"/Lead?chon={ma_moi}", "Lê Thị Hương")
    st, _, loc = p.post(f"/Lead/GhiNhanTuongTac/{ma_moi}", {"HinhThuc": "Gọi điện", "NoiDung": "Tư vấn lộ trình, phụ huynh quan tâm lớp tối.",
                                                            "KetQua": "Cần gọi lại"}, token_from=f"/Lead?chon={ma_moi}")
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    dong_dau = re.search(r'<tr><td class="nowrap">[^<]+</td><td class="nowrap">Gọi điện</td><td>([^<]*)</td>.*?<td class="col-phu-rong nowrap">([^<]*)</td>', ct)
    kiem("UAT_11 Bản ghi đứng đầu Lịch sử chăm sóc kèm thời điểm và người thực hiện",
         st == 302 and dong_dau is not None and "Tư vấn lộ trình" in dong_dau.group(1) and dong_dau.group(2) == "Nguyễn Thu Hà", st)
    kiem("UAT_11 Số lần tương tác = 1, tương tác gần nhất cập nhật, trạng thái sang Đang tư vấn",
         "Đang tư vấn" in ct and re.search(r"Số lần tương tác</dt><dd>1<", ct) and re.search(r"Ngày từ tương tác gần nhất</dt><dd>0[ <]", ct))
    kiem("UAT_11 Liên lạc được ('Cần gọi lại') -> ngày từ lần liên lạc được = 0, không nghe máy liên tiếp = 0",
         re.search(r"Ngày từ lần liên lạc được</dt><dd>0<", ct) is not None and re.search(r'Không nghe máy liên tiếp</dt><dd class="">0 lần', ct) is not None)
    hen_truoc = dem_tab(p.get("/Lead")[1], "Đã hẹn test")
    pheu_truoc = re.search(r"<span>Đã hẹn test</span><span class=\"bar\">.*?<b class=\"right\">(\d+)</b>", p.get("/")[1])
    st, _, _ = p.post(f"/Lead/GhiNhanTuongTac/{ma_moi}", {"HinhThuc": "Nhắn tin", "NoiDung": "Chốt lịch test thứ Bảy.", "KetQua": "Đã hẹn test"},
                      token_from=f"/Lead?chon={ma_moi}")
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    hen_sau = dem_tab(p.get("/Lead")[1], "Đã hẹn test")
    pheu_sau = re.search(r"<span>Đã hẹn test</span><span class=\"bar\">.*?<b class=\"right\">(\d+)</b>", p.get("/")[1])
    kiem("UAT_12 Trạng thái cập nhật sang 'Đã hẹn test'", "Đã hẹn test</span>" in ct)
    kiem("UAT_12 Thẻ 'Đã hẹn test' và phễu ở Tổng quan tăng tương ứng",
         hen_truoc is not None and hen_sau == hen_truoc + 1 and pheu_truoc and pheu_sau and int(pheu_sau.group(1)) == int(pheu_truoc.group(1)) + 1,
         f"thẻ {hen_truoc}->{hen_sau}, phễu {pheu_truoc and pheu_truoc.group(1)}->{pheu_sau and pheu_sau.group(1)}")
    ngay_truoc = re.search(r"Số ngày đến hạn thi</dt><dd>(\d+)<", ct)
    st, _, _ = p.post(f"/Lead/Sua/{ma_moi}", {"HoTen": "Lê Thị Hương", "SDT": sdt, "GioiTinh": "Nữ", "NguoiLienHeLaPhuHuynh": ["true", "false"],
                                              "HoTenHocVien": "Nguyễn Bảo Châu", "NgaySinhHocVien": ns14.isoformat(), "NguonLead": "Giới thiệu",
                                              "KenhTiepCan": "Zalo", "DoiTuong": "Học sinh", "BandDiemHienTai": "4.5", "MucTieuBandDiem": "7.0",
                                              "ThoiHanThi": "2027-03-31", "DaLamTestDauVao": ["true", "false"], "MaKhoaHoc": "KHOA02",
                                              "MaLopHoc": lop_dk}, token_from=f"/Lead/Sua/{ma_moi}")
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    ngay_sau = re.search(r"Số ngày đến hạn thi</dt><dd>(\d+)<", ct)
    kiem("UAT_10 Cập nhật band mục tiêu và hạn thi -> lưu, tính lại số ngày đến hạn thi",
         st == 302 and "Band mục tiêu</dt><dd>7.0" in ct and ngay_truoc and ngay_sau and int(ngay_truoc.group(1)) - int(ngay_sau.group(1)) == 91,
         f"{ngay_truoc and ngay_truoc.group(1)} -> {ngay_sau and ngay_sau.group(1)}")
    # UAT_16 chuyển đổi học viên 14 tuổi
    html = trang_ok(p, f"/Lead/ChuyenDoi/{ma_moi}", "Chuyển đổi lead")
    kiem("UAT_37 Form chuyển đổi có phần thanh toán học phí; khóa học và lớp dự kiến được điền sẵn",
         "Thanh toán học phí" in html and re.search(r'type="checkbox" name="DaThanhToan" value="true"', html) is not None
         and 'name="TrangThaiThanhToan"' not in html and "Chưa thanh toán" not in html
         and re.search(r'value="KHOA02"[^>]*selected', html) is not None
         and re.search(r'value="' + lop_dk + r'"[^>]*selected', html) is not None)
    kiem("UAT_37 Lớp kín chỗ hiển thị sĩ số và không chọn được", "kín chỗ" not in html or re.search(r'disabled="disabled">LH\d+ [^<]*kín chỗ', html) is not None)
    base = {"MaKhoaHoc": "KHOA02", "MaLopHoc": lop_dk, "HoTenHocVien": "Nguyễn Bảo Châu", "GioiTinhHocVien": "Nữ",
            "NgaySinhHocVien": ns14.isoformat(), "SdtKhachHang": sdt, "CccdKhachHang": "001" + ngau_nhien(9), "DaThanhToan": "true"}
    st, html, _ = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, "HoTenKhachHang": "", "GioiTinhKhachHang": "", "QuanHe": ""}, token_from=f"/Lead/ChuyenDoi/{ma_moi}")
    kiem("UAT_16 Bước 3: học viên dưới 18 tuổi chưa có người bảo hộ -> không cho hoàn tất", st == 200 and "người giám hộ" in html, st)
    bao_ho = {"HoTenKhachHang": "Lê Thị Hương", "GioiTinhKhachHang": "Nữ", "QuanHe": "Mẹ", "DiaChi": "Long Biên, Hà Nội"}
    so_hv_truoc = tong_hien_thi(cskh.get("/HocVien")[1])
    chua_tt = {k: v for k, v in base.items() if k != "DaThanhToan"}
    st, html, _ = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**chua_tt, **bao_ho}, token_from=f"/Lead/ChuyenDoi/{ma_moi}")
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_37 Chưa tick 'Đã thanh toán' -> không cho chuyển đổi, báo lỗi tại ô thanh toán, không phát sinh học viên",
         st == 200 and "chưa thanh toán học phí" in html and "Đã chuyển đổi</span>" not in ct and tong_hien_thi(cskh.get("/HocVien")[1]) == so_hv_truoc, st)
    st, html, loc = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, **bao_ho}, token_from=f"/Lead/ChuyenDoi/{ma_moi}")
    ct = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_16 Bước 4: đủ thông tin người bảo hộ, đã thanh toán -> chuyển đổi thành công", st == 302 and "Đã chuyển đổi</span>" in ct, f"{st} {html[:200]}")
    kh16 = re.search(r"/KhachHang/ChiTiet/(KH\d+)", cskh.get("/KhachHang?q=" + sdt)[1])
    kh_html = cskh.get(f"/KhachHang/ChiTiet/{kh16.group(1)}")[1] if kh16 else ""
    kiem("UAT_16 Khách hàng là người bảo hộ (Mẹ) và học viên liên kết với khách hàng đó",
         "Lê Thị Hương" in kh_html and "Mẹ" in kh_html and "Nguyễn Bảo Châu" in kh_html, kh16.group(1) if kh16 else "không thấy mã KH")
    # UAT_17
    so_hv_truoc = tong_hien_thi(cskh.get("/HocVien")[1])
    st, html, loc = p.get(f"/Lead/ChuyenDoi/{ma_moi}")
    st2, html2, _ = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, "HoTenKhachHang": "X", "GioiTinhKhachHang": "Nữ", "QuanHe": "Mẹ"}, token_from=f"/Lead/ChiTiet/{ma_moi}")
    so_hv_sau = tong_hien_thi(cskh.get("/HocVien")[1])
    kiem("UAT_17 Lead đã chuyển đổi không thể chuyển đổi lại, không phát sinh học viên", st2 in (200, 302) and so_hv_sau == so_hv_truoc,
         f"{st2} hv {so_hv_truoc}->{so_hv_sau}")

# UAT_15 chuyển đổi học viên từ 18 tuổi (tự là khách hàng "Bản thân")
sdt15 = "08" + ngau_nhien(8)
ns20 = HOM_NAY.replace(year=HOM_NAY.year - 20) - dt.timedelta(days=40)
ma15, st, _, loc = tao_lead(p, "Phạm Minh Đức", sdt15, GioiTinh="Nam", NgaySinhHocVien=ns20.isoformat(), DoiTuong="Sinh viên")
if ma15:
    p.post(f"/Lead/GhiNhanTuongTac/{ma15}", {"HinhThuc": "Gặp trực tiếp", "NoiDung": "Tư vấn khóa 6.5 (UAT_15).", "KetQua": "Quan tâm cần tư vấn thêm"},
           token_from=f"/Lead?chon={ma15}")
    diem_truoc = re.search(r'<div class="big">(\d+)%</div>', p.get(f"/Lead?chon={ma15}")[1])
    for _ in range(2):
        p.post(f"/Lead/GhiNhanTuongTac/{ma15}", {"HinhThuc": "Gọi điện", "NoiDung": "Gọi lại hẹn lịch test.", "KetQua": "Không nghe máy"},
               token_from=f"/Lead?chon={ma15}")
    ct = p.get(f"/Lead/ChiTiet/{ma15}")[1]
    diem_sau = re.search(r'<div class="big">(\d+)%</div>', p.get(f"/Lead?chon={ma15}")[1])
    kiem("MH_01 Hai cuộc gọi không nghe máy liên tiếp -> 'Không nghe máy liên tiếp' = 2 (tô cảnh báo), ngày từ lần liên lạc được giữ nguyên",
         re.search(r'Không nghe máy liên tiếp</dt><dd class="text-danger">2 lần', ct) is not None
         and re.search(r"Ngày từ lần liên lạc được</dt><dd>0<", ct) is not None and re.search(r"Số lần tương tác</dt><dd>3<", ct) is not None)
    if not KHONG_ML:
        kiem("MH_01 Gọi không nghe máy liên tiếp làm giảm điểm dự đoán (không còn cộng điểm theo số lần tương tác)",
             diem_truoc is not None and diem_sau is not None and int(diem_sau.group(1)) < int(diem_truoc.group(1)),
             f"{diem_truoc and diem_truoc.group(1)} -> {diem_sau and diem_sau.group(1)}")
    html = p.get(f"/Lead/ChuyenDoi/{ma15}")[1]
    lop15 = lop_con_cho(html, "KHOA03")[0][0]
    st, html, loc = p.post(f"/Lead/ChuyenDoi/{ma15}", {"MaKhoaHoc": "KHOA03", "MaLopHoc": lop15, "MaHocVienCu": "",
                                                       "HoTenHocVien": "Phạm Minh Đức", "GioiTinhHocVien": "Nam", "NgaySinhHocVien": ns20.isoformat(),
                                                       "HoTenKhachHang": "Phạm Minh Đức", "GioiTinhKhachHang": "Nam", "QuanHe": "Bản thân",
                                                       "SdtKhachHang": sdt15, "CccdKhachHang": "001" + ngau_nhien(9), "DiaChi": "Cầu Giấy, Hà Nội",
                                                       "DaThanhToan": "true"},
                           token_from=f"/Lead/ChuyenDoi/{ma15}")
    ct = p.get(f"/Lead/ChiTiet/{ma15}")[1]
    kh15 = re.search(r"/KhachHang/ChiTiet/(KH\d+)", cskh.get("/KhachHang?q=" + sdt15)[1])
    kh_html = cskh.get(f"/KhachHang/ChiTiet/{kh15.group(1)}")[1] if kh15 else ""
    hv15 = re.search(r"/HocVien/ChiTiet/(HV\d+)", cskh.get("/HocVien?q=" + sdt15)[1])
    hv_html = cskh.get(f"/HocVien/ChiTiet/{hv15.group(1)}")[1] if hv15 else ""
    kiem("UAT_15 Lead sang 'Đã chuyển đổi', tạo học viên liên kết lead gốc", st == 302 and "Đã chuyển đổi</span>" in ct and f"lead gốc {ma15}" in hv_html,
         f"{st} {html[:200] if st == 200 else ''}")
    kiem("UAT_15 Khách hàng là chính học viên, quan hệ 'Bản thân'", "Bản thân" in kh_html and "Phạm Minh Đức" in kh_html)
    kiem("UAT_37 Thanh toán xong -> học viên được ghi danh vào lớp đã chọn, ngày đăng ký hôm nay, đúng tình trạng thanh toán",
         lop15 in hv_html and "Đã thanh toán" in hv_html and HOM_NAY.strftime("%d/%m/%Y") in hv_html)
    moi = cskh.get("/HocVien?moi=true")[1]
    tb_cskh = thong_bao(cskh)
    kiem("UAT_15 Nhân viên CSKH nhận thông báo học viên mới và thấy học viên trong danh sách 'Học viên mới'",
         "Phạm Minh Đức" in moi and any("Phạm Minh Đức" in t and lop15 in t for t in tb_cskh) and "Học viên mới ghi danh" in cskh.get("/")[1],
         tb_cskh[:2])
    # UAT_38: tạo lại lead trùng họ tên + SĐT với khách hàng cũ -> tự đánh dấu "Khách hàng đăng ký lại"
    js = p.get("/Lead/KiemTraDangKyLai?" + urllib.parse.urlencode({"hoTen": "phạm  minh đức", "sdt": sdt15}))[1]
    kiem("UAT_38 Kiểm tra trùng họ tên + SĐT trả về là khách hàng đăng ký lại (kèm mã khách hàng)",
         '"la":true' in js and (kh15 is not None and kh15.group(1) in js), js[:160])
    js2 = p.get("/Lead/KiemTraDangKyLai?" + urllib.parse.urlencode({"hoTen": "Phạm Minh Tuấn", "sdt": sdt15}))[1]
    j2 = json.loads(js2) if js2.startswith("{") else {}
    kiem("UAT_38 Chỉ trùng SĐT (khác họ tên) thì không phải khách hàng quay lại nhưng có cảnh báo trùng số điện thoại",
         j2.get("la") is False and "Cảnh báo trùng số điện thoại" in (j2.get("canhBao") or "") and "Phạm Minh Đức" in (j2.get("canhBao") or ""), js2[:200])
    ma38, st, html, loc = tao_lead(p, "Phạm Minh Đức", sdt15, GioiTinh="Nam", NgaySinhHocVien=ns20.isoformat(), MaKhachHang="")
    ct = p.get(f"/Lead/ChiTiet/{ma38}")[1] if ma38 else ""
    kiem("UAT_38 Lead mới trùng họ tên + SĐT được tạo và tự đánh dấu 'Khách hàng quay lại' (ô ở form tạo bị khóa, người dùng không tự tick)",
         ma38 is not None and re.search(r"<dt>Khách hàng quay lại</dt><dd>Có</dd>", ct) is not None
         and '<input type="checkbox" disabled data-dang-ky-lai="" />' in p.get("/Lead/Tao")[1],
         f"{st} {loc}")
    kiem("Chi tiết lead ghi 'Khách hàng quay lại: Có/Không' bằng chữ, không còn ô tick",
         'type="checkbox" disabled' not in ct and "Trùng khách hàng" not in ct)
    tao_html = p.get("/Lead/Tao")[1]
    kiem("UAT_38 Form tạo lead có ô 'Khách hàng quay lại' và chỗ hiện cảnh báo trùng SĐT",
         "Khách hàng quay lại</label>" in tao_html and "data-sdt-canh-bao" in tao_html)
    kiem("UAT_38 ChiTietLead lưu 'Khách hàng quay lại' = Có (đưa vào mô hình dự đoán)",
         re.search(r"Khách hàng quay lại</dt><dd>Có</dd>", ct) is not None)
else:
    kiem("UAT_15 Tạo lead học viên 20 tuổi", False, f"{st} {loc}")

print("== Nhóm 3: CSKH & quản lý lớp học (Bảng 3.51) ==")
html = trang_ok(cskh, "/", "Học viên mới ghi danh")
html = trang_ok(cskh, "/HocVien?moi=true", "Học viên mới")
hv = re.search(r"/HocVien/ChiTiet/(HV\d+)'\">\s*<td><div class=\"lead-name\">Nguyễn Bảo Châu", html)
kiem("UAT_18 Học viên vừa chuyển đổi xuất hiện trong danh sách 'Học viên mới' kèm lớp đã ghi danh và band hiện tại",
     hv is not None and re.search(r"Nguyễn Bảo Châu.*?" + lop_dk + r".*?Đã thanh toán.*?4\.5", html, re.S) is not None)
if hv:
    html = trang_ok(cskh, f"/HocVien/ChiTiet/{hv.group(1)}", "Chuyển lớp cùng khóa")
    lop_moi = re.search(r'name="maLopMoi" required>.*?<option value="(LH\d+)">', html, re.S)
    if lop_moi:
        st, _, _ = cskh.post(f"/HocVien/ChuyenLop/{hv.group(1)}", {"maLopMoi": lop_moi.group(1)}, token_from=f"/HocVien/ChiTiet/{hv.group(1)}")
        html = cskh.get(f"/HocVien/ChiTiet/{hv.group(1)}")[1]
        kiem("UAT_18 Chuyển lớp cùng khóa (học viên đang học): lượt ghi danh chuyển sang lớp mới, không phát sinh lượt ghi danh mới",
             st == 302 and f"đang ở lớp <b>{lop_moi.group(1)}</b>" in html and "Lịch sử ghi danh (1)" in html
             and f'href="/HocVien/ChiTiet/{hv.group(1)}"' not in cskh.get(f"/LopHoc/ChiTiet/{lop_dk}")[1]
             and f'href="/HocVien/ChiTiet/{hv.group(1)}"' in cskh.get(f"/LopHoc/ChiTiet/{lop_moi.group(1)}")[1], st)
    else:
        kiem("UAT_18 Có lớp cùng khóa còn chỗ để chuyển lớp", False, "không có lựa chọn lớp")
ds_ht = list(dict.fromkeys(re.findall(r"/HocVien/ChiTiet/(HV\d+)", cskh.get("/HocVien?" + urllib.parse.urlencode({"trangThai": "Đã hoàn thành"}))[1])))
if ds_ht:
    hv_ht = ds_ht[0]
    html = trang_ok(cskh, f"/HocVien/ChiTiet/{hv_ht}", "Ghi danh lớp mới")
    so_gd = re.search(r"Lịch sử ghi danh \((\d+)\)", html)
    lop = lop_con_cho(html)
    if lop and so_gd:
        st0, _, loc0 = cskh.post(f"/HocVien/GhiDanh/{hv_ht}", {"maLopHoc": lop[0][0]}, token_from=f"/HocVien/ChiTiet/{hv_ht}")
        html0 = cskh.get(loc0 or f"/HocVien/ChiTiet/{hv_ht}")[1]
        kiem("UAT_18 Ghi danh lớp mới chưa tick 'Đã thanh toán' -> bị từ chối, không phát sinh ghi danh",
             "đã thanh toán toàn bộ học phí khóa" in html0 and f"Lịch sử ghi danh ({so_gd.group(1)})" in html0, st0)
        st, _, _ = cskh.post(f"/HocVien/GhiDanh/{hv_ht}", {"maLopHoc": lop[0][0], "daThanhToan": "true"}, token_from=f"/HocVien/ChiTiet/{hv_ht}")
        html = cskh.get(f"/HocVien/ChiTiet/{hv_ht}")[1]
        kiem("UAT_18 Học viên đã hoàn thành ghi danh lớp mới (chọn khóa rồi lớp) -> có ngày đăng ký, 'Đã thanh toán', hiển thị lớp/khóa",
             st == 302 and f"Lịch sử ghi danh ({int(so_gd.group(1)) + 1})" in html and lop[0][0] in html and "Đã thanh toán" in html
             and HOM_NAY.strftime("%d/%m/%Y") in html and ">Chưa thanh toán<" not in html, st)
    else:
        kiem("UAT_18 Có lớp sắp khai giảng để ghi danh", False, f"lớp={lop[:2]}")
else:
    kiem("UAT_18 Có học viên đã hoàn thành", False)
# lớp đủ sĩ số: mở lớp sĩ số 1 + một lớp cùng khóa còn chỗ, ghi danh 2 học viên
html = cskh.get("/LopHoc/Tao")[1]
khoa = re.search(r'<option value="(KHOA\d+)"[^>]*>([^<]+)</option>', html)
ngay_kg = (HOM_NAY + dt.timedelta(days=40)).isoformat()
ngay_kt = (HOM_NAY + dt.timedelta(days=40 + 84)).isoformat()
lop_day = lop_cho = None
if khoa:
    st, _, loc = cskh.post("/LopHoc/Tao", {"MaKhoaHoc": khoa.group(1), "NgayBatDau": ngay_kg, "NgayKetThucDuKien": ngay_kt, "NgayTrongTuan": "T7-CN", "CaHoc": "08:30-11:30",
                                           "SiSoToiDa": "1"}, token_from="/LopHoc/Tao")
    lop_day = re.search(r"(LH\d+)", loc or "")
    st, _, loc = cskh.post("/LopHoc/Tao", {"MaKhoaHoc": khoa.group(1), "NgayBatDau": ngay_kg, "NgayKetThucDuKien": ngay_kt, "NgayTrongTuan": "T2-T4-T6", "CaHoc": "19:30-21:30",
                                           "SiSoToiDa": "20"}, token_from="/LopHoc/Tao")
    lop_cho = re.search(r"(LH\d+)", loc or "")
    st_kt, html_kt, _ = cskh.post("/LopHoc/Tao", {"MaKhoaHoc": khoa.group(1), "NgayBatDau": ngay_kg, "NgayKetThucDuKien": ngay_kg, "NgayTrongTuan": "T7-CN",
                                                 "CaHoc": "14:00-17:00", "SiSoToiDa": "20"}, token_from="/LopHoc/Tao")
    kiem("UC_13 Mở lớp: ngày dự kiến kết thúc không sau ngày khai giảng -> báo lỗi, không tạo lớp",
         st_kt == 200 and "Ngày dự kiến kết thúc phải sau ngày khai giảng" in html_kt, st_kt)
    kiem("UC_13 Lớp mới hiển thị ngày dự kiến kết thúc",
         lop_cho is not None and (HOM_NAY + dt.timedelta(days=124)).strftime("%d/%m/%Y") in cskh.get(f"/LopHoc/ChiTiet/{lop_cho.group(1)}")[1])
ds_hv = re.findall(r"/HocVien/ChiTiet/(HV\d+)", cskh.get("/HocVien?" + urllib.parse.urlencode({"trangThai": "Đã hoàn thành", "page": 2}))[1])
ds_hv = list(dict.fromkeys(ds_hv))
if lop_day and len(ds_hv) >= 3:
    a, b = ds_hv[0], ds_hv[1]
    st_a, _, _ = cskh.post(f"/HocVien/GhiDanh/{a}", {"maLopHoc": lop_day.group(1), "daThanhToan": "true"}, token_from=f"/HocVien/ChiTiet/{a}")
    st_b, _, loc_b = cskh.post(f"/HocVien/GhiDanh/{b}", {"maLopHoc": lop_day.group(1), "daThanhToan": "true"}, token_from=f"/HocVien/ChiTiet/{b}")
    html_b = cskh.get(loc_b or f"/HocVien/ChiTiet/{b}")[1]
    lop_html = cskh.get(f"/LopHoc/ChiTiet/{lop_day.group(1)}")[1]
    canh_bao = "đã đủ sĩ số" in html_b
    kiem("UAT_18 Lớp đã đủ sĩ số -> cảnh báo, không cho ghi danh thêm", st_a == 302 and canh_bao and b not in lop_html, f"A={st_a} cảnh báo={canh_bao}")
    kiem("UAT_18 Gợi ý lớp khác cùng khóa học còn chỗ (UC_12)", "Gợi ý lớp cùng khóa còn chỗ" in html_b)
    # "Ghi danh mới" ở danh mục ghi danh: gõ tên học viên -> gợi ý kèm mã học viên và SĐT; chọn khóa học trước rồi mới chọn lớp
    gd_html = trang_ok(cskh, "/GhiDanh", "Ghi danh mới")
    kiem("UC_12 Hộp 'Ghi danh mới': nhập tên học viên có gợi ý, chọn khóa học trước rồi lớp, ô tick 'Đã thanh toán'; không còn 'Chưa thanh toán'",
         'data-goiy-hv="#maHocVienGhiDanh"' in gd_html and 'data-loc-lop="#lopGhiDanh"' in gd_html
         and re.search(r'type="checkbox" name="daThanhToan" value="true" required', gd_html) is not None
         and ">Chưa thanh toán<" not in gd_html and 'name="thanhToan"' not in gd_html)
    c = ds_hv[2]
    ten_c = re.search(r"<h1>([^<]+?) <span", cskh.get(f"/HocVien/ChiTiet/{c}")[1])
    goi_y = cskh.get("/HocVien/GoiY?" + urllib.parse.urlencode({"q": ten_c.group(1).strip() if ten_c else c}))[1]
    ds_goi_y = json.loads(goi_y) if goi_y.startswith("[") else []
    kiem("UC_12 Gõ tên học viên -> gợi ý các học viên trùng tên kèm mã học viên và SĐT",
         any(g["ma"] == c and c in g["nhan"] and re.search(r"· 0\d{2,3}[ .]?\d", g["nhan"]) for g in ds_goi_y), goi_y[:200])
    if lop_cho:
        st_c, _, _ = cskh.post("/GhiDanh/Tao", {"maHocVien": c, "maLopHoc": lop_cho.group(1), "daThanhToan": "true"}, token_from="/GhiDanh")
        kiem("UC_12 Ghi danh mới từ danh mục ghi danh (học viên chọn từ gợi ý, đã thanh toán) -> học viên có trong lớp",
             st_c == 302 and c in cskh.get(f"/LopHoc/ChiTiet/{lop_cho.group(1)}")[1], st_c)
else:
    kiem("UAT_18 Chuẩn bị lớp đủ sĩ số", False, f"lớp={lop_day} hv={len(ds_hv)}")
for path in ["/TriAn", "/GhiDanh", "/LopHoc", "/KhachHang", "/LopHoc/Tao"]:
    trang_ok(cskh, path)

# UAT_19 bảng theo dõi yêu cầu hỗ trợ


def chi_so_yc(html):
    g = lambda lbl: int(re.search(r'<div class="lbl">' + lbl + r'[^<]*</div><div class="val">(\d+)</div>', html).group(1))
    cot = dict((t, int(n)) for t, n in re.findall(r'</span>(Mới|Đang xử lý|Đã giải quyết)</span><span class="badge badge-outline">(\d+)</span>', html))
    the = re.findall(r'<a class="yc" href="/YeuCau/ChiTiet/(YC\d+)">(.*?)</a>', html, re.S)
    return {"moi": g("Yêu cầu mới"), "dang": g("Đang xử lý"), "qua_han": g("Quá hạn 3 ngày"), "gq": g("Đã giải quyết"), "cot": cot, "the": the}


html = trang_ok(cskh, "/YeuCau", "Theo dõi thắc mắc")
cs = chi_so_yc(html)
kiem("UAT_19 Số yêu cầu ở từng cột khớp với chỉ số tổng hợp",
     cs["cot"].get("Mới") == cs["moi"] and cs["cot"].get("Đang xử lý") == cs["dang"] and cs["cot"].get("Đã giải quyết") == cs["gq"], cs["cot"])
the_du = all(re.search(r'<div class="top"><span>YC\d+</span><span>[^<]+</span></div>\s*<div class="who">[^<]+</div>\s*<div class="desc">', t) and 'class="chip"' in t
             for _, t in cs["the"])
kiem("UAT_19 Mỗi thẻ có mã yêu cầu, thời điểm ghi nhận, học viên, nội dung, người xử lý", len(cs["the"]) > 0 and the_du)
kiem("UAT_19 Nhân viên CSKH chỉ thấy yêu cầu do mình phụ trách", all("Trần Minh Khoa" in t for _, t in cs["the"]) and 'name="nv"' not in html)
html_ql = ql.get("/YeuCau")[1]
nv_opt = re.findall(r'<option value="(ND\d+)"[^>]*>([^<]+)</option>', re.search(r'<select name="nv"[^>]*>(.*?)</select>', html_ql, re.S).group(1))
if nv_opt:
    ma_nv, ten_nv = nv_opt[0]
    loc_html = ql.get(f"/YeuCau?nv={ma_nv}")[1]
    the_loc = re.findall(r'<a class="yc" href="/YeuCau/ChiTiet/(YC\d+)">(.*?)</a>', loc_html, re.S)
    kiem("UAT_19 Quản lý cơ sở lọc theo người xử lý cho kết quả đúng", len(the_loc) > 0 and all(ten_nv in t for _, t in the_loc), f"{ten_nv}: {len(the_loc)} thẻ")
else:
    kiem("UAT_19 Quản lý cơ sở có bộ lọc người xử lý", False)
# UAT_22 quá hạn
nhan_qua_han = [(m, int(re.search(r"Đã (\d+) ngày", t).group(1))) for m, t in cs["the"] if 'class="warn-text"' in t]
kiem("UAT_22 Yêu cầu từ 3 ngày trở lên có nhãn quá hạn kèm số ngày, được tính vào chỉ số 'Quá hạn 3 ngày'",
     cs["qua_han"] > 0 and len(nhan_qua_han) == cs["qua_han"] and all(n >= 3 for _, n in nhan_qua_han), f"KPI={cs['qua_han']} nhãn={len(nhan_qua_han)}")
# UAT_20 ghi nhận yêu cầu mới
st, _, _ = cskh.post("/YeuCau/Tao", {"maKhachHang": "KH00012", "noiDung": "Xin chuyển sang ca học tối (kiểm thử E2E)."}, token_from="/YeuCau")
html = cskh.get("/YeuCau")[1]
cs2 = chi_so_yc(html)
yc_moi = max((m for m, t in cs2["the"] if "kiểm thử E2E" in t), default=None)
the_moi = dict(cs2["the"]).get(yc_moi, "")
kiem("UAT_20 Yêu cầu mới trạng thái 'Mới', thời điểm hiện tại, người tạo là người phụ trách",
     st == 302 and yc_moi is not None and "Trần Minh Khoa" in the_moi and HOM_NAY.strftime("%d/%m") in the_moi, st)
kiem("UAT_20 Chỉ số 'Yêu cầu mới' tăng thêm 1", cs2["moi"] == cs["moi"] + 1, f"{cs['moi']} -> {cs2['moi']}")
kiem("UAT_22 Yêu cầu mới ghi nhận hôm nay không bị gắn nhãn quá hạn", yc_moi is not None and 'class="warn-text"' not in the_moi)
mai_linh, *_ = dang_nhap("mailinh")
kiem("UAT_20 Yêu cầu vừa tạo không hiện trên bảng của nhân viên CSKH khác",
     yc_moi is not None and yc_moi not in dict(chi_so_yc(mai_linh.get("/YeuCau")[1])["the"]))
if yc_moi:
    st, _, _ = cskh.post(f"/YeuCau/BatDauXuLy/{yc_moi}", {}, token_from=f"/YeuCau/ChiTiet/{yc_moi}")
    ct = cskh.get(f"/YeuCau/ChiTiet/{yc_moi}")[1]
    kiem("UAT_21 Bước 1: 'Bắt đầu xử lý' -> Đang xử lý, người phụ trách là nhân viên thực hiện", st == 302 and "Đang xử lý" in ct and "Trần Minh Khoa" in ct, st)
    st2, _, _ = cskh.post(f"/YeuCau/XuLy/{yc_moi}", {"trangThaiMoi": "Đã giải quyết", "noiDung": "Đã chuyển sang lớp ca tối."}, token_from=f"/YeuCau/ChiTiet/{yc_moi}")
    ct = cskh.get(f"/YeuCau/ChiTiet/{yc_moi}")[1]
    the_gq = dict(chi_so_yc(cskh.get("/YeuCau")[1])["the"]).get(yc_moi, "")
    kiem("UAT_21 Bước 2: 'Đã giải quyết' -> ghi thời điểm giải quyết, nhật ký xử lý, thời gian xử lý (số ngày)",
         st2 == 302 and "Đã giải quyết" in ct and "Đã chuyển sang lớp ca tối." in ct and re.search(r"Trong \d+ ngày", the_gq) is not None, st2)

# UAT_23 tri ân
html = cskh.get("/TriAn")[1]
hd_thang = lambda h: int(re.search(r'<div class="lbl">Hoạt động tháng \d+</div><div class="val">(\d+)</div>', h).group(1))
truoc = hd_thang(html)
ten_hd = re.search(r'<option value="HD02"[^>]*>([^<]+)</option>', html)
st, _, _ = cskh.post("/TriAn/GhiNhan", {"maKhachHang": "KH00012", "maHoatDong": "HD02", "ngayThucHien": HOM_NAY.isoformat(), "noiDung": "Thư cảm ơn (E2E)"},
                     token_from="/TriAn")
html = cskh.get("/TriAn")[1]
kiem("UAT_23 Hoạt động xuất hiện trong 'Hoạt động đã thực hiện' kèm khách hàng, nội dung, người thực hiện",
     st == 302 and re.search(r"Thư cảm ơn \(E2E\).*?Trần Minh Khoa", html, re.S) is not None, st)
kiem("UAT_23 Chỉ số hoạt động trong tháng tăng thêm 1", hd_thang(html) == truoc + 1, f"{truoc} -> {hd_thang(html)}")
loc_hd = cskh.get("/TriAn?hd=HD02")[1]
dong = re.findall(r'<tr><td><a class="lead-name".*?<td><span class="badge badge-outline">([^<]+)</span></td>', loc_hd, re.S)
kiem("UAT_23 Lọc theo loại hoạt động cho kết quả đúng", ten_hd is not None and len(dong) > 0 and all(d.strip() == ten_hd.group(1).strip() for d in dong),
     f"{ten_hd and ten_hd.group(1)}: {set(dong)}")
# UAT_24 cần tri ân sắp tới
nut = re.findall(r'data-open="dlgTriAn" data-kh="(KH\d+) · ([^"]+)" data-hd="(HD\d+)">Ghi nhận</button>', html)
kiem("UAT_24 Khung 'Cần tri ân sắp tới' liệt kê khách hàng đến hạn, mỗi dòng có nút 'Ghi nhận'", "Cần tri ân sắp tới" in html and len(nut) > 0, len(nut))
if nut:
    ma_kh, ten_kh, ma_hd = nut[0]
    form = cskh.get("/TriAn?ghiNhan=" + urllib.parse.quote(f"{ma_kh} · {ten_kh}") + f"&chuongTrinh={ma_hd}")[1]
    kiem("UAT_24 Nút 'Ghi nhận' mở biểu mẫu tri ân với khách hàng đã chọn sẵn",
         f'data-prefill-kh="{ma_kh} · {ten_kh}"' in form and f'data-prefill-hd="{ma_hd}"' in form)

print("== Nhóm 4: Quản lý cơ sở (Bảng 3.52) ==")
trang_ok(ql, "/", "Kết quả làm việc của tư vấn viên")
html = trang_ok(ql, "/Lead", "Lead toàn cơ sở")
TT = ["Mới", "Đang tư vấn", "Đã hẹn test", "Đã chuyển đổi", "Rời bỏ"]
tong_cs = {t: dem_tab(html, t) for t in TT}
tv = re.findall(r'<option value="(ND\d+)"[^>]*>([^<]+)</option>', re.search(r'<select name="nv"[^>]*>(.*?)</select>', html, re.S).group(1))
cong = {t: 0 for t in TT}
for ma_tv, _ in tv:
    h = ql.get(f"/Lead?MaTuVan={ma_tv}")[1]
    for t in TT:
        cong[t] += dem_tab(h, t) or 0
kiem("UAT_26 Hiển thị lead của tất cả tư vấn viên; tổng theo trạng thái = tổng của từng tư vấn viên cộng lại", len(tv) >= 2 and tong_cs == cong,
     f"cơ sở={tong_cs} cộng={cong}")
dang = re.search(r'name="maLeads" value="(LD\d+)"', ql.get("/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn") + "&MaTuVan=ND002")[1])
if dang:
    st, _, _ = ql.post("/Lead/PhanCong", {"maLeads": dang.group(1), "maTuVan": "ND003"}, token_from="/Lead")
    ct = ql.get(f"/Lead/ChiTiet/{dang.group(1)}")[1]
    vinh, *_ = dang_nhap("quangvinh")
    kiem("UAT_25 Lead được gán cho tư vấn viên mới, xuất hiện trong 'Lead của tôi' của người đó",
         st == 302 and "Lê Quang Vinh" in ct and dang.group(1) in vinh.get("/Lead?Q=" + dang.group(1))[1], st)
    st_cu, _, loc_cu = p.get(f"/Lead/ChiTiet/{dang.group(1)}")
    kiem("UAT_25 Lead không còn ở danh sách của tư vấn viên cũ", st_cu in (403, 404) or "KhongCoQuyen" in (loc_cu or ""), st_cu)
    tb_moi, tb_cu = thong_bao(vinh), thong_bao(p)
    kiem("UAT_25 Tư vấn viên mới và tư vấn viên cũ đều nhận được thông báo điều chuyển",
         any(dang.group(1) in t and "chuyển cho bạn" in t for t in tb_moi) and any(dang.group(1) in t and "Lê Quang Vinh" in t for t in tb_cu),
         f"mới={tb_moi[:1]} cũ={tb_cu[:1]}")
    chuong = vinh.get("/")[1]
    kiem("UAT_25 Chuông thông báo trên thanh điều hướng hiện số thông báo chưa đọc", re.search(r'class="count">\d+<', chuong) is not None and dang.group(1) in chuong)
else:
    kiem("UAT_25 Tìm lead đang tư vấn của ND002 để phân công", False)
dang2 = re.search(r'name="maLeads" value="(LD\d+)"', ql.get("/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn") + "&MaTuVan=ND002")[1])
if dang2:
    ct = ql.get(f"/Lead/ChiTiet/{dang2.group(1)}")[1]
    kiem("UAT_25 Trang chi tiết lead có nút 'Điều chuyển tư vấn viên' cho quản lý cơ sở", "Điều chuyển tư vấn viên" in ct and 'action="/Lead/PhanCong"' in ct)

# UAT_40 điều chuyển xử lý yêu cầu hỗ trợ
st, _, _ = cskh.post("/YeuCau/Tao", {"maKhachHang": "KH00012", "noiDung": "Hỏi lịch thi thử tháng sau (điều chuyển E2E)."}, token_from="/YeuCau")
yc40 = max((m for m, t in chi_so_yc(cskh.get("/YeuCau")[1])["the"] if "điều chuyển E2E" in t), default=None)
html = ql.get("/YeuCau")[1]
kiem("UAT_40 Quản lý cơ sở thấy bảng điều chuyển xử lý yêu cầu (yêu cầu chưa giải quyết + nhân viên nhận)",
     "Điều chuyển xử lý yêu cầu" in html and yc40 is not None and f'name="maYeuCaus" value="{yc40}"' in html)
if yc40:
    st, _, _ = ql.post("/YeuCau/DieuChuyen", {"maYeuCaus": yc40, "maNhanVien": "ND008"}, token_from="/YeuCau")
    ct = ql.get(f"/YeuCau/ChiTiet/{yc40}")[1]
    kiem("UAT_40 Yêu cầu chuyển sang nhân viên mới, nhân viên cũ không còn thấy trên bảng của mình",
         st == 302 and "Đặng Mai Linh" in ct and yc40 in dict(chi_so_yc(mai_linh.get("/YeuCau")[1])["the"])
         and yc40 not in dict(chi_so_yc(cskh.get("/YeuCau")[1])["the"]), st)
    kiem("UAT_40 Nhân viên mới và nhân viên cũ đều nhận được thông báo",
         any(yc40 in t for t in thong_bao(mai_linh)) and any(yc40 in t for t in thong_bao(cskh)))
    st, _, loc = cskh.get(f"/YeuCau/ChiTiet/{yc40}")
    kiem("UAT_40 Nhân viên cũ không mở được yêu cầu đã chuyển đi", st in (403, 404) or "KhongCoQuyen" in (loc or ""), f"{st} {loc}")

KY = "tu=2026-10-01&den=2026-10-31"   # chọn kỳ theo khoảng ngày (trọn tháng 10 -> so với tháng 9)
for loai in ("bc01", "bc02", "bc03"):
    trang_ok(ql, f"/BaoCao?loai={loai}&{KY}", "Mẫu số")
# UAT_27 BC_01
html = ql.get(f"/BaoCao?loai=bc01&{KY}")[1]
dong01 = {m: (so(a), so(b)) for m, a, b in re.findall(r'<td class="c"><b>(\d{3})</b></td><td class="n">([\d.,]+)</td><td class="n">([\d.,]+)</td>', html)}
nguon = [v[0] for m, v in dong01.items() if m.startswith("1") and m != "100"]
trang_thai = [v[0] for m, v in dong01.items() if m.startswith("2") and m != "200"]
kiem("UAT_27 BC_01 có đủ ba phần: theo nguồn lead, theo trạng thái xử lý, chỉ số hiệu quả",
     "I. TIẾP NHẬN LEAD" in html and "II. TRẠNG THÁI XỬ LÝ" in html and "III. CHỈ SỐ HIỆU QUẢ" in html)
kiem("UAT_27 Tổng lead tiếp nhận (100) = tổng theo nguồn = tổng theo trạng thái (200)",
     "100" in dong01 and dong01["100"][0] == sum(nguon) == dong01["200"][0] == sum(trang_thai), f"100={dong01.get('100')} nguồn={sum(nguon)} 200={dong01.get('200')}")
kiem("UAT_27 Tỷ lệ chuyển đổi (310) = số lead đã chuyển đổi (240) / tổng lead (100) x 100",
     "310" in dong01 and abs(dong01["310"][0] - round(dong01["240"][0] / dong01["100"][0] * 100, 1)) < 0.06, f"{dong01.get('310')} {dong01.get('240')}")
# UAT_28 BC_02
html = ql.get(f"/BaoCao?loai=bc02&{KY}")[1]
dong02 = re.findall(r'<tr><td class="c">(\d+)</td><td>([^<]+)</td>' + r'<td class="n">([\d.,]+)</td>' * 6 + r'</tr>', html)
tong02 = re.search(r'<td colspan="2">TỔNG CỘNG</td>' + r'<td class="n">([\d.,]+)</td>' * 6, html)
kiem("UAT_28 Mỗi tư vấn viên một dòng: lead được phân, số lần tương tác, đã chuyển đổi, tỷ lệ tháng này, tháng trước, quá 3 ngày",
     len(dong02) >= 2 and "TỶ LỆ CHUYỂN ĐỔI THÁNG 10/2026" in html and "TỶ LỆ CHUYỂN ĐỔI THÁNG 9/2026" in html and "QUÁ 3 NGÀY CHƯA TƯƠNG TÁC" in html, len(dong02))
cot_tong = all(sum(so(d[2 + i]) for d in dong02) == so(tong02.group(1 + i)) for i in (0, 1, 2, 5)) if tong02 else False
ty_le_dung = all(abs(so(d[5]) - (round(so(d[4]) / so(d[2]) * 100, 1) if so(d[2]) else 0)) < 0.06 for d in dong02)
kiem("UAT_28 Dòng tổng cộng bằng tổng các dòng; tỷ lệ chuyển đổi = đã chuyển đổi / lead được phân", cot_tong and ty_le_dung,
     f"tổng={tong02.groups() if tong02 else None}")
# UAT_29 BC_03
html = ql.get(f"/BaoCao?loai=bc03&{KY}")[1]
muc = {m: (int(a), int(b), c) for m, a, b, c in re.findall(r'<td class="c"><b>(1[123]0)</b></td><td class="n">(\d+)</td><td class="n">(\d+)</td><td class="n">([\d.,—]+)</td>', html)}
tong03 = re.search(r'<td class="c">100</td><td class="n">(\d+)</td><td class="n">(\d+)</td>', html)
kiem("UAT_29 Lead phân vào ba mức Cao/Trung bình/Thấp; tổng ba mức = tổng lead trong kỳ",
     len(muc) == 3 and tong03 and sum(v[0] for v in muc.values()) == int(tong03.group(1)), f"{muc} tổng={tong03 and tong03.group(1)}")
kiem("UAT_29 Tỷ lệ chuyển đổi thực tế tính đúng cho từng mức",
     all((c == "—" and a == 0) or (a > 0 and abs(so(c) - round(b / a * 100, 1)) < 0.06) for a, b, c in muc.values()), muc)
# UAT_30 kỳ chưa có dữ liệu
ok30 = True
for loai in ("bc01", "bc02", "bc03"):
    st, h, _ = ql.get(f"/BaoCao?loai={loai}&thang=1&nam={HOM_NAY.year + 1}")
    ok30 &= st == 200 and "Không có dữ liệu trong khoảng thời gian đã chọn" in h and "Mẫu số" not in h
kiem("UAT_30 Kỳ chưa phát sinh dữ liệu -> thông báo không có dữ liệu, không lỗi, không số liệu sai", ok30)


def dong_ma_so(html):
    """Các dòng chỉ tiêu dạng [mã số, kỳ này, kỳ trước] của báo cáo BC_01/04/06."""
    return {m: (so(a), so(b)) for m, a, b in re.findall(
        r'<td class="c"><b>(\d{3})</b></td><td class="n">([\d.,]+)</td><td class="n">([\d.,]+)</td>', html)}


# Báo cáo bổ sung của Ban Giám đốc (chỉ có trong ứng dụng, không thuộc danh sách UAT của khóa luận)
for loai in ("bc04", "bc06"):
    trang_ok(ql, f"/BaoCao?loai={loai}&{KY}", "Mẫu số")
d4 = dong_ma_so(ql.get(f"/BaoCao?loai=bc04&{KY}")[1])
kh4 = [v[0] for m, v in d4.items() if m.startswith("1") and m != "100"]
kiem("BC_04 Doanh thu: 100 = tổng theo khóa học; 200 = 210 (học viên mới ghi danh lần đầu) + 220 (học viên cũ học tiếp) = 100; 310 = 311 + 312",
     "100" in d4 and "230" not in d4 and "330" not in d4 and d4["100"][0] == sum(kh4) == d4["200"][0] == d4["210"][0] + d4["220"][0]
     and d4["310"][0] == d4["311"][0] + d4["312"][0] and d4["100"][0] > 0, {k: d4[k] for k in sorted(d4)[:12]})
d6 = dong_ma_so(ql.get(f"/BaoCao?loai=bc06&{KY}")[1])
kiem("BC_06 Chăm sóc khách hàng: 100 = 110 + 120 + 130; 300 = tổng các hoạt động tri ân",
     "100" in d6 and d6["100"][0] == d6["110"][0] + d6["120"][0] + d6["130"][0]
     and d6["300"][0] == sum(v[0] for m, v in d6.items() if m.startswith("3") and m != "300") and d6["100"][0] > 0, d6)
st, _, loc = ql.get(f"/BaoCao?loai=bc05&{KY}")
kiem("BC_05 So sánh cơ sở chỉ dành cho Ban Giám đốc: quản lý cơ sở bị chặn", st == 403 or "KhongCoQuyen" in (loc or ""), f"{st} {loc}")
ok_rong = True
for loai in ("bc04", "bc06"):
    st, h, _ = ql.get(f"/BaoCao?loai={loai}&thang=1&nam={HOM_NAY.year + 1}")
    ok_rong &= st == 200 and "Không có dữ liệu trong khoảng thời gian đã chọn" in h and "Mẫu số" not in h
kiem("BC_04, BC_06 kỳ chưa phát sinh dữ liệu -> thông báo không có dữ liệu", ok_rong)
h1 = ql.get(f"/BaoCao?loai=bc01&{KY}")[1]
st_js = ql.get("/lib/html2pdf/html2pdf.bundle.min.js")[0]
kiem("Báo cáo có nút 'Tải PDF' (tải file vào mục tải xuống của trình duyệt, tên file theo mẫu báo cáo và kỳ) và nút 'In'",
     re.search(r'data-tai-pdf=".report" data-ten-file="BC-01_[^"]+_01-10-2026_31-10-2026\.pdf"', h1) is not None and "data-in-trang" in h1 and st_js == 200,
     st_js)
for path in ["/NguoiDung", "/NguoiDung/Tao", "/KhoaHoc", "/TriAn/ChuongTrinh", "/DuDoan", "/YeuCau", "/GhiDanh"]:
    trang_ok(ql, path)

print("== Nhóm 5: Ban Giám đốc (Bảng 3.53) ==")
bgd, *_ = dang_nhap("quocbao")
for path in ["/", "/BaoCao?loai=bc03", "/DanhMuc/CoSo", "/DanhMuc/NguonLead", "/NguoiDung", "/Lead"]:
    trang_ok(bgd, path)
# BC_05 So sánh kết quả kinh doanh giữa các cơ sở (báo cáo bổ sung của Ban Giám đốc)
html = trang_ok(bgd, f"/BaoCao?loai=bc05&{KY}", "Mẫu số BC-05")
dong05 = re.findall(r'<tr><td class="c">(\d+)</td><td>([^<]+)</td>' + r'<td class="n">([^<]+)</td>' * 9 + r'</tr>', html)
tong05 = re.search(r'<td colspan="2">TỔNG CỘNG</td>' + r'<td class="n">([^<]+)</td>' * 9, html)
cot05 = all(abs(sum(so(d[2 + i]) for d in dong05) - so(tong05.group(1 + i))) < 0.5 for i in (0, 1, 3, 4, 5, 8)) if tong05 else False
kiem("BC_05 Mỗi cơ sở kinh doanh một dòng (3 cơ sở); dòng TỔNG CỘNG bằng tổng các dòng; tỷ trọng cộng lại 100%",
     len(dong05) == 3 and cot05 and abs(sum(so(d[9]) for d in dong05) - 100) < 0.5
     and all(abs(so(d[4]) - (round(so(d[3]) / so(d[2]) * 100, 1) if so(d[2]) else 0)) < 0.06 for d in dong05),
     [d[1] for d in dong05])
kiem("BC_05 Phân tích giữa các cơ sở không gồm Văn phòng Trung tâm", "Văn phòng Trung tâm (HQ)</td>" not in html
     and "Văn phòng Trung tâm" not in (re.search(r'<select name="coSo">(.*?)</select>', bgd.get(f"/BaoCao?loai=bc01&{KY}")[1], re.S) or [None, ""])[1])
h = trang_ok(bgd, "/BaoCao?loai=bc05&tu=2026-10-01&den=2026-10-15", "Mẫu số BC-05")
kiem("Báo cáo chọn kỳ theo dạng 'từ ngày - đến ngày'; cột so sánh là kỳ liền trước cùng số ngày; có ô ký và khổ rộng cho BC_05",
     "Từ ngày 01/10/2026 đến ngày 15/10/2026" in h and "01/10 - 15/10/2026" in h and "16/09 - 30/09/2026" in h
     and 'name="tu"' in h and 'name="den"' in h and "report-rong" in h and 'class="sign"' in h)
# Danh sách tổng của Ban Giám đốc: cột cơ sở + bộ lọc chung (cơ sở, nhân viên phụ trách)
ok_ds, chi_tiet_ds = True, []
for path in ["/Lead", "/KhachHang", "/HocVien", "/LopHoc?thoiGian=tatca", "/GhiDanh", "/YeuCau", "/TriAn", "/NguoiDung"]:
    h = bgd.get(path)[1]
    co = ("<th>Cơ sở</th>" in h or "/YeuCau" == path) and 'name="coSo"' in h
    ok_ds &= co
    if not co: chi_tiet_ds.append(path)
kiem("Danh sách tổng của Ban Giám đốc có cột cơ sở và bộ lọc theo cơ sở", ok_ds, chi_tiet_ds)
h_lead = bgd.get("/Lead")[1]
ds_cs = re.findall(r'<option value="(CS\d+)"', re.search(r'<select name="coSo"[^>]*>(.*?)</select>', h_lead, re.S).group(1))
tong_lead = tong_hien_thi(h_lead)
cong_lead = sum(tong_hien_thi(bgd.get(f"/Lead?coSo={c}")[1]) for c in ds_cs)
kiem("Bộ lọc cơ sở ở danh sách lead: chỉ gồm cơ sở kinh doanh; tổng lead = tổng lead của từng cơ sở",
     "CS00" not in ds_cs and len(ds_cs) == 3 and tong_lead == cong_lead and tong_lead > 0, f"{ds_cs} {tong_lead} vs {cong_lead}")
h_nv = bgd.get(f"/Lead?coSo={ds_cs[0]}")[1]
nv_cs = re.findall(r'<option value="(ND\d+)"', (re.search(r'<select name="nv"[^>]*>(.*?)</select>', h_nv, re.S) or [None, ""])[1]) if ds_cs else []
tong_nv = sum(tong_hien_thi(bgd.get(f"/Lead?coSo={ds_cs[0]}&nv={n}")[1]) for n in nv_cs)
kiem("Bộ lọc chung: chọn cơ sở thì danh sách tư vấn viên chỉ còn của cơ sở đó; tổng theo tư vấn viên = tổng của cơ sở",
     len(nv_cs) >= 1 and tong_nv == tong_hien_thi(h_nv), f"{len(nv_cs)} TVV, {tong_nv} vs {tong_hien_thi(h_nv)}")
h_tq = bgd.get("/")[1]
kiem("Thẻ chỉ số bấm được và mở danh sách tương ứng", '<a class="kpi" href="/Lead?tu=' in h_tq and 'href="/YeuCau?tt=mo' in h_tq
     and trang_ok(bgd, "/Lead?TrangThai=dangxuly") and "Lead đang xử lý ×" in bgd.get("/Lead?TrangThai=dangxuly")[1])
st_dd, h_dd, loc_dd = bgd.get("/DuDoan")
kiem("Ban Giám đốc không có mục 'Điểm dự đoán'", 'href="/DuDoan"' not in h_tq and (st_dd == 403 or "KhongCoQuyen" in (loc_dd or "")), st_dd)
# UC_15: Ban Giám đốc chỉ xem và tra cứu lead, yêu cầu hỗ trợ (không tạo, phân công hay điều chuyển)
h_lead_bgd = bgd.get("/Lead")[1]
h_yc_bgd = bgd.get("/YeuCau")[1]
st_tao, _, loc_tao = bgd.get("/Lead/Tao")
ma_bgd = re.search(r'href="/Lead/ChiTiet/(LD\d+)"', h_lead_bgd)
tv_truoc = re.search(r"Tư vấn viên ([^·<]+)", bgd.get(f"/Lead/ChiTiet/{ma_bgd.group(1)}")[1]) if ma_bgd else None
st_pc, _, loc_pc = bgd.post("/Lead/PhanCong", {"maLeads": ma_bgd.group(1), "maTuVan": "ND003"}, token_from="/Lead") if ma_bgd else (None, "", None)
tv_sau = re.search(r"Tư vấn viên ([^·<]+)", bgd.get(f"/Lead/ChiTiet/{ma_bgd.group(1)}")[1]) if ma_bgd else None
kiem("UC_15 Ban Giám đốc chỉ xem và tra cứu lead, yêu cầu hỗ trợ: không có nút tạo lead, ô điều chuyển; gõ URL tạo lead hoặc gửi điều chuyển bị chặn",
     'action="/Lead/PhanCong"' not in h_lead_bgd and 'href="/Lead/Tao"' not in h_lead_bgd and 'name="maLeads"' not in h_lead_bgd
     and 'name="NguonLead"' in h_lead_bgd and 'action="/YeuCau/DieuChuyen"' not in h_yc_bgd and 'name="q"' in h_yc_bgd
     and (st_tao == 403 or "KhongCoQuyen" in (loc_tao or "")) and (st_pc == 403 or "KhongCoQuyen" in (loc_pc or ""))
     and tv_truoc is not None and tv_sau is not None and tv_truoc.group(1) == tv_sau.group(1),
     f"tao={st_tao} {loc_tao} phancong={st_pc} {loc_pc}")
# UAT_31
t31 = tao_tai_khoan(bgd, "Trần Kiểm Thử", "TVV")
dong31 = re.search(r"<tr>(?:(?!</tr>).)*?Trần Kiểm Thử.*?</tr>", t31["ds"], re.S)
kiem("UAT_31 Bước 3: tài khoản xuất hiện trong danh sách, 'Đang hoạt động', đúng vai trò và cơ sở",
     t31["st"] == 302 and dong31 is not None and "Đang hoạt động" in dong31.group(0) and "Tư vấn viên" in dong31.group(0), t31["st"])
st, html, _ = bgd.post("/NguoiDung/Tao", {**t31["data"], "HoTen": "Trùng CCCD", "SDT": "0399" + ngau_nhien(6)}, token_from="/NguoiDung/Tao")
kiem("UAT_31 Bước 4: trùng CCCD -> báo đã được sử dụng, không tạo tài khoản", st == 200 and "CCCD đã được sử dụng" in html, st)
st, html, _ = bgd.post("/NguoiDung/Tao", {**t31["data"], "HoTen": "Trùng SĐT", "CCCD": "001" + ngau_nhien(9)}, token_from="/NguoiDung/Tao")
kiem("UAT_31 (UC_03) Trùng số điện thoại -> báo lỗi", st == 200 and "Số điện thoại đã được dùng" in html, st)
mk31 = "BatDau2026"
if t31["tk"]:
    nv31, st, loc31, _ = dang_nhap(t31["tk"], "TamThoi123")
    kiem("UAT_31 Bước 5 (UC_03): lần đăng nhập đầu bị buộc đổi mật khẩu tạm", st == 302 and "DoiMatKhau" in (loc31 or ""), loc31)
    st, _, _ = doi_mat_khau(nv31, "TamThoi123", mk31)
    html = nv31.get("/")[1]
    kiem("UAT_31 Bước 5: đăng nhập thành công, chỉ thấy chức năng của tư vấn viên",
         st == 302 and "Lead của tôi" in html and 'href="/YeuCau"' not in html and 'href="/BaoCao"' not in html, st)
    # UAT_32 đổi vai trò TVV -> CSKH
    if t31["ma"]:
        st, html, _ = bgd.post(f"/NguoiDung/Sua/{t31['ma']}", {**t31["data"], "MaVaiTro": "CSKH", "TaiKhoan": t31["tk"]}, token_from=f"/NguoiDung/Sua/{t31['ma']}")
        st_cu, _, loc_cu = nv31.get("/")
        nv32, st_dn, _, _ = dang_nhap(t31["tk"], mk31)
        html = nv32.get("/")[1]
        st_lead, _, loc_lead = nv32.get("/Lead")
        kiem("UAT_32 Đổi vai trò: phiên cũ hết hiệu lực, đăng nhập lại thấy thanh điều hướng của CSKH",
             st == 302 and st_cu == 302 and st_dn == 302 and 'href="/YeuCau"' in html and "Lead của tôi" not in html, f"lưu={st} cũ={st_cu}")
        kiem("UAT_32 Chức năng của vai trò cũ (Lead của tôi) không còn truy cập được",
             st_lead == 403 or "KhongCoQuyen" in (loc_lead or ""), f"{st_lead} {loc_lead}")
        # UC_03: quản lý sửa được tên tài khoản (duy nhất, 3-20 ký tự)
        url31 = f"/NguoiDung/Sua/{t31['ma']}"
        du31 = {**t31["data"], "MaVaiTro": "CSKH"}
        sua31 = bgd.get(url31)[1]
        kiem("UC_03 Trang sửa người dùng có ô 'Tên tài khoản' điền sẵn tên hiện tại",
             f'name="TaiKhoan" value="{t31["tk"]}"' in sua31, url31)
        st, html, _ = bgd.post(url31, {**du31, "TaiKhoan": "thuha"}, token_from=url31)
        kiem("UC_03 Đổi sang tên tài khoản đã có -> báo lỗi tại ô, không lưu",
             st == 200 and re.search(r'name="TaiKhoan"[^>]*>\s*<div class="field-error">Tên tài khoản đã tồn tại', html) is not None, st)
        st, html, _ = bgd.post(url31, {**du31, "TaiKhoan": "kiem thu"}, token_from=url31)
        kiem("UC_03 Tên tài khoản sai định dạng (có dấu cách) -> báo lỗi tại ô", st == 200 and "Tên tài khoản 3-20 ký tự" in html, st)
        tk_moi = "kt" + ngau_nhien(6)
        st, _, _ = bgd.post(url31, {**du31, "TaiKhoan": tk_moi.upper()}, token_from=url31)
        _, st_moi, loc_moi, _ = dang_nhap(tk_moi, mk31)
        _, st_cu, loc_cu, html_cu = dang_nhap(t31["tk"], mk31)
        kiem("UC_03 Đổi tên tài khoản: lưu vào CSDL (chữ thường), đăng nhập bằng tên mới được, tên cũ không còn dùng được",
             st == 302 and st_moi == 302 and "DangNhap" not in (loc_moi or "") and st_cu == 200 and "Đăng nhập không thành công" in html_cu,
             f"lưu={st} mới={st_moi} {loc_moi} cũ={st_cu}")
        st, _, _ = bgd.post(url31, {**du31, "TaiKhoan": t31["tk"]}, token_from=url31)
        kiem("UC_03 Đổi lại tên tài khoản cũ được", st == 302 and dang_nhap(t31["tk"], mk31)[1] == 302, st)
else:
    kiem("UAT_31 Lấy tên tài khoản vừa tạo", False)

# UAT_33 khóa tài khoản: tư vấn viên đã có lead + lịch sử chăm sóc
t33 = tao_tai_khoan(bgd, "Đỗ Kiểm Khóa", "TVV")
ma33 = None
if t33["tk"] and t33["ma"]:
    nv33, *_ = dang_nhap(t33["tk"], "TamThoi123")
    doi_mat_khau(nv33, "TamThoi123", mk31)
    ma33, *_ = tao_lead(nv33, "Vũ Thị Lan", "07" + ngau_nhien(8))
    if ma33:
        nv33.post(f"/Lead/GhiNhanTuongTac/{ma33}", {"HinhThuc": "Gọi điện", "NoiDung": "Liên hệ lần đầu (UAT_33).", "KetQua": "Đang cân nhắc"},
                  token_from=f"/Lead?chon={ma33}")
    # Còn lead đang xử lý -> phải chọn tư vấn viên nhận lại trước khi khóa (UC_03 luồng phụ 2)
    sua33 = bgd.get(f"/NguoiDung/Sua/{t33['ma']}")[1]
    chon = re.search(r'<select id="chuyenLeadCho" name="chuyenLeadCho" required>(.*?)</select>', sua33, re.S)
    nguoi_nhan = re.findall(r'<option value="(ND\d+)">([^<]+)</option>', chon.group(1)) if chon else []
    kiem("UAT_33 Nhân viên còn lead đang xử lý: trang khóa tài khoản bắt buộc chọn tư vấn viên nhận lại",
         chon is not None and len(nguoi_nhan) > 0 and "Phải chọn tư vấn viên nhận lại" in sua33, len(nguoi_nhan))
    st0, _, _ = bgd.post(f"/NguoiDung/TrangThai/{t33['ma']}", {"trangThai": "Đã khóa", "chuyenLeadCho": ""}, token_from=f"/NguoiDung/Sua/{t33['ma']}")
    sau0 = bgd.get(f"/NguoiDung/Sua/{t33['ma']}")[1]
    ds0 = bgd.get("/NguoiDung?q=" + urllib.parse.quote("Đỗ Kiểm Khóa"))[1]
    kiem("UAT_33 Khóa khi chưa chọn người nhận -> bị từ chối kèm thông báo, tài khoản vẫn đang hoạt động",
         st0 == 302 and "Vui lòng chọn tư vấn viên nhận lại" in sau0
         and re.search(r"<tr>(?:(?!</tr>).)*?Đỗ Kiểm Khóa(?:(?!</tr>).)*?Đang hoạt động", ds0, re.S) is not None, st0)
    TK_THEO_MA = {"ND002": "thuha", "ND003": "quangvinh"}
    ma_nhan, ten_nhan = next(((m, t) for m, t in nguoi_nhan if m in TK_THEO_MA), nguoi_nhan[0] if nguoi_nhan else ("", ""))
    st, _, _ = bgd.post(f"/NguoiDung/TrangThai/{t33['ma']}", {"trangThai": "Đã khóa", "chuyenLeadCho": ma_nhan}, token_from=f"/NguoiDung/Sua/{t33['ma']}")
    ds = bgd.get("/NguoiDung?q=" + urllib.parse.quote("Đỗ Kiểm Khóa"))[1]
    kiem("UAT_33 Chọn người nhận rồi khóa -> tài khoản chuyển sang 'Đã khóa'",
         st == 302 and re.search(r"<tr>(?:(?!</tr>).)*?Đỗ Kiểm Khóa(?:(?!</tr>).)*?Đã khóa", ds, re.S) is not None, st)
    st_cu, _, _ = nv33.get("/")
    _, st, _, html = dang_nhap(t33["tk"], mk31)
    kiem("UAT_33 Đăng nhập bị từ chối kèm thông báo; phiên đang mở cũng hết hiệu lực",
         st == 200 and "Đã khóa" in html and st_cu == 302, f"đăng nhập={st} phiên cũ={st_cu}")
    ct = bgd.get(f"/Lead/ChiTiet/{ma33}")[1] if ma33 else ""
    tb_nhan = dang_nhap(TK_THEO_MA[ma_nhan])[0].get("/ThongBao")[1] if ma_nhan in TK_THEO_MA else ""
    kiem("UAT_33 Lead chuyển sang tư vấn viên nhận lại, lịch sử chăm sóc giữ nguyên; người nhận có thông báo",
         "Vũ Thị Lan" in ct and ten_nhan.strip() in ct and "Liên hệ lần đầu (UAT_33)." in ct and "Đỗ Kiểm Khóa" in ct
         and "Đỗ Kiểm Khóa" in tb_nhan, ma_nhan)
else:
    kiem("UAT_33 Tạo tài khoản để khóa", False, t33["st"])

# UAT_34 danh mục nguồn lead
ten_nguon = "TikTok" + str(random.randint(100, 999))
st, _, _ = bgd.post("/DanhMuc/ThemNguon", {"tenNguon": ten_nguon}, token_from="/DanhMuc/NguonLead")
st2, _, _ = bgd.post("/DanhMuc/ThemNguon", {"tenNguon": ten_nguon}, token_from="/DanhMuc/NguonLead")
html = bgd.get("/DanhMuc/NguonLead")[1]
kiem("UAT_34 Thêm nguồn lead mới; thêm lại nguồn trùng tên bị từ chối", st == 302 and ten_nguon in html and "đã có trong danh mục" in html)
kiem("UAT_34 Nguồn mới xuất hiện trong biểu mẫu 'Tạo lead mới' của tư vấn viên", ten_nguon in p.get("/Lead/Tao")[1])

print("== Chức năng bổ sung: phân tích, báo cáo theo vai trò (UC_16) ==")


def kpi(html, nhan):
    m = re.search(r"<div class='lbl'>" + re.escape(nhan) + r"</div><div class='val'>([^<]+)</div>", html_lib.unescape(html))
    return m.group(1) if m else None


h_tv = trang_ok(p, "/PhanTich", "Phân tích cá nhân")
h_cs = trang_ok(cskh, "/PhanTich", "Phân tích cá nhân")
h_ql = trang_ok(ql, "/PhanTich", "Phân tích cơ sở")
h_bgd = trang_ok(bgd, "/PhanTich", "Phân tích toàn công ty")
nav = {ten: s.get("/")[1] for ten, s in (("TVV", p), ("CSKH", cskh), ("QLCS", ql), ("BGD", bgd))}
kiem("UAT_41 Mỗi vai trò có mục 'Phân tích' trên thanh điều hướng", all('href="/PhanTich"' in h for h in nav.values()))
kiem("UAT_41 Tư vấn viên: số liệu cá nhân (lead, tương tác, chuyển đổi, tỷ lệ, doanh thu) và hồ sơ khách hàng đang phụ trách",
     all(kpi(h_tv, n) is not None for n in ("Lead mới nhận", "Lượt tương tác", "Chuyển đổi thành công", "Tỷ lệ chốt thành công"))
     and "Khách hàng tiềm năng đang phụ trách" in h_tv and "<svg" in h_tv and "Nguyễn Thu Hà" in h_tv)
kiem("UAT_41 CSKH: kết quả chăm sóc cá nhân và tình hình khách hàng, học viên của cơ sở",
     "Trần Minh Khoa" in h_cs and "Khách hàng và học viên của cơ sở" in h_cs and "<svg" in h_cs)
dong_tv = re.search(r'<td class="strong">Nguyễn Thu Hà\s*</td>\s*<td class="right">\d+</td>\s*<td class="right">\d+</td>\s*<td class="right">\d+</td>'
                    r'\s*<td class="right">\d+</td>\s*<td class="right">(\d+)</td>', h_ql)
kiem("UAT_41 Quản lý cơ sở: bảng từng tư vấn viên, CSKH, khóa học; số chuyển đổi của TVV khớp trang phân tích cá nhân của TVV đó",
     all(x in h_ql for x in ("Tư vấn viên", "Nhân viên CSKH", "Khóa học và lớp học", "Tổng cộng"))
     and dong_tv is not None and dong_tv.group(1) == kpi(h_tv, "Chuyển đổi thành công"), f"{dong_tv and dong_tv.group(1)} vs {kpi(h_tv, 'Chuyển đổi thành công')}")
st, h_ql2, _ = ql.get("/PhanTich/CoSo/CS02")
kiem("UAT_41 Quản lý cơ sở chỉ xem được cơ sở của mình", st == 200 and "Nguyễn Thu Hà" in h_ql2, st)
kiem("UAT_41 Ban Giám đốc: tình hình toàn công ty và bảng từng cơ sở có liên kết xem chi tiết",
     "Theo cơ sở" in h_bgd and "/PhanTich/CoSo/CS01" in h_bgd and "Tổng cộng" in h_bgd)
h_bgd_cs = trang_ok(bgd, "/PhanTich/CoSo/CS01", "Phân tích cơ sở")
kiem("UAT_41 Ban Giám đốc đi sâu vào một cơ sở thấy cùng số liệu như quản lý cơ sở đó", dong_tv is not None and dong_tv.group(0) in h_bgd_cs)
st, _, loc = p.get("/PhanTich/CoSo/CS01")
kiem("UAT_41 Tư vấn viên không mở được trang phân tích cơ sở", st == 403 or "KhongCoQuyen" in (loc or ""), f"{st} {loc}")

print("== Nhóm 6: Yêu cầu phi chức năng (Bảng 3.54) ==")
thoi_gian = []
for _ in range(5):
    t0 = time.time()
    st, html, _ = p.get("/Lead")
    thoi_gian.append(time.time() - t0)
tb = sum(thoi_gian) / len(thoi_gian)
kiem(f"UAT_35 Mở 'Lead của tôi' (kèm điểm) 5 lần: trung bình {tb:.2f} giây (ngưỡng 3 giây)", tb <= 3 and "<span class='pct'>" in html, thoi_gian)
form = p.get("/Lead/Tao")[1]
# lead đầu danh sách hiện tại (lead đầu lúc bắt đầu có thể đã được điều chuyển cho tư vấn viên khác ở UAT_25)
ma_ht = (re.findall(r"chon=(LD\d+)", p.get("/Lead")[1]) or ma_dau)[0]
ct = p.get(f"/Lead?chon={ma_ht}")[1]
kiem("UAT_36 (thay thế tự động) Ba tác vụ đi được bằng giao diện với nhãn tiếng Việt: tạo lead, ghi nhận chăm sóc, xem điểm",
     all(x in form for x in ("Tạo lead mới", "Lưu lead", "Người liên hệ là phụ huynh")) and "Ghi nhận tương tác mới" in ct and "Xem chi tiết điểm" in ct)
print("     Ghi chú UAT_36: đánh giá thật cần một người dùng chưa từng dùng hệ thống tự làm 3 tác vụ (khóa luận Bảng 3.54).")

# ===================================================================================================
dat = sum(1 for _, d in ket_qua if d)
print(f"\nKẾT QUẢ CHI TIẾT: {dat}/{len(ket_qua)} kiểm tra đạt")
theo_uat = {}
for ten, d in ket_qua:
    m = re.match(r"UAT_(\d+)", ten)
    if m:
        theo_uat.setdefault(int(m.group(1)), []).append(d)
print("\nTỔNG HỢP THEO TEST CASE (UAT_14 chạy riêng với --khong-ml):")
for n in sorted(UU_TIEN):
    if n in theo_uat:
        print(f"  UAT_{n:02d} [{UU_TIEN[n]:<10}] {'Đạt' if all(theo_uat[n]) else 'Không đạt'} ({sum(theo_uat[n])}/{len(theo_uat[n])})")
    elif n != 14:
        print(f"  UAT_{n:02d} [{UU_TIEN[n]:<10}] CHƯA KIỂM THỬ")
uat_dat = [n for n, v in theo_uat.items() if all(v)]
cao_khong_dat = [n for n, v in theo_uat.items() if UU_TIEN[n] == "Cao" and not all(v)]
print(f"\nUAT đạt: {len(uat_dat)}/{len(theo_uat)}; ca ưu tiên Cao không đạt: {cao_khong_dat or 'không có'}")
sys.exit(0 if dat == len(ket_qua) else 1)
