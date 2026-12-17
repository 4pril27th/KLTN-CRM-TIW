"""Sinh dữ liệu khởi tạo (seed) cho CSDL CRM từ file Excel mô phỏng + dữ liệu bổ sung tự sinh.

- 3 cơ sở kinh doanh: CS01 Nguyễn Văn Cừ, CS02 Trần Khát Chân (quy mô lớn hơn), CS03 Ngoại Giao Đoàn (quy mô nhỏ hơn) và
  văn phòng trung tâm CS00 (Ban Giám đốc). Mỗi cơ sở có quản lý, tư vấn viên, nhân viên CSKH, lớp học, khách hàng cũ riêng.
- 3 sheet Lead / ChiTietLead / LichSuChamSoc của file Excel (tools/seed/mo_rong_du_lieu_huan_luyen.py tạo 7.350 lead của
  3 cơ sở, sau đó tools/seed/dieu_chinh_tuong_tac.py giảm còn tối đa 8 lần tương tác/lead) được GIỮ NGUYÊN (trạng thái, tư vấn viên, cơ sở, ngày tạo,
  đặc trưng, tương tác): chỉ đổi mã số sang VARCHAR(10) và bổ sung họ tên, SĐT mà file Excel cố ý bỏ trống.
- File Excel được trích xuất lúc 03/11/2026 06:00. Từ mốc đó đến ngày chạy (--den), script MÔ PHỎNG TIẾP hoạt động
  vận hành của từng cơ sở: lead mới mỗi ngày (~30 lead/ngày cả hệ thống: CS01 ~10, CS02 ~14, CS03 ~6) chia cho tư vấn viên
  đang ít lead nhất của cơ sở, lead đang xử lý được liên hệ vài ngày một lần, mỗi lead tối đa 8 lần tương tác (lần thứ 8 là
  lần chốt kết quả), lead để lâu dễ chốt hơn, xác suất đăng ký theo điểm của mô hình; tỉ lệ chuyển đổi của từng tư vấn viên
  theo tháng giữ trong khoảng 10-30%. Học viên mới được xếp vào lớp khai giảng gần nhất còn chỗ. Phần này KHÔNG thuộc dữ liệu
  huấn luyện. Những ngày cuối (đến --den, ví dụ buổi sáng ngày demo): lead đang xử lý nào cũng được liên hệ trong 3 ngày gần
  nhất, mỗi tư vấn viên 1-4 lead chờ đủ 3 ngày (các cuộc gọi gần nhất bị từ chối / không nghe máy), 55-65% lead đã liên hệ
  trong ngày.
- Số lead tiếp nhận các tháng tương đương nhau (~920 lead/tháng): tháng nào file thưa (không có lead tạo trong 16/08-09/09,
  tháng 9-10 ít lead) được BỔ SUNG lead mô phỏng vào những ngày còn thiếu, chăm sóc và chốt theo cùng quy tắc trên (cũng
  KHÔNG thuộc dữ liệu huấn luyện; lead của file giữ nguyên).
- Doanh thu các tháng năm 2026 tương đương nhau (~2,85 tỷ/tháng, tháng đang diễn ra theo số ngày đã qua): ngoài lượt ghi danh
  khi chuyển đổi lead, học viên cũ học tiếp khóa sau được bù cho từng tháng; lớp sắp khai giảng chỉ lấp thêm khi doanh thu
  tháng đăng ký chưa vượt mức.
- Lớp học: lịch khai giảng mỗi 2-4 tuần theo khóa, các cơ sở lệch lịch nhau; mỗi lớp có ngày dự kiến kết thúc (12 tuần,
  khóa chuyên sâu 8 tuần, khóa online 10 tuần), sĩ số tối đa 10-20; lớp sắp khai giảng có lớp kín chỗ, lớp còn chỗ.
- Các bảng còn lại (NguoiDung, KhachHang, HocVien, KhoaHoc, LopHoc, GhiDanh, YeuCauHoTro, LichSuXuLyYeuCau,
  HoatDongTriAn, LichSuTriAn...) được sinh mới, nhất quán với lead (khách hàng cũ, lead đã chuyển đổi...).
- Điểm dự đoán (DiemDuDoan) được chấm bằng chính mô hình đã huấn luyện (ml-service/models).

Chạy:  ml-service\\.venv\\Scripts\\python.exe tools\\seed\\generate_seed.py [--den "2026-11-12 14:00"]
"""
import argparse
import json
import math
import random
import sys
import unicodedata
from datetime import date, datetime, timedelta
from pathlib import Path

import joblib
import numpy as np
import pandas as pd

sys.stdout.reconfigure(encoding="utf-8")   # in được tiếng Việt trên console Windows

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "ml-service"))
from app.features import chuan_bi_dac_trung, dac_trung_lien_lac  # noqa: E402

EXCEL = ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx"
MODEL_DIR = ROOT / "ml-service" / "models"
OUT = ROOT / "src" / "TIW.Crm.Web" / "SeedData"
SNAPSHOT = datetime(2026, 11, 3, 6, 0)   # thời điểm trích xuất file Excel
_ap = argparse.ArgumentParser()
_ap.add_argument("--den", help="mô phỏng hoạt động đến thời điểm này (mặc định: bây giờ)")
_args = _ap.parse_args()
END = datetime.fromisoformat(_args.den) if _args.den else datetime.now().replace(second=0, microsecond=0)
END = max(END, SNAPSHOT)
THOI_LUONG_KHOA = 84            # ngày (12 tuần) - thời lượng mô phỏng một khóa học
rng = random.Random(2026)
np.random.seed(2026)
# luồng ngẫu nhiên riêng cho các thuộc tính bổ sung (khóa/lớp dự kiến của lead, band học viên, lớp sắp khai giảng, thông báo)
# để không làm lệch luồng chính đã dùng sinh lead/lịch sử chăm sóc
rng2 = random.Random(52026)

# ------------------------------------------------------------------ tiện ích
HO = [("Nguyễn", 38), ("Trần", 11), ("Lê", 9), ("Phạm", 7), ("Hoàng", 5), ("Phan", 4), ("Vũ", 4), ("Đặng", 3),
      ("Bùi", 3), ("Đỗ", 3), ("Ngô", 2), ("Dương", 2), ("Hồ", 2), ("Đinh", 2), ("Đào", 2), ("Lý", 1), ("Trịnh", 1),
      ("Mai", 1), ("Tạ", 1), ("Lương", 1)]
DEM_NAM = ["Văn", "Đức", "Minh", "Quang", "Hoàng", "Anh", "Tuấn", "Thành", "Gia", "Hữu", "Mạnh", "Trung", "Bảo",
           "Đăng", "Quốc", "Hải", "Ngọc", "Xuân", "Duy", "Khánh"]
DEM_NU = ["Thị", "Thu", "Ngọc", "Thanh", "Minh", "Phương", "Hồng", "Bảo", "Khánh", "Mai", "Hà", "Diệu", "Quỳnh",
          "Thảo", "Lan", "Kim", "Hải", "Tuệ", "Thùy", "Gia"]
TEN_NAM = ["Anh", "Bảo", "Bình", "Cường", "Dũng", "Đạt", "Đức", "Hải", "Hiếu", "Hoàng", "Huy", "Hùng", "Khang",
           "Khánh", "Kiên", "Long", "Lâm", "Minh", "Nam", "Nghĩa", "Phong", "Phúc", "Quân", "Quang", "Sơn", "Thắng",
           "Thành", "Trung", "Tuấn", "Tùng", "Việt", "Vinh", "Duy", "Hưng", "Tiến", "Toàn", "An", "Nhật", "Đăng", "Kiệt"]
TEN_NU = ["Anh", "Chi", "Diệp", "Dung", "Giang", "Hà", "Hân", "Hằng", "Hiền", "Hoa", "Hương", "Huyền", "Lan", "Linh",
          "Ly", "Mai", "My", "Nga", "Ngân", "Ngọc", "Nhung", "Oanh", "Phương", "Quỳnh", "Thảo", "Thư", "Trang", "Trâm",
          "Uyên", "Vân", "Vy", "Yến", "Nhi", "Châu", "Khuê", "Tâm", "Thùy", "Hạnh", "Loan", "An"]
DAU_SO = ["090", "091", "093", "094", "096", "097", "098", "086", "088", "089", "032", "033", "034", "035", "036",
          "037", "038", "039", "070", "076", "077", "078", "079", "081", "082", "083", "084", "085", "056", "058"]
DUONG_CS01 = [("Nguyễn Văn Cừ", "Long Biên"), ("Ngọc Lâm", "Long Biên"), ("Ngọc Thụy", "Long Biên"), ("Bồ Đề", "Long Biên"),
         ("Nguyễn Sơn", "Long Biên"), ("Gia Thụy", "Long Biên"), ("Ái Mộ", "Long Biên"), ("Đức Giang", "Long Biên"),
         ("Ngô Gia Tự", "Long Biên"), ("Hoàng Như Tiếp", "Long Biên"), ("Thạch Bàn", "Long Biên"), ("Sài Đồng", "Long Biên"),
         ("Cổ Linh", "Long Biên"), ("Ỷ Lan", "Gia Lâm"), ("Trâu Quỳ", "Gia Lâm"), ("Ngô Xuân Quảng", "Gia Lâm"),
         ("Hàng Bài", "Hoàn Kiếm"), ("Trần Hưng Đạo", "Hoàn Kiếm"), ("Bạch Mai", "Hai Bà Trưng"), ("Minh Khai", "Hai Bà Trưng"),
         ("Cao Lỗ", "Đông Anh"), ("Đội Cấn", "Ba Đình"), ("Kim Mã", "Ba Đình")]
DUONG_CS02 = [("Trần Khát Chân", "Hai Bà Trưng"), ("Lò Đúc", "Hai Bà Trưng"), ("Bạch Mai", "Hai Bà Trưng"), ("Minh Khai", "Hai Bà Trưng"),
              ("Thanh Nhàn", "Hai Bà Trưng"), ("Kim Ngưu", "Hai Bà Trưng"), ("Phố Huế", "Hai Bà Trưng"), ("Đại La", "Hai Bà Trưng"),
              ("Lê Thanh Nghị", "Hai Bà Trưng"), ("Trương Định", "Hoàng Mai"), ("Giải Phóng", "Hoàng Mai"), ("Tân Mai", "Hoàng Mai"),
              ("Kim Đồng", "Hoàng Mai"), ("Tôn Đức Thắng", "Đống Đa"), ("Xã Đàn", "Đống Đa"), ("Hàng Bài", "Hoàn Kiếm"),
              ("Trần Hưng Đạo", "Hoàn Kiếm"), ("Nguyễn Khoái", "Hai Bà Trưng")]
DUONG_CS03 = [("Xuân Đỉnh", "Bắc Từ Liêm"), ("Phạm Văn Đồng", "Bắc Từ Liêm"), ("Tân Xuân", "Bắc Từ Liêm"), ("Cổ Nhuế", "Bắc Từ Liêm"),
              ("Đông Ngạc", "Bắc Từ Liêm"), ("Hoàng Tăng Bí", "Bắc Từ Liêm"), ("Đức Thắng", "Bắc Từ Liêm"), ("Võ Chí Công", "Tây Hồ"),
              ("Nguyễn Hoàng Tôn", "Tây Hồ"), ("Lạc Long Quân", "Tây Hồ"), ("Xuân La", "Tây Hồ"), ("Hoàng Quốc Việt", "Cầu Giấy"),
              ("Trần Cung", "Cầu Giấy"), ("Nguyễn Văn Huyên", "Cầu Giấy")]
# (danh sách đường, quận chính của cơ sở - được chọn nhiều hơn)
DUONG = {"CS01": (DUONG_CS01, "Long Biên"), "CS02": (DUONG_CS02, "Hai Bà Trưng"), "CS03": (DUONG_CS03, "Bắc Từ Liêm")}
used_phones, used_cccd = set(), set()


def chon_trong_so(ds):
    tong = sum(w for _, w in ds)
    x = rng.uniform(0, tong)
    for v, w in ds:
        x -= w
        if x <= 0:
            return v
    return ds[-1][0]


def ho():
    return chon_trong_so(HO)


def ten_nguoi(gioi_tinh, ho_=None):
    h = ho_ or ho()
    if gioi_tinh == "Nam":
        return f"{h} {rng.choice(DEM_NAM)} {rng.choice(TEN_NAM)}"
    return f"{h} {rng.choice(DEM_NU)} {rng.choice(TEN_NU)}"


def gioi_tinh():
    return rng.choice(["Nam", "Nữ"])


def sdt():
    while True:
        s = rng.choice(DAU_SO) + "".join(rng.choice("0123456789") for _ in range(7))
        if s not in used_phones:
            used_phones.add(s)
            return s


def cccd(gt, nam_sinh):
    the_ky = 0 if nam_sinh < 2000 else 2
    ma_gt = the_ky + (0 if gt == "Nam" else 1)
    while True:
        s = rng.choice(["001"] * 6 + ["034", "036", "030", "022", "027", "033", "038", "040", "035"]) + str(ma_gt) \
            + f"{nam_sinh % 100:02d}" + "".join(rng.choice("0123456789") for _ in range(6))
        if s not in used_cccd:
            used_cccd.add(s)
            return s


def dia_chi(cs="CS01"):
    ds, quan_chinh = DUONG.get(cs, DUONG["CS01"])
    duong = chon_trong_so([(d, 6 if q == quan_chinh else 2) for d, q in ds])
    quan = dict(ds)[duong]
    if rng.random() < 0.5:
        return f"Số {rng.randint(1, 120)} ngõ {rng.randint(2, 280)} {duong}, {quan}, Hà Nội"
    return f"Số {rng.randint(1, 300)} {duong}, {quan}, Hà Nội"


def khong_dau(s):
    s = s.replace("Đ", "D").replace("đ", "d")
    return "".join(c for c in unicodedata.normalize("NFD", s) if unicodedata.category(c) != "Mn")


