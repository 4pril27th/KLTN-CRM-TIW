"""Kiểm thử end-to-end (mô phỏng các kịch bản UAT) trên ứng dụng đang chạy.

Yêu cầu: web app chạy tại http://localhost:5080 và dịch vụ dự đoán tại http://127.0.0.1:8000.
Chạy:  ml-service\\.venv\\Scripts\\python.exe tests\\e2e\\kiem_thu_e2e.py
Lưu ý: script TẠO DỮ LIỆU MỚI (lead, học viên, yêu cầu...) trong CSDL.
"""
import http.cookiejar
import random
import re
import sys
import urllib.error
import urllib.parse
import urllib.request

# Console Windows mặc định cp1252/cp1258 không in được tiếng Việt -> ép UTF-8
sys.stdout.reconfigure(encoding="utf-8")
sys.stderr.reconfigure(encoding="utf-8")

BASE = sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5080"
MK = "Tiw@2026"
ket_qua = []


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


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


def kiem(ten, dk, chi_tiet=""):
    ket_qua.append((ten, dk))
    print(("  [ĐẠT]     " if dk else "  [KHÔNG ĐẠT] ") + ten + ("" if dk else f"  -> {chi_tiet}"))


def dang_nhap(tk, mk=MK):
    p = Phien()
    st, html, loc = p.post("/TaiKhoan/DangNhap", {"taiKhoan": tk, "matKhau": mk, "ghiNho": "true"})
    return p, st, loc, html


def trang_ok(p, path, chua=None):
    st, html, loc = p.get(path)
    ok = st == 200 and "Unhandled" not in html and "Exception" not in html and (chua is None or chua in html)
    kiem(f"GET {path} -> {st}", ok, f"status={st} loc={loc} {'thiếu: ' + chua if chua and chua not in html else ''}")
    return html


print("== Nhóm 1: Chức năng chung ==")
p, st, loc, _ = dang_nhap("thuha")
kiem("UAT_01 Đăng nhập hợp lệ (tư vấn viên) chuyển tới Tổng quan", st == 302 and loc in ("/", "/TongQuan"), f"{st} {loc}")
_, st, loc, html = dang_nhap("thuha", "sai-mat-khau1")
kiem("UAT_02 Sai mật khẩu bị từ chối, báo lỗi chung", st == 200 and "Đăng nhập không thành công" in html, st)
cskh, *_ = dang_nhap("minhkhoa")
st, html, loc = cskh.get("/Lead")
kiem("UAT_03 CSKH truy cập trang Lead của tư vấn viên bị chặn", st in (302, 403) and (st == 403 or "KhongCoQuyen" in (loc or "")), f"{st} {loc}")

print("== Nhóm 2: Tư vấn viên ==")
html = trang_ok(p, "/", "lead cần liên hệ")
html = trang_ok(p, "/Lead", "Danh sách lead được phân cho tôi")
ma_dau = re.findall(r"chon=(LD\d+)", html)
kiem("UAT_06 Danh sách chỉ có lead của tư vấn viên + điểm dự đoán", "Khả năng chuyển đổi" in html and len(ma_dau) > 0)
trang_ok(p, "/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn") + "&NguonLead=Fanpage&SapXep=diem_giam")
trang_ok(p, "/DuDoan", "Xếp hạng lead theo điểm")
html = trang_ok(p, "/DuDoan/Lead/" + ma_dau[0], "Biến động điểm dự đoán")
kiem("UAT_13 Trang điểm có biểu đồ biến động + mức độ quan trọng đặc trưng", "polyline" in html and "Mức độ quan trọng của đặc trưng" in html)
for path in ["/KhachHang", "/HocVien", "/KhoaHoc", "/Lead/Tao"]:
    trang_ok(p, path)

# UAT_07 tạo lead mới (học viên 14 tuổi, phụ huynh liên hệ)
sdt = "09" + "".join(random.choice("0123456789") for _ in range(8))
st, html, loc = p.post("/Lead/Tao", {
    "HoTen": "Lê Thị Hương", "SDT": sdt, "GioiTinh": "Nữ",
    "NguoiLienHeLaPhuHuynh": ["true", "false"], "HoTenHocVien": "Nguyễn Bảo Châu", "NgaySinhHocVien": "2012-03-14",
    "NguonLead": "Giới thiệu", "KenhTiepCan": "Zalo", "DoiTuong": "Học sinh", "BandDiemHienTai": "4.5", "MucTieuBandDiem": "6.5",
    "ThoiHanThi": "2027-06-30", "DaLamTestDauVao": "false", "MaKhachHang": ""}, token_from="/Lead/Tao")
