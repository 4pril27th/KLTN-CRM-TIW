"""Cấu hình đặc trưng và hàm chuẩn bị đặc trưng dùng CHUNG cho huấn luyện (train.py) và API dự đoán (main.py).

Bám đúng notebook KLTN_mo_hinh_du_doan_chuyen_doi.ipynb (Phần 0 và Phần 3.2) và mục 3.4 của khóa luận.
"""
import numpy as np
import pandas as pd

RANDOM_STATE = 42
TRAIN_RATIO, VAL_RATIO = 0.70, 0.15          # phần còn lại (0.15) là tập kiểm tra
DEADLINE_MIN, DEADLINE_MAX = 0, 1095         # capping SoNgayDenHanThi: 0 đến 3 năm (mục 3.4.2.2)
TARGET_RECALL = 0.80                         # Recall mục tiêu khi chọn ngưỡng phân loại
PRECISION_FLOOR_FACTOR = 1.25                # sàn Precision = 1.25 x tỉ lệ chuyển đổi nền của tập kiểm định

# 14 đặc trưng gốc lấy từ bảng ChiTietLead (mục 3.4.1.2). SoNgayTuKhiTaoLead vẫn lưu trong ChiTietLead để hiển thị
# nhưng không phải đặc trưng: lúc huấn luyện là cả vòng đời lead đến khi chốt, lúc dự đoán là tuổi hiện tại của lead.
FEATURES_RAW = ["NguonLead", "KenhTiepCan", "DaTungLaKhachHang", "KhachHangQuayLai", "BandDiemHienTai", "MucTieuBandDiem",
                "DaLamTestDauVao", "DoiTuong", "Tuoi", "SoNgayDenHanThi", "SoLanTuongTac",
                "SoNgayTuLanTuongTacGanNhat", "SoNgayTuLanLienLacDuocGanNhat", "SoLanKhongNgheMayLienTiep"]

# Cờ đánh dấu band điểm bị thiếu (mục 3.4.2.1): 1 nếu BandDiemHienTai là NULL, 0 nếu có điểm
FLAG_THIEU_BAND = "ThieuBandDiemHienTai"

NUM_COLS = ["BandDiemHienTai", "MucTieuBandDiem", "Tuoi", "SoNgayDenHanThi", "SoLanTuongTac",
            "SoNgayTuLanTuongTacGanNhat", "SoNgayTuLanLienLacDuocGanNhat", "SoLanKhongNgheMayLienTiep"]
BIN_COLS = ["DaTungLaKhachHang", "DaLamTestDauVao", FLAG_THIEU_BAND]
# Khách hàng quay lại (Có/Không) mã hóa bằng OrdinalEncoder theo thứ tự Không = 0 < Có = 1
ORD_COLS = ["KhachHangQuayLai"]
ORD_CATEGORIES = [["Không", "Có"]]
CAT_COLS = ["NguonLead", "KenhTiepCan", "DoiTuong"]
TARGET = "ChuyenDoi"
FEATURES_MODEL = FEATURES_RAW + [FLAG_THIEU_BAND]

# Đặc trưng không đưa vào mô hình (API vẫn nhận đủ 14 đặc trưng, CRM vẫn lưu và hiển thị các cột này):
LOAI_KHOI_MO_HINH = {
    # đếm cả lần tương tác chốt kết quả và cuộc gọi không nghe máy, và tăng theo thời gian lead còn mở
    # (lead đã kết thúc được đếm đủ cả vòng đời, lead đang xử lý chỉ đếm đến hiện tại)
    "SoLanTuongTac": "đếm cả lần chốt kết quả và cuộc gọi không nghe máy, tăng theo thời gian lead còn mở: "
                     "lúc huấn luyện là cả vòng đời lead, lúc dự đoán chỉ tính đến hiện tại",
    # tính cả cuộc gọi không nghe máy là một lần liên hệ, nên gọi hụt lại làm lead trông như "vừa được chăm sóc";
    # mô hình dùng SoNgayTuLanLienLacDuocGanNhat + SoLanKhongNgheMayLienTiep, cột cũ giữ để cảnh báo tư vấn viên
    "SoNgayTuLanTuongTacGanNhat": "không phân biệt liên lạc được hay không: thay bằng số ngày từ lần liên lạc được gần nhất "
                                  "và số lần không nghe máy liên tiếp (cột cũ giữ để cảnh báo tư vấn viên)",
}

# Kết quả tương tác không liên lạc được với khách (gọi không nghe máy / không liên lạc được)
KET_QUA_KHONG_LIEN_LAC = ("Không nghe máy", "Không liên lạc được")
# Kết quả của lần tương tác chốt kết quả lead (đăng ký hoặc rời bỏ)
KET_QUA_CHOT = ("Đã đăng ký khóa học", "Chưa có nhu cầu", "Từ chối vì học phí", "Lịch học không phù hợp",
                "Chọn trung tâm khác", "Không liên lạc được")