def email_tu_ten(ten):
    parts = khong_dau(ten).lower().split()
    return f"{parts[-1]}.{''.join(p[0] for p in parts[:-1])}{rng.randint(1, 999)}@example.com"


def dt(x):
    if x is None or (isinstance(x, float) and math.isnan(x)) or pd.isna(x):
        return None
    return pd.Timestamp(x).to_pydatetime().strftime("%Y-%m-%dT%H:%M:%S")


def d_only(x):
    if x is None or pd.isna(x):
        return None
    return pd.Timestamp(x).strftime("%Y-%m-%dT00:00:00")


def tuoi(ngay_sinh, tai):
    return math.floor((tai - ngay_sinh).days / 365.25)


def ngay_sinh_theo_doi_tuong(doi_tuong, tai):
    lo, hi = {"Học sinh": (13, 17), "Sinh viên": (18, 22), "Người đi làm": (23, 36)}[doi_tuong]
    t = rng.randint(lo, hi)
    return datetime(tai.year - t, rng.randint(1, 12), rng.randint(1, 28)) - timedelta(days=rng.randint(0, 200))


def num(x):
    return None if x is None or pd.isna(x) else (int(x) if float(x).is_integer() else float(x))


# ------------------------------------------------------------------ danh mục cố định
VAI_TRO = [{"MaVaiTro": "BGD", "TenVaiTro": "Ban Giám đốc"}, {"MaVaiTro": "QLCS", "TenVaiTro": "Quản lý cơ sở"},
           {"MaVaiTro": "TVV", "TenVaiTro": "Tư vấn viên"},
           {"MaVaiTro": "CSKH", "TenVaiTro": "Nhân viên CSKH & quản lý lớp học"}]
CO_SO = [{"MaCoSo": "CS00", "TenCoSo": "Văn phòng Trung tâm (HQ)", "DiaChi": "Số 55A Võ Văn Dũng, P. Ô Chợ Dừa, Q. Đống Đa, Hà Nội"},
         {"MaCoSo": "CS01", "TenCoSo": "The IELTS Workshop Nguyễn Văn Cừ", "DiaChi": "414 Nguyễn Văn Cừ, Bồ Đề, Hà Nội"},
         {"MaCoSo": "CS02", "TenCoSo": "The IELTS Workshop Trần Khát Chân", "DiaChi": "Tầng 5, 434 Trần Khát Chân, Hai Bà Trưng, Hà Nội"},
         {"MaCoSo": "CS03", "TenCoSo": "The IELTS Workshop Ngoại Giao Đoàn",
          "DiaChi": "LK-C12A Embassy Garden, Khu Ngoại Giao Đoàn, Xuân Đỉnh, Hà Nội"}]
CO_SO_KD = ["CS01", "CS02", "CS03"]   # cơ sở kinh doanh (CS00 là văn phòng trung tâm)
NGUON_LEAD = ["Website", "Fanpage", "Ads", "Giới thiệu", "Walk-in"]
NGUOI_DUNG_DEF = [  # (Ma, HoTen, GioiTinh, TaiKhoan, VaiTro, CoSo)
    ("ND001", "Lương Thị Hồng Vân", "Nữ", "hongvan", "QLCS", "CS01"),
    ("ND002", "Nguyễn Thu Hà", "Nữ", "thuha", "TVV", "CS01"),
    ("ND003", "Lê Quang Vinh", "Nam", "quangvinh", "TVV", "CS01"),
    ("ND004", "Phạm Hồng Nhung", "Nữ", "hongnhung", "TVV", "CS01"),
    ("ND005", "Vũ Đức Thắng", "Nam", "ducthang", "TVV", "CS01"),
    ("ND006", "Đỗ Minh Anh", "Nữ", "minhanh", "TVV", "CS01"),
    ("ND007", "Trần Minh Khoa", "Nam", "minhkhoa", "CSKH", "CS01"),
    ("ND008", "Đặng Mai Linh", "Nữ", "mailinh", "CSKH", "CS01"),
    ("ND009", "Ngô Quốc Bảo", "Nam", "quocbao", "BGD", "CS00"),
    ("ND010", "Hoàng Thị Thanh Hương", "Nữ", "thanhhuong", "QLCS", "CS02"),
    ("ND011", "Bùi Ngọc Ánh", "Nữ", "ngocanh", "TVV", "CS02"),
    ("ND012", "Nguyễn Đức Trung", "Nam", "ductrung", "TVV", "CS02"),
    ("ND013", "Phan Thu Trang", "Nữ", "thutrang", "TVV", "CS02"),
    ("ND014", "Lê Hoàng Nam", "Nam", "hoangnam", "TVV", "CS02"),
    ("ND015", "Đinh Phương Thảo", "Nữ", "phuongthao", "TVV", "CS02"),
    ("ND016", "Trịnh Minh Tuấn", "Nam", "minhtuan", "TVV", "CS02"),
    ("ND017", "Vũ Khánh Linh", "Nữ", "khanhlinh", "TVV", "CS02"),
    ("ND018", "Đào Thị Ngọc Mai", "Nữ", "ngocmai", "CSKH", "CS02"),
    ("ND019", "Ngô Thành Long", "Nam", "thanhlong", "CSKH", "CS02"),
    ("ND020", "Lý Bảo Ngọc", "Nữ", "baongoc", "CSKH", "CS02"),
    ("ND021", "Trần Văn Hải", "Nam", "vanhai", "QLCS", "CS03"),
    ("ND022", "Phạm Thùy Dung", "Nữ", "thuydung", "TVV", "CS03"),
    ("ND023", "Đặng Quốc Huy", "Nam", "quochuy", "TVV", "CS03"),
    ("ND024", "Mai Thanh Tâm", "Nữ", "thanhtam", "TVV", "CS03"),
    ("ND025", "Dương Hải Yến", "Nữ", "haiyen", "CSKH", "CS03"),
    ("ND026", "Tạ Minh Hiếu", "Nam", "minhhieu", "CSKH", "CS03"),
]
CSKH = {cs: [m for m, _, _, _, vt, c in NGUOI_DUNG_DEF if vt == "CSKH" and c == cs] for cs in CO_SO_KD}
TVV_CS = {cs: [m for m, _, _, _, vt, c in NGUOI_DUNG_DEF if vt == "TVV" and c == cs] for cs in CO_SO_KD}
CS_CUA_ND = {m: c for m, _, _, _, _, c in NGUOI_DUNG_DEF}
KHOA_HOC = [  # (Ma, Ten, DonGia, cấp độ)
    ("KHOA01", "IELTS Foundation - mục tiêu 5.0", 6900000, 1),
    ("KHOA02", "IELTS Pre-Intermediate - mục tiêu 5.5", 7900000, 2),
    ("KHOA03", "IELTS Intermediate - mục tiêu 6.0-6.5", 8900000, 3),
    ("KHOA04", "IELTS Upper-Intermediate - mục tiêu 7.0", 9900000, 4),
    ("KHOA05", "IELTS Advanced - mục tiêu 7.5+", 11900000, 5),
    ("KHOA06", "IELTS Writing & Speaking chuyên sâu", 5900000, 6),
    ("KHOA07", "IELTS Online Live - mục tiêu 6.5", 6500000, 3),
]
GIA = {m: g for m, _, g, _ in KHOA_HOC}
CAP_DO = {m: c for m, _, _, c in KHOA_HOC}
LICH = [("T2-T4-T6", "18:00-20:00"), ("T3-T5-T7", "18:00-20:00"), ("T2-T4-T6", "19:30-21:30"),
        ("T3-T5-T7", "19:30-21:30"), ("T7-CN", "08:30-11:30"), ("T7-CN", "14:00-17:00"), ("T3-T5", "14:00-16:00")]
HOAT_DONG = [
    ("HD01", "Quà sinh nhật", "Hạng Thường trở lên; Sinh nhật học viên", "Tặng quà và thiệp chúc mừng nhân dịp sinh nhật học viên."),
    ("HD02", "Thư cảm ơn", "Hạng Thường trở lên; Hoàn thành khóa học", "Gửi thư cảm ơn khi học viên hoàn thành một khóa học."),
    ("HD03", "Giảm giá khóa tiếp theo", "Hạng Thân thiết trở lên; Hoàn thành khóa học", "Ưu đãi 5-10% học phí khi đăng ký khóa tiếp theo."),
    ("HD04", "Quà tri ân định kỳ", "Hạng VIP trở lên; Định kỳ 90 ngày", "Quà tặng định kỳ cho khách hàng VIP (sách luyện thi, voucher)."),
    ("HD05", "Thăm hỏi khách hàng thân thiết", "Hạng Thân thiết trở lên; Định kỳ 90 ngày", "Gọi điện thăm hỏi, ghi nhận góp ý về chất lượng dịch vụ."),
]


def hang(so_khoa):
    return "VIP" if so_khoa >= 3 else ("Thân thiết" if so_khoa == 2 else "Thường")


def khoa_theo_muc_tieu(muc_tieu, band, r=None):
    r = r or rng
    m = muc_tieu if muc_tieu is not None and not pd.isna(muc_tieu) else (band + 1 if band is not None and not pd.isna(band) else 6.0)
    if r.random() < 0.08:
        return "KHOA06"
    if m <= 5.0:
        return "KHOA01"
    if m <= 5.5:
        return "KHOA02"
    if m <= 6.5:
        return "KHOA07" if r.random() < 0.15 else "KHOA03"
    if m <= 7.0:
        return "KHOA04"
    return "KHOA05"


def khoa_tiep_theo(ma):
    nxt = {"KHOA01": "KHOA02", "KHOA02": "KHOA03", "KHOA03": "KHOA04", "KHOA07": "KHOA04", "KHOA04": "KHOA05",
           "KHOA05": "KHOA06", "KHOA06": "KHOA04"}
    return nxt[ma]


# ------------------------------------------------------------------ lớp học (tạo động theo nhu cầu ghi danh)
lop_hoc, si_so = [], {}


# Lịch khai giảng theo khóa (ngày giữa hai đợt): khóa phổ biến mở lớp dày hơn; mỗi cơ sở lệch lịch nhau một tuần để ngày
# khai giảng trải đều, lúc nào cũng có lớp sắp khai giảng gần ngày đăng ký.
CHU_KY = {"KHOA03": 14, "KHOA02": 21, "KHOA04": 21, "KHOA01": 28, "KHOA05": 28, "KHOA06": 28, "KHOA07": 28}
THOI_LUONG = {"KHOA06": 56, "KHOA07": 70}     # số ngày của một khóa (mặc định 84 ngày = 12 tuần)
CUA_SO_XEP_LOP = 42                           # học viên chấp nhận chờ khai giảng tối đa ~6 tuần
GOC_LICH = datetime(2023, 7, 3)   # thứ Hai
rng_lop = random.Random(91226)                # luồng ngẫu nhiên riêng cho lớp học


def thoi_luong(ma_khoa):
    return THOI_LUONG.get(ma_khoa, THOI_LUONG_KHOA)


def ngay_khai_giang_sau(ma_khoa, ngay, cs="CS01"):
    ck = CHU_KY[ma_khoa]
    lech = (list(CHU_KY).index(ma_khoa) * 7 + CO_SO_KD.index(cs) * 7) % ck
    n = math.floor(((ngay - GOC_LICH).days - lech) / ck) + 1
    return GOC_LICH + timedelta(days=lech + n * ck)


def si_so_toi_da(ma_khoa):
    return rng_lop.choice([10, 12, 14, 16] if ma_khoa in ("KHOA05", "KHOA06") else [12, 15, 16, 18, 20])


def lop_cho(ma_khoa, ngay_dk, cs):
    """Xếp lớp cho lượt đăng ký: các đợt khai giảng từ 3 ngày sau ngày đăng ký trong khoảng chờ cho phép; ưu tiên lớp đã có
    học viên và còn chỗ (lớp đông hơn trước), chưa có thì mở lớp ở đợt gần nhất."""
    bd = ngay_khai_giang_sau(ma_khoa, ngay_dk + timedelta(days=2), cs)
    dot = []
    while not dot or (bd - ngay_dk).days <= CUA_SO_XEP_LOP:
        dot.append(bd)
        bd = ngay_khai_giang_sau(ma_khoa, bd, cs)
    ung = [l for l in lop_hoc if l["MaKhoaHoc"] == ma_khoa and l["MaCoSo"] == cs and l["_bd"] in dot
           and 0 < si_so[l["MaLopHoc"]] < l["SiSoToiDa"]]
    if ung:
        return max(ung, key=lambda l: (si_so[l["MaLopHoc"]], -l["_bd"].toordinal()))
    trong = [l for l in lop_hoc if l["MaKhoaHoc"] == ma_khoa and l["MaCoSo"] == cs and l["_bd"] == dot[0] and si_so[l["MaLopHoc"]] < l["SiSoToiDa"]]
    return trong[0] if trong else tao_lop(ma_khoa, dot[0], cs)


def tao_lop(ma_khoa, bd, cs, toi_da=None):
    """Mở lớp cho một đợt khai giảng, tránh trùng lịch học với lớp cùng khóa, cùng đợt tại cơ sở."""
    da_dung = {(l["NgayTrongTuan"], l["CaHoc"]) for l in lop_hoc if l["MaKhoaHoc"] == ma_khoa and l["_bd"] == bd and l["MaCoSo"] == cs}
    ngay, ca = rng_lop.choice([x for x in LICH if x not in da_dung] or LICH)
    ma = f"LH{len(lop_hoc) + 1:04d}"
    kt = bd + timedelta(days=thoi_luong(ma_khoa))
    l = {"MaLopHoc": ma, "CaHoc": ca, "NgayTrongTuan": ngay, "NgayBatDau": bd.strftime("%Y-%m-%dT00:00:00"),
         "NgayKetThucDuKien": kt.strftime("%Y-%m-%dT00:00:00"), "SiSoToiDa": toi_da or si_so_toi_da(ma_khoa),
         "MaKhoaHoc": ma_khoa, "MaCoSo": cs, "_bd": bd, "_kt": kt}
    lop_hoc.append(l)
    si_so[ma] = 0
    return l