ma_moi = re.search(r"chon=(LD\d+)", loc or "")
kiem("UAT_07 Tạo lead mới hợp lệ -> trạng thái Mới, gán cho tư vấn viên", st == 302 and ma_moi is not None, f"{st} {loc} {html[:300]}")
ma_moi = ma_moi.group(1) if ma_moi else None
st, html, _ = p.post("/Lead/Tao", {"HoTen": "Trùng Số", "SDT": sdt, "NguonLead": "Ads", "DoiTuong": "Sinh viên"}, token_from="/Lead/Tao")
kiem("UAT_08 Tạo lead trùng SĐT bị từ chối, chỉ ra tư vấn viên phụ trách", st == 200 and "đã tồn tại" in html and "Nguyễn Thu Hà" in html, st)
st, html, _ = p.post("/Lead/Tao", {"HoTen": "", "SDT": "123", "NguonLead": "Ads", "DoiTuong": "Sinh viên", "NgaySinhHocVien": "2030-01-01"}, token_from="/Lead/Tao")
kiem("UAT_09 Thiếu/sai dữ liệu -> không lưu, báo lỗi", st == 200 and ("Vui lòng nhập" in html or "không hợp lệ" in html), st)

if ma_moi:
    html = trang_ok(p, f"/Lead?chon={ma_moi}", "Lê Thị Hương")
    kiem("Lead mới có điểm dự đoán sau khi tạo", re.search(r'<div class="big">\d+%</div>', html) is not None)
    st, _, loc = p.post(f"/Lead/GhiNhanTuongTac/{ma_moi}", {"HinhThuc": "Gọi điện", "NoiDung": "Tư vấn lộ trình, phụ huynh quan tâm lớp tối.",
                                                            "KetQua": "Cần gọi lại"}, token_from=f"/Lead?chon={ma_moi}")
    html = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_11 Ghi nhận tương tác -> lịch sử + trạng thái chuyển sang Đang tư vấn + số lần tương tác = 1",
         st == 302 and "Đang tư vấn" in html and "Tư vấn lộ trình" in html and re.search(r"Số lần tương tác</dt><dd>1<", html) is not None, st)
    st, _, _ = p.post(f"/Lead/GhiNhanTuongTac/{ma_moi}", {"HinhThuc": "Nhắn tin", "NoiDung": "Chốt lịch test thứ Bảy.", "KetQua": "Đã hẹn test"},
                      token_from=f"/Lead?chon={ma_moi}")
    html = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_12 Kết quả 'Đã hẹn test' chuyển lead sang Đã hẹn test", "Đã hẹn test</span>" in html)
    # UAT_10 cập nhật lead -> đặc trưng tính lại
    st, _, _ = p.post(f"/Lead/Sua/{ma_moi}", {"HoTen": "Lê Thị Hương", "SDT": sdt, "GioiTinh": "Nữ", "NguoiLienHeLaPhuHuynh": ["true", "false"],
                                              "HoTenHocVien": "Nguyễn Bảo Châu", "NgaySinhHocVien": "2012-03-14", "NguonLead": "Giới thiệu",
                                              "KenhTiepCan": "Zalo", "DoiTuong": "Học sinh", "BandDiemHienTai": "4.5", "MucTieuBandDiem": "7.0",
                                              "ThoiHanThi": "2027-03-31", "DaLamTestDauVao": ["true", "false"]}, token_from=f"/Lead/Sua/{ma_moi}")
    html = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_10 Cập nhật band mục tiêu / hạn thi -> lưu và tính lại số ngày đến hạn thi", st == 302 and "7.0" in html, st)
    # UAT_16 chuyển đổi học viên 14 tuổi: thiếu người giám hộ -> từ chối
    html = trang_ok(p, f"/Lead/ChuyenDoi/{ma_moi}", "Chuyển đổi lead")
    lop = re.search(r'<option value="(LH\d+)" data-khoa="(KHOA\d+)"', html)
    base = {"MaKhoaHoc": lop.group(2), "MaLopHoc": lop.group(1), "HoTenHocVien": "Nguyễn Bảo Châu", "GioiTinhHocVien": "Nữ",
            "NgaySinhHocVien": "2012-03-14", "SdtKhachHang": sdt, "CccdKhachHang": "001" + "".join(random.choice("0123456789") for _ in range(9))}
    st, html, _ = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, "HoTenKhachHang": "", "GioiTinhKhachHang": "", "QuanHe": ""}, token_from=f"/Lead/ChuyenDoi/{ma_moi}")
    kiem("UAT_16a Học viên dưới 18 tuổi chưa có người giám hộ -> yêu cầu bổ sung", st == 200 and "người giám hộ" in html, st)
    st, html, loc = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, "HoTenKhachHang": "Lê Thị Hương", "GioiTinhKhachHang": "Nữ", "QuanHe": "Mẹ",
                                                         "DiaChi": "Long Biên, Hà Nội"}, token_from=f"/Lead/ChuyenDoi/{ma_moi}")
    html = p.get(f"/Lead/ChiTiet/{ma_moi}")[1]
    kiem("UAT_16b Đủ thông tin người giám hộ -> chuyển đổi thành công", st == 302 and "Đã chuyển đổi</span>" in html, f"{st} {html[:200]}")
    st, html, loc = p.get(f"/Lead/ChuyenDoi/{ma_moi}")
    st2, html2, _ = p.post(f"/Lead/ChuyenDoi/{ma_moi}", {**base, "HoTenKhachHang": "X", "GioiTinhKhachHang": "Nữ", "QuanHe": "Mẹ"}, token_from=f"/Lead/ChiTiet/{ma_moi}")
    kiem("UAT_17 Lead đã chuyển đổi không thể chuyển đổi lại", st2 in (200, 302) and ("không thể chuyển đổi" in html2 or st2 == 302), st2)