# Tên hiển thị tiếng Việt cho giao diện CRM
TEN_HIEN_THI = {
    "NguonLead": "Nguồn lead",
    "KenhTiepCan": "Kênh tiếp cận",
    "DaTungLaKhachHang": "Từng là khách hàng",
    "KhachHangQuayLai": "Khách hàng quay lại",
    "BandDiemHienTai": "Band điểm hiện tại",
    "MucTieuBandDiem": "Band điểm mục tiêu",
    "DaLamTestDauVao": "Đã làm test đầu vào",
    "DoiTuong": "Đối tượng",
    "Tuoi": "Tuổi",
    "SoNgayDenHanThi": "Số ngày đến hạn thi",
    "SoLanTuongTac": "Số lần tương tác",
    "SoNgayTuLanTuongTacGanNhat": "Ngày từ lần tương tác gần nhất",
    "SoNgayTuLanLienLacDuocGanNhat": "Ngày từ lần liên lạc được gần nhất",
    "SoLanKhongNgheMayLienTiep": "Số lần không nghe máy liên tiếp",
    FLAG_THIEU_BAND: "Thiếu band điểm hiện tại",
}


def dac_trung_lien_lac(tuong_tac, quan_sat, ngay_tao, chot=False):
    """Hai đặc trưng liên lạc của một lead tại thời điểm quan sát (cùng công thức với lớp nghiệp vụ C#).

    tuong_tac: danh sách (thời điểm, kết quả) đã sắp theo thời gian.
    chot = True với lead đã có kết quả: lần tương tác cuối cùng nếu là lần chốt (kết quả trong KET_QUA_CHOT) không được tính,
    vì đó chính là kết quả cần dự đoán; lúc dự đoán, lead đang xử lý chưa có lần chốt này.
    Trả về (SoNgayTuLanLienLacDuocGanNhat, SoLanKhongNgheMayLienTiep):
    - số ngày từ lần liên lạc được gần nhất (kết quả không thuộc KET_QUA_KHONG_LIEN_LAC); chưa liên lạc được lần nào thì tính từ ngày tạo lead;
    - số lần không liên lạc được liên tiếp tính từ lần tương tác gần nhất trở về trước.
    """
    ds = [(t, kq) for t, kq in tuong_tac if t <= quan_sat]
    if chot and ds and ds[-1][1] in KET_QUA_CHOT:
        ds = ds[:-1]
    lien_tiep = 0
    for _, kq in reversed(ds):
        if kq not in KET_QUA_KHONG_LIEN_LAC:
            break
        lien_tiep += 1
    duoc = [t for t, kq in ds if kq not in KET_QUA_KHONG_LIEN_LAC]
    moc = max(duoc) if duoc else ngay_tao
    return max(0, (pd.Timestamp(quan_sat).normalize() - pd.Timestamp(moc).normalize()).days), lien_tiep


def _co_khong(v):
    """Chuẩn hóa KhachHangQuayLai về "Có" / "Không" (nhận cả chuỗi Có/Không, bool, 0/1)."""
    if isinstance(v, str):
        return "Có" if v.strip().lower() in ("có", "co", "1", "true") else "Không"
    if v is None or (isinstance(v, float) and np.isnan(v)):
        return "Không"
    return "Có" if bool(v) else "Không"


def chuan_bi_dac_trung(df: pd.DataFrame) -> pd.DataFrame:
    """Nhận DataFrame có 14 cột FEATURES_RAW, trả về DataFrame 15 cột: đã capping và có thêm cờ ThieuBandDiemHienTai.

    Giữ nguyên logic của notebook (Phần 3.2) để huấn luyện và dự đoán không bị lệch nhau.
    """
    out = df[FEATURES_RAW].copy()
    for c in NUM_COLS + ["DaTungLaKhachHang", "DaLamTestDauVao"]:
        out[c] = pd.to_numeric(out[c], errors="coerce").astype(float)
    out["SoNgayDenHanThi"] = out["SoNgayDenHanThi"].clip(DEADLINE_MIN, DEADLINE_MAX)   # capping (mục 3.4.2.2)
    for c in ["SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuLanLienLacDuocGanNhat", "SoLanKhongNgheMayLienTiep"]:
        out[c] = out[c].clip(lower=0)                                                   # cột đếm / số ngày không âm
    out[FLAG_THIEU_BAND] = out["BandDiemHienTai"].isna().astype(int)                   # cờ thiếu band (mục 3.4.2.1)
    out["KhachHangQuayLai"] = out["KhachHangQuayLai"].map(_co_khong).astype(object)
    for c in CAT_COLS:
        out[c] = out[c].astype(object).where(out[c].notna(), np.nan)
    return out