# ------------------------------------------------------------------ đọc Excel
xl = pd.read_excel(EXCEL, sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
lead_x, ct_x, ls_x = xl["Lead"], xl["ChiTietLead"], xl["LichSuChamSoc"]
ct_x = ct_x.set_index("MaLead")
ma_lead = lambda i: f"LD{int(i):05d}"
ma_nd = lambda i: f"ND{int(i):03d}"

# ------------------------------------------------------------------ khách hàng cũ (trước 2026, nhập từ dữ liệu cũ)
# dải mã khách hàng cũ theo cơ sở (khớp cột MaKhachHang của file Excel) và khoảng ngày đăng ký lần đầu
KH_CU = [("CS01", 1, 900, datetime(2023, 7, 1), 880), ("CS02", 901, 2100, datetime(2023, 7, 1), 880),
         ("CS03", 2101, 2650, datetime(2024, 3, 1), 640)]
N_KH_CU = KH_CU[-1][2]


def cs_kh_cu(k):
    return next(cs for cs, a, b, *_ in KH_CU if a <= k <= b)


def kh_cu_ngau_nhien(cs):
    a, b = next((a, b) for c, a, b, *_ in KH_CU if c == cs)
    return f"KH{rng.randint(a, b):05d}"
ref = lead_x.dropna(subset=["MaKhachHang"]).sort_values("NgayTao")
ref_theo_kh = {}
for _, r in ref.iterrows():
    ref_theo_kh.setdefault(int(r["MaKhachHang"]), []).append(r)

khach_hang, hoc_vien, ghi_danh = {}, {}, []
hv_cua_kh = {}


def tao_hoc_vien(ma_kh, ho_ten, gt, ngay_sinh, ma_lead_goc=None, cs=None):
    ma = f"HV{len(hoc_vien) + 1:05d}"
    hoc_vien[ma] = {"MaHocVien": ma, "HoTen": ho_ten, "GioiTinh": gt, "NgaySinh": ngay_sinh.strftime("%Y-%m-%dT00:00:00"),
                    "MaKhachHang": ma_kh, "MaCoSo": cs or khach_hang[ma_kh]["_cs"], "MaLopHoc": None, "SoKhoaDaHoc": 0, "TrangThai": "Đang học",
                    "MaLead": ma_lead_goc, "BandDiemHienTai": None, "_ns": ngay_sinh}
    hv_cua_kh.setdefault(ma_kh, []).append(ma)
    return ma


def ghi_danh_moi(ma_hv, ma_khoa, ngay_dk, chuyen_doi=False):
    l = lop_cho(ma_khoa, ngay_dk, hoc_vien[ma_hv]["MaCoSo"])
    if chuyen_doi:
        # chuyển đổi trên ứng dụng: ghi danh ngay lúc chuyển đổi, chỉ khi đã thanh toán toàn bộ học phí
        # (vẫn rút một số ngẫu nhiên như phiên bản trước để giữ nguyên chuỗi dữ liệu sinh ra)
        ngay = ngay_dk
        con = (END - l["_bd"]).days
        if con > 30:
            rng.random()
        else:
            chon_trong_so([("Đã thanh toán", 100)])
        tt = "Đã thanh toán"
        return ghi_danh_vao_lop(ma_hv, l, ngay, tt, ma_khoa)
    ngay = min(ngay_dk + timedelta(days=rng.choice([0, 0, 0, 1, 2])), END)
    if ngay.date() >= l["_bd"].date():
        ngay = l["_bd"] - timedelta(days=1)
    con = (END - l["_bd"]).days
    if con > 30:
        rng.random()
        tt = "Đã thanh toán"
    else:
        rng.random()                   # giữ luồng ngẫu nhiên; ghi danh luôn thu đủ học phí
        tt = "Đã thanh toán"
    return ghi_danh_vao_lop(ma_hv, l, ngay, tt, ma_khoa)


def ghi_danh_vao_lop(ma_hv, l, ngay, tt, ma_khoa):
    assert si_so[l["MaLopHoc"]] < l["SiSoToiDa"], "Lớp đã đủ sĩ số"
    si_so[l["MaLopHoc"]] += 1
    ma = f"GD{len(ghi_danh) + 1:05d}"
    ghi_danh.append({"MaGhiDanh": ma, "NgayDangKy": ngay.strftime("%Y-%m-%dT00:00:00"), "TrangThaiThanhToan": tt,
                     "MaHocVien": ma_hv, "MaLopHoc": l["MaLopHoc"], "_bd": l["_bd"], "_kt": l["_kt"], "_khoa": ma_khoa})
    hv = hoc_vien[ma_hv]
    hv["MaLopHoc"] = l["MaLopHoc"]
    hv["SoKhoaDaHoc"] += 1
    kh = khach_hang[hv["MaKhachHang"]]
    kh["SoKhoaHocDaDK"] += 1
    kh["HangThanhVien"] = hang(kh["SoKhoaHocDaDK"])
    return ma


lead_dob = {int(r["MaLead"]): (None if pd.isna(r["NgaySinh"]) else pd.Timestamp(r["NgaySinh"]).to_pydatetime())
            for _, r in lead_x.iterrows()}

for k in range(1, N_KH_CU + 1):
    leads_ref = ref_theo_kh.get(k, [])
    cs_kh, _, _, tu_ngay, so_ngay = next(x for x in KH_CU if x[1] <= k <= x[2])
    ngay_dau = tu_ngay + timedelta(days=rng.randint(0, so_ngay))   # CS01, CS02: 07/2023 - 11/2025; CS03: 03/2024 - 12/2025
    if leads_ref:
        r0 = leads_ref[0]
        dob = lead_dob[int(r0["MaLead"])] or ngay_sinh_theo_doi_tuong(ct_x.loc[int(r0["MaLead"]), "DoiTuong"], r0["NgayTao"])
        la_tre = tuoi(dob, ngay_dau) < 18
    else:
        la_tre = rng.random() < 0.45
        dob = datetime(rng.randint(2007, 2012), rng.randint(1, 12), rng.randint(1, 28)) if la_tre \
            else datetime(rng.randint(1988, 2005), rng.randint(1, 12), rng.randint(1, 28))
        if la_tre and tuoi(dob, ngay_dau) >= 18:
            la_tre = False
    gt_hv = gioi_tinh()
    ho_gd = ho()
    ten_hv = ten_nguoi(gt_hv, ho_gd)
    if la_tre:
        gt_kh = "Nữ" if rng.random() < 0.55 else "Nam"
        ten_kh = ten_nguoi(gt_kh, None if gt_kh == "Nữ" else ho_gd)
        quan_he = "Mẹ" if gt_kh == "Nữ" else "Cha"
        nam_sinh_kh = dob.year - rng.randint(26, 36)
    else:
        gt_kh, ten_kh, quan_he, nam_sinh_kh = gt_hv, ten_hv, "Bản thân", dob.year
    ma_kh = f"KH{k:05d}"
    khach_hang[ma_kh] = {"MaKhachHang": ma_kh, "HoTen": ten_kh, "GioiTinh": gt_kh, "SDT": sdt(),
                         "CCCD": cccd(gt_kh, nam_sinh_kh), "QuanHeVoiHocVien": quan_he, "MaLead": None,
                         "NgayDangKyLanDau": ngay_dau.strftime("%Y-%m-%dT00:00:00"), "SoKhoaHocDaDK": 0,
                         "HangThanhVien": "Thường", "DiaChi": dia_chi(cs_kh), "_tre": la_tre, "_ho": ho_gd, "_cs": cs_kh}
    ma_hv = tao_hoc_vien(ma_kh, ten_hv, gt_hv, dob)
    hoc_vien[ma_hv]["_lead_dob"] = dob
    if la_tre and rng.random() < 0.10:          # anh/chị em ruột cùng học
        gt2 = gioi_tinh()
        dob2 = dob - timedelta(days=rng.randint(400, 1500))
        tao_hoc_vien(ma_kh, ten_nguoi(gt2, ho_gd), gt2, dob2)
    for hv in hv_cua_kh[ma_kh]:
        so_khoa = chon_trong_so([(1, 70), (2, 22), (3, 6), (4, 2)])
        ngay, khoa = ngay_dau, khoa_theo_muc_tieu(rng.choice([5.0, 5.5, 6.0, 6.5, 6.5, 7.0]), None)
        for i in range(so_khoa):
            if ngay >= datetime(2025, 12, 15):
                break
            ghi_danh_moi(hv, khoa, ngay)
            ngay = ngay + timedelta(days=thoi_luong(khoa) + rng.randint(7, 120))
            khoa = khoa_tiep_theo(khoa)

# ------------------------------------------------------------------ lead: bổ sung thông tin định danh
leads, chi_tiet = [], []
lead_info = {}


def dinh_danh(ma_kh, dob, tre):
    """Họ tên / SĐT người liên hệ và học viên dự kiến của một lead (phụ huynh liên hệ nếu học viên dưới 18)."""
    if ma_kh:
        kh = khach_hang[ma_kh]
        ho_ten, gt = kh["HoTen"], kh["GioiTinh"]
        so = sdt() if kh.get("_sdt_lead") else kh["SDT"]   # lead thứ hai của cùng khách hàng dùng số khác (SĐT lead là duy nhất)
        kh["_sdt_lead"] = True
        if kh["_tre"]:
            con = [hoc_vien[h] for h in hv_cua_kh[ma_kh]]
            same = next((h for h in con if dob and h["_ns"].date() == dob.date()), None)
            if same:
                ten_hv, gt_hv = same["HoTen"], same["GioiTinh"]
            else:
                gt_hv = gioi_tinh()
                ten_hv = ten_nguoi(gt_hv, kh["_ho"])
        else:
            ten_hv, gt_hv = ho_ten, gt
    elif tre:
        ho_gd = ho()
        gt_hv = gioi_tinh()
        ten_hv = ten_nguoi(gt_hv, ho_gd)
        gt = "Nữ" if rng.random() < 0.6 else "Nam"
        ho_ten = ten_nguoi(gt, None if gt == "Nữ" else ho_gd)
        so = sdt()
    else:
        gt = gioi_tinh()
        ho_ten = ten_nguoi(gt)
        ten_hv, gt_hv = ho_ten, gt
        so = sdt()
    return ho_ten, gt, ten_hv, gt_hv, so


for _, r in lead_x.iterrows():
    i = int(r["MaLead"])
    c = ct_x.loc[i]
    ngay_tao = pd.Timestamp(r["NgayTao"]).to_pydatetime()
    dob = lead_dob[i]
    tre = (tuoi(dob, ngay_tao) < 18) if dob else c["DoiTuong"] == "Học sinh"
    ma_kh = None if pd.isna(r["MaKhachHang"]) else f"KH{int(r['MaKhachHang']):05d}"
    ho_ten, gt, ten_hv, gt_hv, so = dinh_danh(ma_kh, dob, tre)
    lead_info[i] = {"ho_ten": ho_ten, "gt": gt, "ten_hv": ten_hv, "gt_hv": gt_hv, "sdt": so, "tre": tre, "ma_kh": ma_kh}
    han = None if pd.isna(r["ThoiHanThi"]) else pd.Timestamp(r["ThoiHanThi"]).to_pydatetime()
    leads.append({"MaLead": ma_lead(i), "HoTen": ho_ten, "GioiTinh": gt, "SDT": so,
                  "HoTenHocVien": ten_hv, "NgaySinhHocVien": d_only(r["NgaySinh"]), "ThoiHanThi": d_only(r["ThoiHanThi"]),
                  "DiemDuDoan": None, "NgayDuDoan": None, "PhienBanModel": None,
                  "TrangThai": r["TrangThaiPipeline"], "MaNguoiDung": ma_nd(r["MaNguoiDung"]), "MaCoSo": f"CS{int(r['MaCoSo']):02d}",
                  "MaKhachHang": ma_kh, "NgayTao": dt(r["NgayTao"]), "_ns": dob, "_tao": ngay_tao, "_han": han, "_excel": True})
    chi_tiet.append({"MaLead": ma_lead(i), "NguonLead": c["NguonLead"],
                     "KenhTiepCan": None if pd.isna(c["KenhTiepCan"]) else c["KenhTiepCan"],
                     "DaTungLaKhachHang": bool(c["DaTungLaKhachHang"]), "DaLamTestDauVao": bool(c["DaLamTestDauVao"]),
                     "BandDiemHienTai": num(c["BandDiemHienTai"]), "MucTieuBandDiem": num(c["MucTieuBandDiem"]),
                     "DoiTuong": c["DoiTuong"], "Tuoi": num(c["Tuoi"]), "SoNgayDenHanThi": num(c["SoNgayDenHanThi"]),
                     "SoLanTuongTac": int(c["SoLanTuongTac"]), "SoNgayTuLanTuongTacGanNhat": num(c["SoNgayTuLanTuongTacGanNhat"]),
                     "SoNgayTuKhiTaoLead": int(c["SoNgayTuKhiTaoLead"]), "NgayCapNhat": dt(c["NgayCapNhat"]),
                     "KhachHangQuayLai": c["KhachHangQuayLai"] == "Có",
                     "SoNgayTuLanLienLacDuocGanNhat": int(c["SoNgayTuLanLienLacDuocGanNhat"]),
                     "SoLanKhongNgheMayLienTiep": int(c["SoLanKhongNgheMayLienTiep"])})

# Lead đăng ký lại sau khi rời bỏ (Lead.MaLeadTruoc của file): dùng chung họ tên + SĐT người liên hệ với lead cũ, để ô
# "Khách hàng quay lại" trên CRM khớp quy tắc nhận diện (họ tên + SĐT trùng lead đã kết thúc). Xử lý theo ngày tạo để
# chuỗi đăng ký lại nhiều lần nhận đúng định danh gốc.
da_dung_truoc = set()
for _, r in lead_x[lead_x["MaLeadTruoc"].notna()].sort_values(["NgayTao", "MaLead"]).iterrows():
    i, truoc = int(r["MaLead"]), int(r["MaLeadTruoc"])
    da_dung_truoc.add(truoc)
    goc, moi = lead_info[truoc], lead_info[i]
    moi.update(ho_ten=goc["ho_ten"], gt=goc["gt"], sdt=goc["sdt"])
    if goc["tre"] == moi["tre"]:
        moi.update(ten_hv=goc["ten_hv"], gt_hv=goc["gt_hv"])
    elif not moi["tre"]:
        moi.update(ten_hv=goc["ho_ten"], gt_hv=goc["gt"])
    l = leads[i - 1] if leads[i - 1]["MaLead"] == ma_lead(i) else next(x for x in leads if x["MaLead"] == ma_lead(i))
    l.update(HoTen=moi["ho_ten"], GioiTinh=moi["gt"], SDT=moi["sdt"], HoTenHocVien=moi["ten_hv"])
_DANG = ("Mới", "Đang tư vấn", "Đã hẹn test")
assert len({l["SDT"] for l in leads if l["TrangThai"] in _DANG}) == sum(l["TrangThai"] in _DANG for l in leads), \
    "SĐT lead đang xử lý phải duy nhất"

# ------------------------------------------------------------------ mô hình đã huấn luyện (chấm điểm + mô phỏng)
model = joblib.load(MODEL_DIR / "mo_hinh_chuyen_doi.joblib")
if hasattr(model.steps[-1][1], "n_jobs"):
    model.steps[-1][1].n_jobs = 1          # chấm từng lead trong mô phỏng: chạy tuần tự nhanh hơn song song
cfg = json.loads((MODEL_DIR / "cau_hinh_mo_hinh.json").read_text(encoding="utf-8"))
FEAT_RAW, FEAT_FINAL = cfg["dac_trung_dau_vao_api"], cfg["dac_trung_dua_vao_mo_hinh"]
ISO = "%Y-%m-%dT%H:%M:%S"
TT_DANG = ("Mới", "Đang tư vấn", "Đã hẹn test")


def cham_diem(rows):
    df = pd.DataFrame([{k: r[k] for k in FEAT_RAW} for r in rows])
    return model.predict_proba(chuan_bi_dac_trung(df)[FEAT_FINAL])[:, 1]


# kiểm tra: điểm tính từ bản ghi đã chuyển đổi khớp điểm tính trực tiếp từ file Excel
p_excel = model.predict_proba(chuan_bi_dac_trung(ct_x.reset_index())[FEAT_FINAL])[:, 1]
assert np.allclose(cham_diem(chi_tiet), p_excel), "Đặc trưng ChiTietLead lệch so với file Excel"

lich_su = [{"MaLichSuChamSoc": f"LS{int(r.MaLichSu):07d}", "MaLead": ma_lead(r.MaLead), "MaNguoiDung": ma_nd(r.MaNguoiDung),
            "NgayTuongTac": dt(r.NgayTuongTac), "HinhThuc": r.HinhThuc, "NoiDung": r.NoiDung, "KetQua": r.KetQua}
           for r in ls_x.itertuples()]
so_ls = int(ls_x["MaLichSu"].max())
tt_theo_lead = {}
for r in ls_x.sort_values(["MaLead", "NgayTuongTac", "MaLichSu"]).itertuples():
    tt_theo_lead.setdefault(ma_lead(r.MaLead), []).append((pd.Timestamp(r.NgayTuongTac).to_pydatetime(), r.KetQua))
idx_lead = {l["MaLead"]: (l, c) for l, c in zip(leads, chi_tiet)}


def tinh_dac_trung(l, c, obs, chot=False):
    """Cột dẫn xuất của ChiTietLead (Bảng 3.21) - cùng công thức notebook / tầng nghiệp vụ C#.

    chot = True khi lead vừa có kết quả: hai đặc trưng liên lạc không tính lần tương tác chốt kết quả."""
    tts = sorted((x for x in tt_theo_lead.get(l["MaLead"], []) if x[0] <= obs), key=lambda x: x[0])
    c["DaTungLaKhachHang"] = l["MaKhachHang"] is not None
    c["KhachHangQuayLai"] = bool(c.get("KhachHangQuayLai")) or l["MaKhachHang"] is not None
    ngay_ll, lien_tiep = dac_trung_lien_lac(tts, obs, l["_tao"], chot=chot)
    c["SoNgayTuLanLienLacDuocGanNhat"], c["SoLanKhongNgheMayLienTiep"] = int(ngay_ll), int(lien_tiep)
    c["Tuoi"] = None if l["_ns"] is None else math.floor((obs - l["_ns"]).days / 365.25)
    c["SoNgayDenHanThi"] = None if l["_han"] is None else (l["_han"].date() - l["_tao"].date()).days
    c["SoLanTuongTac"] = len(tts)
    c["SoNgayTuLanTuongTacGanNhat"] = None if not tts else (obs.date() - tts[-1][0].date()).days
    c["SoNgayTuKhiTaoLead"] = (obs.date() - l["_tao"].date()).days
    c["NgayCapNhat"] = obs.strftime(ISO)


# kiểm tra: công thức tính lại cho ra đúng giá trị đặc trưng của file Excel (lead đang xử lý, quan sát 03/11 06:00)
for l, c in zip(leads, chi_tiet):
    if l["TrangThai"] in TT_DANG:
        ban_sao = dict(c)
        tinh_dac_trung(l, ban_sao, datetime.fromisoformat(c["NgayCapNhat"]))
        assert all(ban_sao[k] == c[k] for k in ("Tuoi", "SoNgayDenHanThi", "SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead",
                                                "KhachHangQuayLai", "SoNgayTuLanLienLacDuocGanNhat", "SoLanKhongNgheMayLienTiep")), l["MaLead"]
excel_dong = {l["MaLead"]: dict(c) for l, c in zip(leads, chi_tiet) if l["TrangThai"] not in TT_DANG}

# ------------------------------------------------------------------ MÔ PHỎNG VẬN HÀNH từ lúc trích xuất file (03/11 06:00) đến END
CAP = ls_x.groupby(["HinhThuc", "NoiDung", "KetQua"]).size().reset_index(name="n")
KQ_ROI_BO = ["Từ chối vì học phí", "Chọn trung tâm khác", "Chưa có nhu cầu", "Không liên lạc được", "Lịch học không phù hợp"]
POOL = {
    "thuong": CAP[~CAP.KetQua.isin(KQ_ROI_BO + ["Đã đăng ký khóa học", "Đã hẹn test", "Đã làm test đầu vào"])],
    "dau": CAP[CAP.KetQua.isin(["Quan tâm, cần tư vấn thêm", "Hỏi học phí và lịch học", "Không nghe máy", "Cần gọi lại", "Đã gửi thông tin khóa học"])],
    "hen": CAP[CAP.KetQua == "Đã hẹn test"], "test": CAP[CAP.KetQua == "Đã làm test đầu vào"],
    "roibo": CAP[CAP.KetQua.isin(KQ_ROI_BO)], "dangky": CAP[CAP.KetQua == "Đã đăng ký khóa học"],
}


def chon_cap(ten):
    p = POOL[ten]
    r = p.iloc[rng.choices(range(len(p)), weights=p.n.tolist())[0]]
    return r.HinhThuc, r.NoiDung, r.KetQua


def them_tuong_tac(l, gio, ht, nd, kq):
    global so_ls
    so_ls += 1
    lich_su.append({"MaLichSuChamSoc": f"LS{so_ls:07d}", "MaLead": l["MaLead"], "MaNguoiDung": l["MaNguoiDung"],
                    "NgayTuongTac": gio.strftime(ISO), "HinhThuc": ht, "NoiDung": nd, "KetQua": kq})
    tt_theo_lead.setdefault(l["MaLead"], []).append((gio, kq))


mau_ho_so = ct_x.reset_index()
lech_han_thi = [int(v) for v in ct_x.SoNgayDenHanThi.dropna() if 14 <= v <= 540]
so_lead = int(lead_x.MaLead.max())
rng_ql = random.Random(161226)
TI_LE_QUAY_LAI = 0.077          # như tools/seed/them_dac_trung_moi.py


def lead_roi_bo_de_quay_lai(cs, tao):
    """Chọn ngẫu nhiên một lead rời bỏ (không phải khách cũ) của cơ sở cs, chốt trước ngày tạo ít nhất 14 ngày, chưa được dùng."""
    ung_vien = [l for l, c in zip(leads, chi_tiet)
                if l["TrangThai"] == "Rời bỏ" and l["MaKhachHang"] is None and l["MaCoSo"] == cs
                and int(l["MaLead"][2:]) not in da_dung_truoc
                and datetime.fromisoformat(c["NgayCapNhat"]) <= tao - timedelta(days=14)]
    return rng_ql.choice(ung_vien) if ung_vien else None


def tao_lead_moi(tao, cs, tvv=None):
    """Lead mô phỏng tại cơ sở cs (sau ngày trích xuất, hoặc bổ sung cho tháng file thưa): hồ sơ nhu cầu học lấy mẫu từ phân
    phối thực của file Excel. tvv: tư vấn viên được giao (mặc định: người đang ít lead nhất của cơ sở)."""
    global so_lead
    so_lead += 1
    m = mau_ho_so.iloc[rng.randrange(len(mau_ho_so))]
    doi_tuong = m.DoiTuong
    ma_kh = kh_cu_ngau_nhien(cs) if rng.random() < 0.09 else None
    ns = None if rng.random() < 0.04 else ngay_sinh_theo_doi_tuong(doi_tuong, tao)
    if ma_kh and not khach_hang[ma_kh]["_tre"]:                 # khách cũ tự học: học viên chính là khách hàng
        ns = hoc_vien[hv_cua_kh[ma_kh][0]]["_ns"]
        t = tuoi(ns, tao)
        doi_tuong = "Người đi làm" if t >= 23 else "Sinh viên" if t >= 18 else "Học sinh"
    tre = (tuoi(ns, tao) < 18) if ns else doi_tuong == "Học sinh"
    ho_ten, gt, ten_hv, gt_hv, so = dinh_danh(ma_kh, ns, tre)
    quay_lai = ma_kh is not None
    if ma_kh is None and rng_ql.random() < TI_LE_QUAY_LAI:
        cu = lead_roi_bo_de_quay_lai(cs, tao)
        if cu is not None:                                     # người từng rời bỏ nay đăng ký lại: cùng họ tên + SĐT
            goc = lead_info[int(cu["MaLead"][2:])]
            da_dung_truoc.add(int(cu["MaLead"][2:]))
            ho_ten, gt, so = goc["ho_ten"], goc["gt"], goc["sdt"]
            if goc["tre"] == tre:
                ten_hv, gt_hv = goc["ten_hv"], goc["gt_hv"]
            elif not tre:
                ten_hv, gt_hv = ho_ten, gt
            quay_lai = True
    lead_info[so_lead] = {"ho_ten": ho_ten, "gt": gt, "ten_hv": ten_hv, "gt_hv": gt_hv, "sdt": so, "tre": tre, "ma_kh": ma_kh}
    lead_dob[so_lead] = ns
    han = None if rng.random() < 0.10 else datetime.combine(tao.date() + timedelta(days=rng.choice(lech_han_thi)), datetime.min.time())
    l = {"MaLead": ma_lead(so_lead), "HoTen": ho_ten, "GioiTinh": gt, "SDT": so, "HoTenHocVien": ten_hv,
         "NgaySinhHocVien": ns.strftime("%Y-%m-%dT00:00:00") if ns else None, "ThoiHanThi": han.strftime("%Y-%m-%dT00:00:00") if han else None,
         "DiemDuDoan": None, "NgayDuDoan": None, "PhienBanModel": None, "TrangThai": "Mới",
         "MaNguoiDung": tvv or tvv_nhan_lead(cs), "MaCoSo": cs, "MaKhachHang": ma_kh, "NgayTao": tao.strftime(ISO),
         "_ns": ns, "_tao": tao, "_han": han, "_excel": False}
    band = None if pd.isna(m.BandDiemHienTai) or rng.random() > 0.15 else float(m.BandDiemHienTai)
    c = {"MaLead": l["MaLead"], "NguonLead": m.NguonLead, "KenhTiepCan": None if pd.isna(m.KenhTiepCan) else m.KenhTiepCan,
         "DaTungLaKhachHang": ma_kh is not None, "KhachHangQuayLai": quay_lai, "DaLamTestDauVao": False, "BandDiemHienTai": band,
         "MucTieuBandDiem": num(m.MucTieuBandDiem), "DoiTuong": doi_tuong}
    tinh_dac_trung(l, c, tao)
    leads.append(l)
    chi_tiet.append(c)
    idx_lead[l["MaLead"]] = (l, c)
    return l["MaLead"]


TVV = [m for cs in CO_SO_KD for m in TVV_CS[cs]]


def tvv_nhan_lead(cs):
    """Quản lý cơ sở chia lead mới cho tư vấn viên của cơ sở đang có ít lead đang xử lý nhất (cân bằng khối lượng công việc)."""
    dem = dict.fromkeys(TVV_CS[cs], 0)
    for ma in dang_xu_ly:
        l = idx_lead[ma][0]
        if l["TrangThai"] in TT_DANG and l["MaCoSo"] == cs:
            dem[l["MaNguoiDung"]] += 1
    it_nhat = min(dem.values())
    return rng.choice([m for m, v in dem.items() if v <= it_nhat + 1])


# Không cần lead bổ sung: điểm của mô hình triển khai (Logistic Regression) trên dữ liệu 3 cơ sở đã trải đủ ba mức
# Cao / Trung bình / Thấp ở cả lead đã chuyển đổi lẫn lead rời bỏ.

# ------------------------------------------------------------------ mô phỏng từng ngày
# Số lead tiếp nhận mỗi tháng của cả hệ thống giữ quanh LEAD_THANG để các tháng tương đương nhau (tháng 1-7/2026 của file:
# 656-1.080 lead/tháng). Tháng nào file thưa (file không có lead tạo trong 16/08-09/09, tháng 9-10 ít lead) thì BỔ SUNG lead
# mô phỏng - KHÔNG thuộc dữ liệu huấn luyện - vào những ngày còn thiếu của từng cơ sở, giao cho tư vấn viên theo tỷ trọng lead
# của họ trong tháng đó; lead bổ sung được chăm sóc và chốt kết quả theo cùng quy tắc mô phỏng bên dưới. Sau ngày trích xuất,
# lead mới mỗi ngày theo cùng nhịp (~30 lead/ngày), chia theo quy mô cơ sở. Luồng ngẫu nhiên riêng cho kế hoạch lead bổ sung.
from collections import Counter  # noqa: E402
LEAD_THANG = 920
TY_TRONG_LEAD = {"CS01": 0.34, "CS02": 0.45, "CS03": 0.21}
LEAD_MOI_MOI_NGAY = {cs: LEAD_THANG * w * 12 / 365 for cs, w in TY_TRONG_LEAD.items()}
SO_TT_TOI_DA = 8
rng_bs = random.Random(171226)
dem_ngay = Counter((l["MaCoSo"], l["_tao"].date()) for l in leads)
dem_tvv = Counter((l["MaCoSo"], l["NgayTao"][:7], l["MaNguoiDung"]) for l in leads)
lead_bo_sung = {}            # ngày -> [(thời điểm tạo, cơ sở, tư vấn viên)]
for thang in range(1, SNAPSHOT.month + 1):          # đến hết ngày trước ngày trích xuất (01-02/11 file gần như trống)
    d0 = date(SNAPSHOT.year, thang, 1)
    cac_ngay = [d0 + timedelta(days=i) for i in range((date(d0.year + thang // 12, thang % 12 + 1, 1) - d0).days)
                if d0 + timedelta(days=i) < SNAPSHOT.date()]
    for cs in CO_SO_KD:
        moi_ngay = LEAD_MOI_MOI_NGAY[cs]
        thieu = round(moi_ngay * len(cac_ngay) * rng_bs.uniform(0.96, 1.04)) - sum(dem_ngay[(cs, d)] for d in cac_ngay)
        if thieu <= 0:
            continue
        trong_so = [max(0.15 * moi_ngay, moi_ngay - dem_ngay[(cs, d)]) for d in cac_ngay]     # ngày càng thiếu càng nhiều lead
        tvv_thang = [(m, dem_tvv[(cs, f"{d0:%Y-%m}", m)]) for m in TVV_CS[cs]]
        if not any(n for _, n in tvv_thang):
            tvv_thang = [(m, 1) for m, _ in tvv_thang]
        for d in rng_bs.choices(cac_ngay, weights=trong_so, k=thieu):
            tao = datetime.combine(d, datetime.min.time()) + timedelta(hours=8, minutes=rng_bs.randint(0, 13 * 60))
            tvv = rng_bs.choices([m for m, _ in tvv_thang], weights=[n for _, n in tvv_thang])[0]
            lead_bo_sung.setdefault(d, []).append((tao, cs, tvv))
dang_xu_ly = [l["MaLead"] for l in leads if l["TrangThai"] in TT_DANG]
# nhóm (tư vấn viên, tháng tạo lead): số lead và số lượt chuyển đổi, để giữ tỉ lệ chuyển đổi từng tư vấn viên trong 10-30%
so_nhom, cd_theo_nhom, _muc_tieu = Counter(), Counter(), {}
for l in leads:
    so_nhom[(l["MaNguoiDung"], l["NgayTao"][:7])] += 1
    cd_theo_nhom[(l["MaNguoiDung"], l["NgayTao"][:7])] += l["TrangThai"] == "Đã chuyển đổi"
rng_cd = random.Random(31226)


def muc_tieu_nhom(nhom):
    if nhom not in _muc_tieu:
        _muc_tieu[nhom] = rng_cd.uniform(0.14, 0.27)
    return _muc_tieu[nhom]
ngay = min([SNAPSHOT.date(), *lead_bo_sung])
while ngay <= END.date():
    dang_xu_ly = [m for m in dang_xu_ly if idx_lead[m][0]["TrangThai"] in TT_DANG]
    # 1a) lead bổ sung cho tháng file thưa (trước ngày trích xuất)
    for tao, cs, tvv in sorted(lead_bo_sung.get(ngay, [])):
        dang_xu_ly.append(tao_lead_moi(tao, cs, tvv))
        l_moi = idx_lead[dang_xu_ly[-1]][0]
        so_nhom[(l_moi["MaNguoiDung"], l_moi["NgayTao"][:7])] += 1
    # 1b) sau ngày trích xuất: lead mới đổ về từng cơ sở theo LEAD_MOI_MOI_NGAY, chia cho tư vấn viên đang ít lead nhất
    if ngay >= SNAPSHOT.date():
        for cs, lam_da in LEAD_MOI_MOI_NGAY.items():
            for _ in range(np.random.poisson(lam_da)):
                tao = datetime.combine(ngay, datetime.min.time()) + timedelta(hours=8, minutes=rng.randint(0, 13 * 60))
                if SNAPSHOT < tao <= END:
                    dang_xu_ly.append(tao_lead_moi(tao, cs))
                    l_moi = idx_lead[dang_xu_ly[-1]][0]
                    so_nhom[(l_moi["MaNguoiDung"], l_moi["NgayTao"][:7])] += 1
    # 2) tư vấn viên chăm sóc lead mỗi ngày; một phần lead chốt kết quả. Lead của file chỉ được mô phỏng tiếp sau ngày trích xuất.
    rng.shuffle(dang_xu_ly)
    for ma in dang_xu_ly:
        l, c = idx_lead[ma]
        if l["TrangThai"] not in TT_DANG:
            continue
        tts = tt_theo_lead.get(ma, [])
        cuoi = max(t for t, _ in tts) if tts else None
        gio = datetime.combine(ngay, datetime.min.time()) + timedelta(hours=8, minutes=30 + rng.randint(0, 12 * 60))
        if (l["_excel"] and gio <= SNAPSHOT) or gio > END or gio <= l["_tao"] or (cuoi and gio <= cuoi):
            continue
        # nhịp chăm sóc: liên hệ lần đầu trong 1-2 ngày, sau đó cách nhau vài ngày; mỗi lead tối đa 8 lần tương tác
        k = None if cuoi is None else (ngay - cuoi.date()).days
        if k is None:
            p = 1.0 if l["_tao"].date() < ngay else 0.6
        else:
            p = {0: 0.0, 1: 0.05, 2: 0.15, 3: 0.30, 4: 0.45, 5: 0.60}.get(k, 0.80)
        if rng.random() > p:
            continue
        nhom = (l["MaNguoiDung"], l["NgayTao"][:7])
        # lead càng để lâu càng dễ chốt (đa số rời bỏ); file Excel không có lead nào kéo dài quá 85 ngày
        tuoi_lead = (ngay - l["_tao"].date()).days
        if not tts or tuoi_lead < 3:
            hazard = 0.0
        elif tuoi_lead >= 80:
            hazard = 1.0
        else:
            hazard = 0.05 + (0.04 if c["DaLamTestDauVao"] else 0) + (0.06 if tuoi_lead > 30 else 0) \
                + (0.20 if tuoi_lead > 45 else 0) + (0.35 if tuoi_lead > 60 else 0)
        if tts and len(tts) >= SO_TT_TOI_DA - 1:
            hazard = 1.0                       # đến lần liên hệ thứ 8 thì lead chốt kết quả
        tu_choi_som = 1 <= len(tts) <= 3 and rng.random() < 0.06      # không có nhu cầu / chê học phí ngay sau vài lần liên hệ
        # mỗi tư vấn viên có tỉ lệ chuyển đổi mục tiêu (10-30%) cho nhóm lead tạo trong cùng tháng: nhóm còn thiếu lượt chuyển đổi
        # thì lead tiềm năng (điểm khá) được chốt đăng ký sớm hơn; nhóm đã đạt 30% thì không chốt thêm lượt chuyển đổi
        n_nhom, cd_nhom = so_nhom[nhom], cd_theo_nhom[nhom]
        thieu = cd_nhom < muc_tieu_nhom(nhom) * n_nhom - 0.5
        chot_som = thieu and len(tts) >= 1 and (ngay - l["_tao"].date()).days >= 2 and rng.random() < (0.45 if cd_nhom == 0 else 0.25)
        if tu_choi_som or chot_som or rng.random() < hazard:
            tinh_dac_trung(l, c, gio)
            s = float(cham_diem([c])[0])
            # lead điểm cao có xác suất đăng ký cao hơn; tỉ lệ chuyển đổi chung giữ quanh mức của file (~26%)
            p_cd = min(0.90, max(0.03, 0.42 + 2.2 * (s - 0.5) + (0.15 if s >= 0.70 else 0)))
            if thieu:
                p_cd = max(p_cd, 0.85 if chot_som else 0.55)
            chuyen = not tu_choi_som and rng.random() < p_cd
            if chuyen and cd_nhom + 1 > 0.30 * max(n_nhom, 4):
                chuyen = False
                if chot_som and hazard < 1.0:
                    tts = None                 # không chốt: lần liên hệ này chỉ là tư vấn thường
            if tts is None:
                tts = tt_theo_lead.get(ma, [])
            else:
                cd_theo_nhom[nhom] += chuyen
                them_tuong_tac(l, gio, *chon_cap("dangky" if chuyen else "roibo"))
                l["TrangThai"] = "Đã chuyển đổi" if chuyen else "Rời bỏ"
                tinh_dac_trung(l, c, gio, chot=True)   # chốt đặc trưng tại thời điểm có kết quả (bỏ lần tương tác chốt)
                continue
        if cuoi is None:
            loai = "dau"
        elif not c["DaLamTestDauVao"] and l["TrangThai"] == "Đã hẹn test" and rng.random() < 0.45:
            loai = "test"
        elif not c["DaLamTestDauVao"] and l["TrangThai"] != "Đã hẹn test" and rng.random() < 0.06:
            loai = "hen"
        else:
            loai = "thuong"
        ht, nd, kq = chon_cap(loai)
        them_tuong_tac(l, gio, ht, nd, kq)
        if kq == "Đã hẹn test":
            l["TrangThai"] = "Đã hẹn test"
        elif l["TrangThai"] == "Mới":
            l["TrangThai"] = "Đang tư vấn"
        if kq == "Đã làm test đầu vào":
            c["DaLamTestDauVao"] = True
            if c["BandDiemHienTai"] is None:
                mt = c["MucTieuBandDiem"] or 6.5
                c["BandDiemHienTai"] = max(3.0, mt - rng.choice([0.5, 1.0, 1.0, 1.5, 1.5, 2.0]))
    ngay += timedelta(days=1)

# ------------------------------------------------------------------ nhịp chăm sóc những ngày gần END (ngày demo)
# Lead đang xử lý nào cũng được liên hệ trong 3 ngày gần nhất. Mỗi tư vấn viên chỉ còn 1-4 lead chờ đủ 3 ngày: đó là các lead
# gọi không được (khách từ chối cuộc gọi, không nghe máy) nên lịch sử có các cuộc gọi không thành công gần nhất. Khoảng 55-65%
# lead đã được liên hệ trong buổi sáng hôm nay, số còn lại liên hệ 1-2 ngày trước. Luồng ngẫu nhiên riêng.
rng_dm = random.Random(181226)
NGAY_DM = END.date()
TU_CHOI = [("Gọi điện", "Gọi 2 lần không nghe máy, để lại tin nhắn Zalo."), ("Gọi điện", "Máy bận, sẽ gọi lại sau."),
           ("Gọi điện", "Khách từ chối cuộc gọi, đã nhắn Zalo xin lịch gọi lại."),
           ("Gọi điện", "Khách tắt máy khi đổ chuông, sẽ gọi lại vào khung giờ khác.")]


def gio_lien_he(d, sau):
    """Thời điểm liên hệ ngẫu nhiên trong giờ làm việc của ngày d, sau thời điểm `sau` (lần liên hệ trước / lúc tạo lead)."""
    a = datetime.combine(d, datetime.min.time()) + timedelta(hours=8, minutes=0 if d == NGAY_DM else 30)
    b = END - timedelta(minutes=5) if d == NGAY_DM else datetime.combine(d, datetime.min.time()) + timedelta(hours=20, minutes=30)
    a = max(a, sau + timedelta(minutes=15))
    return None if a >= b else a + timedelta(minutes=rng_dm.randint(0, int((b - a).total_seconds() // 60)))


def lien_he_them(l, d, tu_choi=False):
    tts = tt_theo_lead.get(l["MaLead"], [])
    cuoi = max(t for t, _ in tts) if tts else l["_tao"]
    gio = gio_lien_he(d, cuoi)
    if gio is None:
        return False
    if tu_choi:
        ht, nd = rng_dm.choice(TU_CHOI)
        kq = "Không nghe máy"
    else:
        p = POOL["dau" if not tts else "thuong"]
        r = p.iloc[rng_dm.choices(range(len(p)), weights=p.n.tolist())[0]]
        ht, nd, kq = r.HinhThuc, r.NoiDung, r.KetQua
    them_tuong_tac(l, gio, ht, nd, kq)
    if l["TrangThai"] == "Mới":
        l["TrangThai"] = "Đang tư vấn"
    return True


def so_ngay_cho(l):
    tts = tt_theo_lead.get(l["MaLead"], [])
    return (NGAY_DM - (max(t for t, _ in tts) if tts else l["_tao"]).date()).days


for ma_tvv in TVV:
    ds = sorted((l for l in leads if l["MaNguoiDung"] == ma_tvv and l["TrangThai"] in TT_DANG), key=lambda l: l["MaLead"])
    rng_dm.shuffle(ds)
    so_tt = lambda l: len(tt_theo_lead.get(l["MaLead"], []))
    # 1) 1-4 lead chờ đủ 3 ngày: lần liên hệ gần nhất (3 ngày trước) và có thể cả lần trước đó là cuộc gọi bị từ chối
    ung3 = sorted((l for l in ds if so_ngay_cho(l) >= 4 and 1 <= so_tt(l) <= 6), key=lambda l: -so_ngay_cho(l) - rng_dm.random()) + \
           [l for l in ds if so_ngay_cho(l) == 3 and tt_theo_lead.get(l["MaLead"]) and max(tt_theo_lead[l["MaLead"]])[1] == "Không nghe máy"]
    cho3 = ung3[:rng_dm.randint(1, 4)]
    for l in cho3:
        d3 = NGAY_DM - timedelta(days=3)
        truoc = max(t for t, _ in tt_theo_lead[l["MaLead"]]).date()
        if (d3 - truoc).days >= 2 and so_tt(l) <= 5:     # khách từ chối nhiều lần liên tiếp
            lien_he_them(l, truoc + timedelta(days=rng_dm.randint(1, (d3 - truoc).days - 1)), tu_choi=True)
        if so_ngay_cho(l) > 3:
            lien_he_them(l, d3, tu_choi=True)
    # 2) các lead còn lại: liên hệ hôm nay (55-65% tổng số lead, phần lớn nhắn tin / gọi đầu giờ) hoặc 1-2 ngày trước
    khac = [l for l in ds if l not in cho3]
    can_hom_nay = round(len(ds) * rng_dm.uniform(0.55, 0.65)) - sum(so_ngay_cho(l) == 0 for l in khac)
    ung_hn = sorted((l for l in khac if so_ngay_cho(l) >= 1 and so_tt(l) <= 7), key=lambda l: -so_ngay_cho(l) - 2 * rng_dm.random())
    hom_nay = {l["MaLead"] for l in ung_hn[:max(0, can_hom_nay)]}
    for l in khac:
        if l["MaLead"] in hom_nay and lien_he_them(l, NGAY_DM):
            continue
        if so_ngay_cho(l) >= 3:
            lien_he_them(l, NGAY_DM - timedelta(days=rng_dm.choice([1, 1, 2, 2, 2])))
assert all(so_ngay_cho(l) <= 3 for l in leads if l["TrangThai"] in TT_DANG), "Còn lead đang xử lý quá 3 ngày chưa liên hệ"

# đặc trưng của lead đang xử lý tại thời điểm hiện tại; lead của file đã có kết quả giữ nguyên
for l, c in zip(leads, chi_tiet):
    if l["TrangThai"] in TT_DANG:
        tinh_dac_trung(l, c, END)
assert all(excel_dong[l["MaLead"]] == c for l, c in zip(leads, chi_tiet) if l["MaLead"] in excel_dong), "Lead đã có kết quả trong file bị thay đổi"
assert len({l["SDT"] for l in leads if l["TrangThai"] in TT_DANG}) == sum(l["TrangThai"] in TT_DANG for l in leads), \
    "SĐT lead đang xử lý phải duy nhất"

# ------------------------------------------------------------------ điểm dự đoán bằng mô hình đã huấn luyện
proba = cham_diem(chi_tiet)
for l, c, p in zip(leads, chi_tiet, proba):
    l["DiemDuDoan"] = round(float(p), 2)
    l["NgayDuDoan"] = c["NgayCapNhat"]          # lead đã có kết quả: điểm tại lúc chốt; đang xử lý: điểm hiện tại (END)
    l["PhienBanModel"] = cfg["phien_ban"]

# ------------------------------------------------------------------ lead đã chuyển đổi trong 2026 -> khách hàng / học viên / ghi danh
so_kh = N_KH_CU
for l, ct in sorted(zip(leads, chi_tiet), key=lambda t: t[1]["NgayCapNhat"]):
    if l["TrangThai"] != "Đã chuyển đổi":
        continue
    i = int(l["MaLead"][2:])
    info = lead_info[i]
    ngay_cd = datetime.fromisoformat(ct["NgayCapNhat"])
    dob = lead_dob[i] or ngay_sinh_theo_doi_tuong(ct["DoiTuong"], ngay_cd)
    gt_hv = info["gt_hv"]
    if info["ma_kh"]:
        ma_kh = info["ma_kh"]
        kh = khach_hang[ma_kh]
        hv_cu = next((h for h in hv_cua_kh[ma_kh] if hoc_vien[h]["HoTen"] == info["ten_hv"]), None)
        if hv_cu is None:
            hv_cu = tao_hoc_vien(ma_kh, info["ten_hv"], gt_hv, dob, l["MaLead"])
            khoa = khoa_theo_muc_tieu(ct["MucTieuBandDiem"], ct["BandDiemHienTai"])
        else:
            cuoi = [g for g in ghi_danh if g["MaHocVien"] == hv_cu]
            khoa = khoa_tiep_theo(cuoi[-1]["_khoa"]) if cuoi else khoa_theo_muc_tieu(ct["MucTieuBandDiem"], ct["BandDiemHienTai"])
        ma_hv = hv_cu
    else:
        so_kh += 1
        ma_kh = f"KH{so_kh:05d}"
        if tuoi(dob, ngay_cd) >= 18:
            ten_kh, gt_kh, quan_he, ns = info["ten_hv"], gt_hv, "Bản thân", dob.year
        else:
            ten_kh, gt_kh, quan_he = info["ho_ten"], info["gt"], ("Mẹ" if info["gt"] == "Nữ" else "Cha")
            ns = dob.year - rng.randint(26, 36)
        khach_hang[ma_kh] = {"MaKhachHang": ma_kh, "HoTen": ten_kh, "GioiTinh": gt_kh, "SDT": l["SDT"],
                             "CCCD": cccd(gt_kh, ns), "QuanHeVoiHocVien": quan_he, "MaLead": l["MaLead"],
                             "NgayDangKyLanDau": ngay_cd.strftime("%Y-%m-%dT00:00:00"), "SoKhoaHocDaDK": 0,
                             "HangThanhVien": "Thường", "DiaChi": dia_chi(l["MaCoSo"]), "_tre": quan_he != "Bản thân", "_ho": "",
                             "_cs": l["MaCoSo"]}
        ma_hv = tao_hoc_vien(ma_kh, info["ten_hv"], gt_hv, dob, l["MaLead"])
        khoa = khoa_theo_muc_tieu(ct["MucTieuBandDiem"], ct["BandDiemHienTai"])
    gd_cd = ghi_danh_moi(ma_hv, khoa, ngay_cd, chuyen_doi=True)
    g = ghi_danh[-1]
    l["MaKhoaHoc"], l["MaLopHoc"] = khoa, g["MaLopHoc"]
    l["_ghi_danh"] = g
    l["_ma_hv"] = ma_hv
    if ct["BandDiemHienTai"] is not None:
        hoc_vien[ma_hv]["BandDiemHienTai"] = ct["BandDiemHienTai"]

# ------------------------------------------------------------------ doanh thu các tháng tương đương nhau
# Doanh thu = học phí của các lượt ghi danh theo ngày đăng ký (BC_04). Ngoài lượt ghi danh khi chuyển đổi lead, học viên cũ học
# tiếp khóa sau (BC_04 mã 220) và học viên xếp vào lớp sắp khai giảng được tính sao cho doanh thu cả hệ thống mỗi tháng năm 2026
# quanh DOANH_THU_THANG (±4%). Tháng đang diễn ra (tháng của END) tính theo số ngày đã qua, nhân 1,6 vì nửa cuối tháng 12 là cao
# điểm ghi danh lớp khai giảng đầu năm (tối đa bằng mức cả tháng). Tháng 12/2025 (dữ liệu khách hàng cũ chỉ đến 15/12/2025) được
# bù về mức bình quân các tháng năm 2025. Luồng ngẫu nhiên riêng.
DOANH_THU_THANG = 2.85e9
TY_TRONG_CS = {"CS01": 0.33, "CS02": 0.45, "CS03": 0.22}
GIA = {m: g for m, _, g, _ in KHOA_HOC}
GIA_TB = float(np.mean(list(GIA.values())))
rng_ht = random.Random(91026)
dt_thang = Counter()
for g in ghi_danh:
    dt_thang[g["NgayDangKy"][:7]] += GIA[g["_khoa"]]


def so_ngay_cua_thang(nam, thang):
    return (date(nam + thang // 12, thang % 12 + 1, 1) - date(nam, thang, 1)).days


muc_tieu_dt = {"2025-12": float(np.mean([dt_thang[f"2025-{t:02d}"] for t in range(1, 12)])) * rng_ht.uniform(0.96, 1.04)}
_t = date(2026, 1, 1)
while _t <= END.date():
    _muc = DOANH_THU_THANG * rng_ht.uniform(0.96, 1.04)
    if (_t.year, _t.month) == (END.year, END.month):
        _muc *= min(1.0, 1.6 * END.day / so_ngay_cua_thang(_t.year, _t.month))
    muc_tieu_dt[f"{_t:%Y-%m}"] = _muc
    _t = date(_t.year + _t.month // 12, _t.month % 12 + 1, 1)


def ghi_them(ma_hv, l, ngay, ma_khoa):
    """Ghi danh thêm (học viên cũ học tiếp, xếp lớp sắp khai giảng), cộng doanh thu vào tháng đăng ký."""
    ghi_danh_vao_lop(ma_hv, l, ngay, "Đã thanh toán", ma_khoa)
    dt_thang[f"{ngay:%Y-%m}"] += GIA[ma_khoa]


def con_ngan_sach(ngay, ma_khoa):
    k = f"{ngay:%Y-%m}"
    return dt_thang[k] + GIA[ma_khoa] <= muc_tieu_dt.get(k, 0)


# ------------------------------------------------------------------ lớp sắp khai giảng: mỗi khóa nhiều lớp, có lớp kín chỗ, lớp còn chỗ, lớp chưa có học viên
# Các đợt khai giảng trong ~7 tuần tới của mỗi khóa tại mỗi cơ sở đều có lớp; học viên cũ đã học xong đăng ký học tiếp nên sĩ số
# khác nhau: đợt gần nhất đông (có lớp kín chỗ), các đợt sau thưa dần. Ngày đăng ký nằm trong khoảng chờ khai giảng (tối đa 6 tuần
# trước ngày khai giảng, trước thời điểm hiện tại). Ngoài lớp kín chỗ bắt buộc và học viên đầu tiên của lớp hai đợt gần nhất, chỉ
# xếp thêm khi doanh thu của tháng đăng ký chưa vượt mức của tháng.
gd_theo_hv = {}
for g in ghi_danh:
    gd_theo_hv.setdefault(g["MaHocVien"], []).append(g)
ranh = {m: max(gds, key=lambda g: g["_bd"])["_khoa"] for m, gds in gd_theo_hv.items()
        if max(g["_kt"] for g in gds) < END}


def hoc_vien_ranh(ma_khoa, cs):
    """Học viên cũ của cơ sở cs đã học xong (không còn lớp đang học/sắp học), ưu tiên người có khóa tiếp theo đúng là khóa này."""
    ds = [(0 if khoa_tiep_theo(k) == ma_khoa else 1, m) for m, k in sorted(ranh.items()) if hoc_vien[m]["MaCoSo"] == cs]
    rng2.shuffle(ds)
    return [m for _, m in sorted(ds, key=lambda x: x[0])]


da_hoc_tiep = set()
for cs, ma_khoa in [(cs, k[0]) for cs in CO_SO_KD for k in KHOA_HOC]:
    dot, bd = [], ngay_khai_giang_sau(ma_khoa, END + timedelta(days=2), cs)
    while (bd - END).days <= 50 or len(dot) < 3:
        dot.append(bd)
        bd = ngay_khai_giang_sau(ma_khoa, bd, cs)
    cho = [m for m in hoc_vien_ranh(ma_khoa, cs) if m not in da_hoc_tiep]
    for k, bd in enumerate(dot):
        lop_dot = [l for l in lop_hoc if l["MaKhoaHoc"] == ma_khoa and l["MaCoSo"] == cs and l["_bd"] == bd]
        if not lop_dot or (k == 0 and ma_khoa in ("KHOA03", "KHOA04") and len(lop_dot) < 2):
            lop_dot.append(tao_lop(ma_khoa, bd, cs))
        for l in lop_dot:
            # tỉ lệ lấp đầy mục tiêu giảm dần theo khoảng cách tới ngày khai giảng; đợt đầu của khóa phổ biến có lớp kín chỗ
            kin = k == 0 and l is lop_dot[0] and (ma_khoa == "KHOA03" or rng_lop.random() < 0.25)
            muc = 1.0 if kin else rng_lop.uniform(*[(0.35, 0.7), (0.15, 0.45), (0.05, 0.3), (0.0, 0.2)][min(k, 3)])
            can = max(1 if rng_lop.random() < 0.85 else 0, round(muc * l["SiSoToiDa"]))
            cua_so = max(1, min(41, CUA_SO_XEP_LOP - (l["_bd"] - END).days))
            while si_so[l["MaLopHoc"]] < min(can, l["SiSoToiDa"]) and cho:
                bat_buoc = kin or (si_so[l["MaLopHoc"]] == 0 and k < 2)
                for _ in range(8):                 # ưu tiên ngày đăng ký rơi vào tháng còn dưới mức doanh thu
                    ngay_dk = END - timedelta(days=rng_lop.randint(1, cua_so), hours=rng_lop.randint(0, 8))
                    if con_ngan_sach(ngay_dk, ma_khoa):
                        break
                else:
                    if not bat_buoc:
                        break
                m = cho.pop(0)
                da_hoc_tiep.add(m)
                ghi_them(m, l, ngay_dk, ma_khoa)

# ------------------------------------------------------------------ học viên cũ học tiếp khóa sau (bù doanh thu từng tháng)
# CSKH ghi danh khóa tiếp theo cho học viên đã học xong trong khoảng 5 tháng gần đây (không còn lớp đang học / sắp học), chia
# theo quy mô cơ sở, ngày đăng ký rải đều trong tháng, cho đến khi doanh thu tháng đạt mức mục tiêu.
het_hoc, khoa_cuoi = {}, {}
for g in sorted(ghi_danh, key=lambda g: g["_bd"]):
    het_hoc[g["MaHocVien"]] = max(het_hoc.get(g["MaHocVien"], g["_kt"]), g["_kt"])
    khoa_cuoi[g["MaHocVien"]] = g["_khoa"]
for k_thang, muc in sorted(muc_tieu_dt.items()):
    nam, thang = map(int, k_thang.split("-"))
    so_ngay = END.day if (nam, thang) == (END.year, END.month) else so_ngay_cua_thang(nam, thang)
    lan = 0
    while dt_thang[k_thang] + GIA_TB / 2 < muc and lan < 3000:
        lan += 1
        ngay_dk = datetime(nam, thang, rng_ht.randint(1, so_ngay))
        cs = rng_ht.choices(CO_SO_KD, weights=[TY_TRONG_CS[c] for c in CO_SO_KD])[0]
        ung = sorted(m for m, kt in het_hoc.items() if hoc_vien[m]["MaCoSo"] == cs
                     and ngay_dk - timedelta(days=150) <= kt <= ngay_dk - timedelta(days=3))
        if not ung:
            continue
        m = rng_ht.choice(ung)
        khoa = khoa_tiep_theo(khoa_cuoi[m])
        l = lop_cho(khoa, ngay_dk, cs)
        ghi_them(m, l, ngay_dk, khoa)
        het_hoc[m], khoa_cuoi[m] = l["_kt"], khoa

# bảo đảm mỗi khóa luôn có lớp còn chỗ ở đợt khai giảng gần nhất (để tư vấn viên chọn lớp dự kiến, chuyển đổi)
for cs, ma_khoa in [(cs, k[0]) for cs in CO_SO_KD for k in KHOA_HOC]:
    bd0 = ngay_khai_giang_sau(ma_khoa, END + timedelta(days=2), cs)
    if not any(l["MaKhoaHoc"] == ma_khoa and l["MaCoSo"] == cs and l["_bd"] == bd0 and si_so[l["MaLopHoc"]] < l["SiSoToiDa"]
               for l in lop_hoc):
        tao_lop(ma_khoa, bd0, cs)

# trạng thái học tập
for hv in hoc_vien.values():
    gds = [g for g in ghi_danh if g["MaHocVien"] == hv["MaHocVien"]]
    if not gds:
        continue
    if END > max(g["_kt"] for g in gds):
        hv["TrangThai"] = "Đã hoàn thành"
    else:
        hv["TrangThai"] = "Bảo lưu" if rng.random() < 0.03 else "Đang học"

# ------------------------------------------------------------------ khóa học / lớp học dự kiến của lead, band hiện tại của học viên
lop_sap = [x for x in lop_hoc if x["_bd"] > END]
for l, c in zip(leads, chi_tiet):
    if l.get("_ghi_danh"):
        continue                                   # lead đã chuyển đổi: khóa/lớp là lớp đã ghi danh
    l["MaKhoaHoc"] = khoa_theo_muc_tieu(c["MucTieuBandDiem"], c["BandDiemHienTai"], rng2)
    l["MaLopHoc"] = None
    if l["TrangThai"] in TT_DANG and rng2.random() < 0.55:
        con = [x for x in lop_sap if x["MaKhoaHoc"] == l["MaKhoaHoc"] and x["MaCoSo"] == l["MaCoSo"]
               and si_so[x["MaLopHoc"]] < x["SiSoToiDa"]]
        if con:
            l["MaLopHoc"] = rng2.choice(con)["MaLopHoc"]

BAND_VAO = {"KHOA01": (3.0, 4.5), "KHOA02": (4.0, 5.0), "KHOA03": (5.0, 6.0), "KHOA07": (5.0, 6.0), "KHOA04": (6.0, 6.5),
            "KHOA05": (6.5, 7.0), "KHOA06": (5.5, 6.5)}
gd_theo_hv = {}
for g in ghi_danh:
    gd_theo_hv.setdefault(g["MaHocVien"], []).append(g)
for hv in hoc_vien.values():
    if hv["BandDiemHienTai"] is not None or hv["MaHocVien"] not in gd_theo_hv:
        continue
    a, b = BAND_VAO[max(gd_theo_hv[hv["MaHocVien"]], key=lambda g: g["_bd"])["_khoa"]]
    band = rng2.choice([x / 2 for x in range(int(a * 2), int(b * 2) + 1)])
    if hv["TrangThai"] == "Đã hoàn thành":
        band = min(9.0, band + 0.5)                # band đầu ra sau khóa học
    hv["BandDiemHienTai"] = band
for x in lop_hoc:
    x["SiSo"] = si_so[x["MaLopHoc"]]
    assert 0 <= x["SiSo"] <= x["SiSoToiDa"]

# ------------------------------------------------------------------ thông báo: CSKH nhận tin khi tư vấn viên chuyển đổi lead (7 ngày gần nhất)
TEN_ND = {m: t for m, t, *_ in NGUOI_DUNG_DEF}
thong_bao = []
for l in sorted((x for x in leads if x.get("_ghi_danh")), key=lambda x: x["_ghi_danh"]["NgayDangKy"]):
    g = l["_ghi_danh"]
    t = datetime.fromisoformat(next(c["NgayCapNhat"] for c in [idx_lead[l["MaLead"]][1]]))
    if t < END - timedelta(days=7):
        continue
    for nv in CSKH[l["MaCoSo"]]:
        thong_bao.append({"MaNguoiDung": nv, "NgayTao": t.strftime("%Y-%m-%dT%H:%M:%S"), "LienKet": f"/HocVien/ChiTiet/{l['_ma_hv']}",
                          "NoiDung": f"{TEN_ND[l['MaNguoiDung']]} đã chuyển đổi lead {l['MaLead']} - {l['HoTen']} thành học viên {l['_ma_hv']}, "
                                     f"ghi danh lớp {g['MaLopHoc']} ({g['TrangThaiThanhToan'].lower()}).",
                          "DaDoc": t < END - timedelta(days=2) and rng2.random() < 0.8})
thong_bao.sort(key=lambda r: r["NgayTao"])
for i, r in enumerate(thong_bao, 1):
    r["MaThongBao"] = f"TB{i:07d}"

# ------------------------------------------------------------------ yêu cầu hỗ trợ + lịch sử xử lý
YC = [
    ("Xin chuyển sang ca học tối do thay đổi lịch làm việc.", ["Đang kiểm tra các lớp cùng khóa còn chỗ ca tối.", "Đã chuyển học viên sang lớp ca tối từ tuần sau."]),
    ("Đề nghị đổi giáo viên do lịch dạy không phù hợp.", ["Đã trao đổi với quản lý lớp, đang chờ phương án.", "Đã sắp xếp giáo viên mới từ tuần sau."]),
    ("Chưa nhận được hóa đơn điện tử sau khi thanh toán học phí.", ["Đã chuyển yêu cầu cho bộ phận kế toán.", "Đã gửi hóa đơn điện tử qua Zalo cho khách hàng."]),
    ("Xin bổ sung tài liệu của buổi học đã nghỉ.", ["Đã liên hệ trợ giảng lấy tài liệu.", "Đã gửi tài liệu buổi học qua Zalo."]),
    ("Hỏi thủ tục bảo lưu khóa học trong 2 tháng.", ["Đã gửi quy định bảo lưu, chờ khách xác nhận.", "Đã hoàn tất thủ tục bảo lưu cho học viên."]),
    ("Phản ánh máy chiếu phòng học mờ, khó nhìn từ cuối lớp.", ["Đã báo bộ phận cơ sở vật chất kiểm tra.", "Đã thay bóng máy chiếu, phản hồi khách hàng."]),
    ("Hỏi lịch thi thử cuối khóa.", ["Đã gửi lịch thi thử (Mock Test) cho khách hàng."]),
    ("Điều chỉnh thông tin liên hệ của phụ huynh.", ["Đã cập nhật số điện thoại mới trên hệ thống."]),
    ("Hoàn học phí một buổi do lớp bị hủy.", ["Đã chuyển kế toán tính hoàn phí.", "Đã hoàn phí một buổi vào học phí khóa sau."]),
    ("Phản ánh điều hòa phòng học không hoạt động.", ["Đã báo kỹ thuật sửa chữa.", "Điều hòa đã hoạt động bình thường."]),
    ("Xin học bù buổi nghỉ do ốm.", ["Đã xếp học bù cùng lớp song song vào thứ Bảy."]),
    ("Hỏi chính sách ưu đãi khi đăng ký khóa tiếp theo.", ["Đã gửi chính sách ưu đãi khóa tiếp theo cho khách hàng."]),
    ("Đề nghị gửi nhận xét tiến độ học tập của học viên.", ["Đã đề nghị giáo viên gửi nhận xét.", "Đã gửi bản nhận xét tiến độ cho phụ huynh."]),
    ("Phản ánh bài Writing chưa được chấm chữa đúng hạn.", ["Đã nhắc trợ giảng chấm bài.", "Bài Writing đã được chấm và trả lại học viên."]),
    ("Hỏi cách truy cập tài liệu trên ứng dụng TIW.", ["Đã hướng dẫn khách đăng nhập ứng dụng TIW."]),
    ("Chưa nhận được tin nhắn xác nhận lịch khai giảng.", ["Đã gửi lại thông báo lịch khai giảng."]),
]
yeu_cau, xu_ly = [], []
# yêu cầu hỗ trợ chỉ đến từ khách hàng có học viên đang học (từ 1 tuần trước khai giảng đến 2 tuần sau khi kết thúc khóa)
# mỗi cơ sở tiếp nhận yêu cầu của khách hàng có học viên học tại cơ sở đó; số yêu cầu/ngày theo quy mô cơ sở
dang_hoc = [(g["_bd"] - timedelta(days=7), g["_kt"] + timedelta(days=14), hoc_vien[g["MaHocVien"]]["MaKhachHang"],
             hoc_vien[g["MaHocVien"]]["MaCoSo"]) for g in ghi_danh]
YC_MOI_NGAY = {"CS01": 1.3, "CS02": 1.7, "CS03": 0.8}
ngay = datetime(2026, 1, 2, 8, 0)
while ngay < END:
    for cs, lam_da in YC_MOI_NGAY.items():
        for _ in range(np.random.poisson(lam_da)):
            tao = ngay.replace(hour=rng.randint(8, 20), minute=rng.randint(0, 59))
            ung_vien = [k for a, b, k, c in dang_hoc if a <= tao <= b and c == cs]
            if tao >= END or not ung_vien:
                continue
            ma = f"YC{len(yeu_cau) + 1:05d}"
            noi_dung, buoc = rng.choice(YC)
            tuoi_yc = (END - tao).total_seconds() / 86400
            thoi_gian_xl = max(0.1, rng.gammavariate(1.6, 1.1))      # ngày, trung bình ~1,8
            nv = rng.choice(CSKH[cs])
            if tuoi_yc <= 2.5 and rng.random() < 0.75:
                tt, ngay_gq = "Mới", None              # đã có người phụ trách (người ghi nhận), chưa bắt đầu xử lý
            elif tuoi_yc <= 7 and rng.random() < 0.55:
                tt, ngay_gq = "Đang xử lý", None
            elif tuoi_yc > thoi_gian_xl:
                tt, ngay_gq = "Đã giải quyết", tao + timedelta(days=thoi_gian_xl)
            else:
                tt, ngay_gq = "Đang xử lý", None
            yeu_cau.append({"MaYeuCau": ma, "MaKhachHang": rng.choice(ung_vien), "MaNguoiDung": nv,
                            "NgayTao": tao.strftime("%Y-%m-%dT%H:%M:%S"), "NoiDung": noi_dung, "TrangThai": tt,
                            "NgayGiaiQuyet": ngay_gq.strftime("%Y-%m-%dT%H:%M:%S") if ngay_gq else None})
            if tt == "Mới":
                continue
            moc = tao + timedelta(hours=rng.uniform(0.2, 3))
            if ngay_gq and moc > ngay_gq:
                moc = tao + (ngay_gq - tao) / 3
            buoc_ghi = [(moc, "Đang xử lý", "Đã tiếp nhận, liên hệ khách hàng để làm rõ yêu cầu.")]
            if len(buoc) > 1 and (tt == "Đang xử lý" or rng.random() < 0.6):
                giua = moc + ((ngay_gq or END) - moc) / 2
                buoc_ghi.append((giua, "Đang xử lý", buoc[0]))
            if tt == "Đã giải quyết":
                buoc_ghi.append((ngay_gq, "Đã giải quyết", buoc[-1]))
            for t, trang_thai, nd in buoc_ghi:
                xu_ly.append({"MaLichSuXuLyYeuCau": f"XL{len(xu_ly) + 1:06d}", "MaYeuCau": ma, "MaNguoiDung": nv,
                              "NgayXuLy": t.strftime("%Y-%m-%dT%H:%M:%S"), "TrangThaiMoi": trang_thai, "NoiDung": nd})
    ngay += timedelta(days=1)
# mỗi nhân viên CSKH luôn có việc tồn: nếu chưa có yêu cầu nào chưa giải quyết từ 4 ngày trở lên thì yêu cầu gần nhất tạo cách đây
# 4 - 8 ngày (không có thì tới 12 ngày) được giữ ở trạng thái "Đang xử lý" (bỏ bước giải quyết), để bảng yêu cầu có nhãn quá hạn như
# vận hành thực tế, kể cả khi mở ứng dụng sớm hơn END một ngày
tuoi_yc_ngay = lambda y: (END - datetime.fromisoformat(y["NgayTao"])).total_seconds() / 86400
for nv in [m for cs in CO_SO_KD for m in CSKH[cs]]:
    cua_nv = [y for y in yeu_cau if y["MaNguoiDung"] == nv]
    if any(y["TrangThai"] != "Đã giải quyết" and tuoi_yc_ngay(y) >= 4 for y in cua_nv):
        continue
    ung = [y for y in cua_nv if y["TrangThai"] == "Đã giải quyết" and 4 <= tuoi_yc_ngay(y) <= 8] \
        or [y for y in cua_nv if y["TrangThai"] == "Đã giải quyết" and 4 <= tuoi_yc_ngay(y) <= 12]
    if ung:
        y = max(ung, key=lambda r: r["NgayTao"])
        y["TrangThai"], y["NgayGiaiQuyet"] = "Đang xử lý", None
        xu_ly = [x for x in xu_ly if not (x["MaYeuCau"] == y["MaYeuCau"] and x["TrangThaiMoi"] == "Đã giải quyết")]

# ------------------------------------------------------------------ tri ân (2026)
TA_ND = {"HD01": ["Tặng hộp quà và thiệp chúc mừng sinh nhật.", "Tặng bộ sổ tay và voucher 100.000đ.", "Tặng bình giữ nhiệt và thiệp sinh nhật."],
         "HD02": ["Thư cảm ơn sau khi hoàn thành khóa học.", "Gửi thư cảm ơn kèm chứng nhận hoàn thành khóa."],
         "HD03": ["Giảm 10% học phí khóa tiếp theo.", "Giảm 7% khi đăng ký khóa tiếp theo.", "Giảm 5% khi đăng ký khóa tiếp theo."],
         "HD04": ["Tặng bộ sách luyện thi IELTS Cambridge.", "Tặng voucher 300.000đ cho khóa tiếp theo."],
         "HD05": ["Gọi điện thăm hỏi, ghi nhận góp ý về chất lượng lớp học.", "Thăm hỏi tình hình học tập, mời tham gia workshop miễn phí."]}
tri_an = []
CAP_HANG = {"Thường": 1, "Thân thiết": 2, "VIP": 3}


def ghi_tri_an(ma_kh, hd, ngay_th):
    if ngay_th >= END or ngay_th < datetime(2026, 1, 1):
        return
    tri_an.append({"MaLichSuTriAn": f"TA{len(tri_an) + 1:05d}", "MaKhachHang": ma_kh, "MaHoatDong": hd,
                   "MaNguoiDung": rng.choice(CSKH[khach_hang[ma_kh]["_cs"]]), "NgayThucHien": ngay_th.strftime("%Y-%m-%dT00:00:00"),
                   "NoiDung": rng.choice(TA_ND[hd])})


hoc_2026 = {g["MaHocVien"] for g in ghi_danh if g["_kt"] >= datetime(2026, 1, 1)}
for hv in hoc_vien.values():
    kh = khach_hang[hv["MaKhachHang"]]
    sn = hv["_ns"].replace(year=2026) if not (hv["_ns"].month == 2 and hv["_ns"].day == 29) else datetime(2026, 2, 28)
    if (CAP_HANG[kh["HangThanhVien"]] >= 2 or hv["MaHocVien"] in hoc_2026) and rng.random() < 0.6:
        ghi_tri_an(kh["MaKhachHang"], "HD01", sn - timedelta(days=rng.randint(0, 3)))
for g in ghi_danh:
    ket_thuc = g["_kt"]
    kh = khach_hang[hoc_vien[g["MaHocVien"]]["MaKhachHang"]]
    if datetime(2026, 1, 1) <= ket_thuc < END:
        if rng.random() < 0.4:
            ghi_tri_an(kh["MaKhachHang"], "HD02", ket_thuc + timedelta(days=rng.randint(0, 5)))
        if CAP_HANG[kh["HangThanhVien"]] >= 2 and rng.random() < 0.4:
            ghi_tri_an(kh["MaKhachHang"], "HD03", ket_thuc + timedelta(days=rng.randint(0, 7)))
for kh in khach_hang.values():
    if kh["HangThanhVien"] == "VIP":
        t = datetime(2026, 1, 10) + timedelta(days=rng.randint(0, 60))
        while t < END:
            if rng.random() < 0.6:
                ghi_tri_an(kh["MaKhachHang"], "HD04", t)
            t += timedelta(days=rng.randint(85, 120))
    if CAP_HANG[kh["HangThanhVien"]] >= 2 and rng.random() < 0.4:
        ghi_tri_an(kh["MaKhachHang"], "HD05", datetime(2026, 1, 15) + timedelta(days=rng.randint(0, max(1, (END - datetime(2026, 1, 15)).days))))
tri_an.sort(key=lambda r: r["NgayThucHien"])
for i, r in enumerate(tri_an, 1):
    r["MaLichSuTriAn"] = f"TA{i:05d}"

# ------------------------------------------------------------------ người dùng
nguoi_dung = []
for ma, ten, gt, tk, vt, cs in NGUOI_DUNG_DEF:
    ns = datetime(rng.randint(1982, 2000), rng.randint(1, 12), rng.randint(1, 28))
    nguoi_dung.append({"MaNguoiDung": ma, "HoTen": ten, "GioiTinh": gt, "NgaySinh": ns.strftime("%Y-%m-%dT00:00:00"),
                       "TaiKhoan": tk, "CCCD": cccd(gt, ns.year), "SDT": sdt(), "DiaChi": dia_chi(cs if cs in CO_SO_KD else "CS01"),
                       "MaVaiTro": vt, "MaCoSo": cs, "TrangThai": "Đang hoạt động", "BatBuocDoiMatKhau": False})


# ------------------------------------------------------------------ ghi file
def sach(rows):
    return [{k: v for k, v in r.items() if not k.startswith("_")} for r in rows]


OUT.mkdir(parents=True, exist_ok=True)
files = {
    "VaiTro": VAI_TRO, "CoSo": CO_SO, "NguoiDung": nguoi_dung,
    "DanhMucNguonLead": [{"TenNguon": n, "DangSuDung": True} for n in NGUON_LEAD],
    "KhoaHoc": [{"MaKhoaHoc": m, "TenKhoaHoc": t, "DonGia": g} for m, t, g, _ in KHOA_HOC],
    "LopHoc": sach(lop_hoc), "KhachHang": sach(khach_hang.values()), "HocVien": sach(hoc_vien.values()),
    "GhiDanh": sach(ghi_danh), "Lead": sach(leads), "ChiTietLead": sach(chi_tiet),
    "LichSuChamSoc": sach(lich_su),
    "YeuCauHoTro": yeu_cau, "LichSuXuLyYeuCau": xu_ly,
    "HoatDongTriAn": [{"MaHoatDong": m, "TenHoatDong": t, "DieuKienApDung": d, "MoTa": mt, "TrangThai": "Đang áp dụng"}
                      for m, t, d, mt in HOAT_DONG],
    "LichSuTriAn": tri_an,
    "ThongBao": thong_bao,
}
for ten, rows in files.items():
    (OUT / f"{ten}.json").write_text(json.dumps(list(rows), ensure_ascii=False), encoding="utf-8")
    print(f"{ten:18s} {len(list(rows)):6d} dòng")
hang_dem = pd.Series([k["HangThanhVien"] for k in khach_hang.values()]).value_counts().to_dict()
print("Hạng thành viên:", hang_dem)
print("Trạng thái học viên:", pd.Series([h["TrangThai"] for h in hoc_vien.values()]).value_counts().to_dict())
print("Yêu cầu theo trạng thái:", pd.Series([y["TrangThai"] for y in yeu_cau]).value_counts().to_dict())
print("Sĩ số TB/lớp có học viên:", round(np.mean([v for v in si_so.values() if v > 0]), 1),
      "| lớp trống (sắp khai giảng):", sum(1 for v in si_so.values() if v == 0))
print("Tri ân theo tháng (2026):", pd.Series([r["NgayThucHien"][:7] for r in tri_an]).value_counts().sort_index().to_dict())
print("Phân phối điểm lead đang xử lý:", pd.Series([l["DiemDuDoan"] for l in leads if l["TrangThai"] not in ("Đã chuyển đổi", "Rời bỏ")]).describe().round(3).to_dict())
print(f"Mô phỏng: {SNAPSHOT:%d/%m/%Y %H:%M} -> {END:%d/%m/%Y %H:%M} | lead mới: {sum(1 for l in leads if not l['_excel'])}"
      f" | tương tác mới: {len(lich_su) - len(ls_x)} | thông báo: {len(thong_bao)}")
sap = [x for x in lop_hoc if x["_bd"] > END]
print("Lớp sắp khai giảng:", len(sap), "| kín chỗ:", sum(x["SiSo"] >= x["SiSoToiDa"] for x in sap),
      "| còn chỗ:", sum(0 < x["SiSo"] < x["SiSoToiDa"] for x in sap), "| chưa có học viên:", sum(x["SiSo"] == 0 for x in sap))
print("Thanh toán ghi danh khi chuyển đổi:", pd.Series([l["_ghi_danh"]["TrangThaiThanhToan"] for l in leads if l.get("_ghi_danh")]).value_counts().to_dict())
print("Khách hàng quay lại (lead):", pd.Series([c["KhachHangQuayLai"] for c in chi_tiet]).value_counts().to_dict(),
      "| không nghe máy liên tiếp (lead đang xử lý):",
      pd.Series([c["SoLanKhongNgheMayLienTiep"] for l, c in zip(leads, chi_tiet) if l["TrangThai"] in TT_DANG]).value_counts().sort_index().to_dict())
moc = {"0": (0, 0), "1-2": (1, 2), "3-6": (3, 6), "7-13": (7, 13), "14+": (14, 10 ** 6)}
for ma_tvv in TVV:
    ds = [(l, c) for l, c in zip(leads, chi_tiet) if l["MaNguoiDung"] == ma_tvv and l["TrangThai"] in TT_DANG]
    rc = [c["SoNgayTuLanTuongTacGanNhat"] for _, c in ds]
    phan = {k: sum(1 for v in rc if v is not None and a <= v <= b) for k, (a, b) in moc.items()}
    phan["chưa LH"] = sum(1 for v in rc if v is None)
    tt_ngay = pd.Series([r["NgayTuongTac"][:10] for r in lich_su if r["MaNguoiDung"] == ma_tvv and r["NgayTuongTac"] >= "2026-10-01"]).value_counts()
    print(f"  {ma_tvv}: {len(ds):3d} lead đang xử lý | ngày từ TT gần nhất {phan} | TB {tt_ngay.mean():.1f} TT/ngày (từ 10/2026)")
muc = lambda p: "Cao" if p >= 0.70 else ("Thấp" if p < 0.40 else "TB")
bang = pd.crosstab(pd.Series([l["TrangThai"] for l in leads], name="TrangThai"), pd.Series([muc(l["DiemDuDoan"]) for l in leads], name="Mức"))
print("Mức điểm theo trạng thái (ngưỡng 70% / 40%):\n" + bang.to_string())
sim = [l for l in leads if not l["_excel"] or l["MaLead"] not in excel_dong]
kq_sim = pd.Series([l["TrangThai"] for l in sim if l["TrangThai"] not in TT_DANG]).value_counts().to_dict()
print("Kết quả chốt trong giai đoạn mô phỏng:", kq_sim, f"| tỉ lệ chuyển đổi {kq_sim.get('Đã chuyển đổi', 0) / max(1, sum(kq_sim.values())):.0%}")
print("Lead theo cơ sở và trạng thái:\n" + pd.crosstab(pd.Series([l["MaCoSo"] for l in leads], name="CoSo"),
                                                       pd.Series([l["TrangThai"] for l in leads], name="TrangThai")).to_string())
print("Lớp / khách hàng / học viên theo cơ sở:", {cs: (sum(x["MaCoSo"] == cs for x in lop_hoc), sum(k["_cs"] == cs for k in khach_hang.values()),
                                                     sum(h["MaCoSo"] == cs for h in hoc_vien.values())) for cs in CO_SO_KD})
print("Yêu cầu theo cơ sở:", pd.Series([CS_CUA_ND[y["MaNguoiDung"]] for y in yeu_cau]).value_counts().to_dict())
moc14 = END - timedelta(days=14)
print("Lead mới 14 ngày qua theo tư vấn viên:", pd.Series([l["MaNguoiDung"] for l in leads if l["_tao"] >= moc14]).value_counts().to_dict())
print("Lead đang xử lý theo trạng thái:", pd.Series([l["TrangThai"] for l in leads if l["TrangThai"] in TT_DANG]).value_counts().to_dict())
assert sum(dt_thang.values()) == sum(GIA[g["_khoa"]] for g in ghi_danh), "Doanh thu theo tháng lệch với ghi danh"
print("Lead và doanh thu theo tháng (lead tiếp nhận = lead của file + lead mô phỏng):")
for k in sorted(muc_tieu_dt):
    ds_thang = [l for l in leads if l["NgayTao"][:7] == k]
    print(f"  {k}: {len(ds_thang):5d} lead (file {sum(l['_excel'] for l in ds_thang):4d}) | "
          f"doanh thu {dt_thang[k] / 1e9:5.2f} tỷ (mục tiêu {muc_tieu_dt[k] / 1e9:4.2f}) | ghi danh {sum(g['NgayDangKy'][:7] == k for g in ghi_danh)}")