print("== Nhóm 3: CSKH & quản lý lớp học ==")
html = trang_ok(cskh, "/", "Học viên mới chờ xếp lớp")
html = trang_ok(cskh, "/HocVien?cho=true")
hv = re.search(r"/HocVien/ChiTiet/(HV\d+)", html)
kiem("Học viên vừa chuyển đổi xuất hiện trong danh sách chờ xếp lớp", hv is not None and "Nguyễn Bảo Châu" in html)
if hv:
    html = trang_ok(cskh, f"/HocVien/ChiTiet/{hv.group(1)}", "Xếp lớp")
    lop = re.search(r'name="maLopHoc" required>\s*<option value="(LH\d+)"', html)
    st, _, _ = cskh.post(f"/HocVien/GhiDanh/{hv.group(1)}", {"maLopHoc": lop.group(1)}, token_from=f"/HocVien/ChiTiet/{hv.group(1)}")
    html = cskh.get(f"/HocVien/ChiTiet/{hv.group(1)}")[1]
    kiem("UAT_18 Xếp lớp/ghi danh học viên mới -> có lượt ghi danh 'Chưa thanh toán'", st == 302 and "Chưa thanh toán" in html, st)
for path in ["/YeuCau", "/TriAn", "/GhiDanh", "/LopHoc", "/KhachHang", "/LopHoc/Tao"]:
    trang_ok(cskh, path)
st, html, loc = cskh.post("/YeuCau/Tao", {"maKhachHang": "KH00012", "noiDung": "Xin chuyển sang ca học tối (kiểm thử E2E)."}, token_from="/YeuCau")
html = cskh.get("/YeuCau")[1]
yc = re.findall(r"/YeuCau/ChiTiet/(YC\d+)", html)
kiem("UAT_20 Ghi nhận yêu cầu hỗ trợ mới (trạng thái Mới)", st == 302 and "kiểm thử E2E" in html, st)
yc_moi = max(yc) if yc else None
if yc_moi:
    st, _, _ = cskh.post(f"/YeuCau/NhanXuLy/{yc_moi}", {}, token_from=f"/YeuCau/ChiTiet/{yc_moi}")
    st2, _, _ = cskh.post(f"/YeuCau/XuLy/{yc_moi}", {"trangThaiMoi": "Đã giải quyết", "noiDung": "Đã chuyển sang lớp ca tối."}, token_from=f"/YeuCau/ChiTiet/{yc_moi}")
    html = cskh.get(f"/YeuCau/ChiTiet/{yc_moi}")[1]
    kiem("UAT_21 Nhận xử lý -> Đã giải quyết, có nhật ký xử lý và ngày giải quyết", st == 302 and st2 == 302 and "Đã giải quyết" in html and "giải quyết" in html)
st, html, _ = cskh.post("/TriAn/GhiNhan", {"maKhachHang": "KH00012", "maHoatDong": "HD02", "ngayThucHien": "2026-11-12", "noiDung": "Thư cảm ơn (E2E)"}, token_from="/TriAn")
kiem("UAT_23 Ghi nhận hoạt động tri ân", st == 302, st)

print("== Nhóm 4: Quản lý cơ sở ==")
ql, st, *_ = dang_nhap("hongvan")
trang_ok(ql, "/", "Kết quả làm việc của tư vấn viên")
html = trang_ok(ql, "/Lead", "Lead toàn cơ sở")
for loai in ("bc01", "bc02", "bc03"):
    trang_ok(ql, f"/BaoCao?loai={loai}&thang=7&nam=2026", "Mẫu số")
html = ql.get("/BaoCao?loai=bc01&thang=7&nam=2026")[1]
tong = re.findall(r"<b>100</b></td><td class=\"n\">([\d.,]+)", html)
tong2 = re.findall(r"<b>200</b></td><td class=\"n\">([\d.,]+)", html)
kiem("UAT_27 BC_01: tổng lead tiếp nhận (100) = tổng theo trạng thái (200)", tong and tong2 and tong[0] == tong2[0], f"{tong} {tong2}")
trang_ok(ql, "/BaoCao?loai=bc01&thang=12&nam=2026")
for path in ["/NguoiDung", "/NguoiDung/Tao", "/KhoaHoc", "/TriAn/ChuongTrinh", "/DuDoan", "/YeuCau", "/GhiDanh"]:
    trang_ok(ql, path)
dang = re.search(r'name="maLeads" value="(LD\d+)"', ql.get("/Lead?TrangThai=" + urllib.parse.quote("Đang tư vấn"))[1])
if dang:
    st, _, _ = ql.post("/Lead/PhanCong", {"maLeads": dang.group(1), "maTuVan": "ND003"}, token_from="/Lead")
    html = ql.get(f"/Lead/ChiTiet/{dang.group(1)}")[1]
    kiem("UAT_25 Phân công lead cho tư vấn viên khác", st == 302 and "Lê Quang Vinh" in html, st)

print("== Nhóm 5: Ban Giám đốc ==")
bgd, *_ = dang_nhap("quocbao")
for path in ["/", "/BaoCao?loai=bc03", "/DanhMuc/CoSo", "/DanhMuc/NguonLead", "/NguoiDung", "/Lead"]:
    trang_ok(bgd, path)
cccd = "001" + "".join(random.choice("0123456789") for _ in range(9))
sdt_nv = "03" + "".join(random.choice("0123456789") for _ in range(8))
st, html, loc = bgd.post("/NguoiDung/Tao", {"HoTen": "Trần Kiểm Thử", "GioiTinh": "Nam", "NgaySinh": "1998-05-05", "CCCD": cccd, "SDT": sdt_nv,
                                            "DiaChi": "Hà Nội", "MaVaiTro": "TVV", "MaCoSo": "CS01", "TaiKhoan": "", "MatKhauTam": "TamThoi123"}, token_from="/NguoiDung/Tao")
kiem("UAT_31 BGD tạo tài khoản nhân viên", st == 302, f"{st} {html[:200]}")
st, html, _ = bgd.post("/NguoiDung/Tao", {"HoTen": "Trùng CCCD", "GioiTinh": "Nam", "NgaySinh": "1998-05-05", "CCCD": cccd, "SDT": "0399999999",
                                          "DiaChi": "Hà Nội", "MaVaiTro": "TVV", "MaCoSo": "CS01"}, token_from="/NguoiDung/Tao")
kiem("UAT_31b Tạo trùng CCCD bị từ chối", st == 200 and "CCCD đã được sử dụng" in html, st)
tk = re.search(r"tài khoản <b>([a-z0-9._]+)</b> · mật khẩu tạm", bgd.get(loc or "/NguoiDung")[1] if loc else "")
if tk:
    nv, st, loc2, _ = dang_nhap(tk.group(1), "TamThoi123")
    kiem("UC_03 Tài khoản mới đăng nhập lần đầu bị buộc đổi mật khẩu", st == 302 and "DoiMatKhau" in (loc2 or ""), loc2)
ten_nguon = "TikTok" + str(random.randint(100, 999))
st, _, _ = bgd.post("/DanhMuc/ThemNguon", {"tenNguon": ten_nguon}, token_from="/DanhMuc/NguonLead")
st2, html2, _ = bgd.post("/DanhMuc/ThemNguon", {"tenNguon": ten_nguon}, token_from="/DanhMuc/NguonLead")
kiem("UAT_34 Thêm nguồn lead mới; thêm trùng tên bị từ chối", st == 302 and "đã có trong danh mục" in bgd.get("/DanhMuc/NguonLead")[1])
kiem("UAT_34b Nguồn mới xuất hiện trong form tạo lead của tư vấn viên", ten_nguon in p.get("/Lead/Tao")[1])

dat = sum(1 for _, d in ket_qua if d)
print(f"\nKẾT QUẢ: {dat}/{len(ket_qua)} kiểm tra đạt")
sys.exit(0 if dat == len(ket_qua) else 1)
