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

# 12 đặc trưng gốc lấy từ bảng ChiTietLead (mục 3.4.1.2)
FEATURES_RAW = ["NguonLead", "KenhTiepCan", "DaTungLaKhachHang", "BandDiemHienTai", "MucTieuBandDiem",
                "DaLamTestDauVao", "DoiTuong", "Tuoi", "SoNgayDenHanThi", "SoLanTuongTac",
                "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead"]

# Cờ đánh dấu band điểm bị thiếu (mục 3.4.2.1): 1 nếu BandDiemHienTai là NULL, 0 nếu có điểm
FLAG_THIEU_BAND = "ThieuBandDiemHienTai"

NUM_COLS = ["BandDiemHienTai", "MucTieuBandDiem", "Tuoi", "SoNgayDenHanThi",
            "SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead"]
BIN_COLS = ["DaTungLaKhachHang", "DaLamTestDauVao", FLAG_THIEU_BAND]
CAT_COLS = ["NguonLead", "KenhTiepCan", "DoiTuong"]
TARGET = "ChuyenDoi"
FEATURES_MODEL = FEATURES_RAW + [FLAG_THIEU_BAND]

# Đặc trưng bị loại vì lệch thời điểm giữa huấn luyện và dự đoán (training-serving skew):
# - khi huấn luyện, mẫu là lead đã kết thúc nên SoNgayTuKhiTaoLead = số ngày từ khi tạo đến khi CHỐT kết quả
#   (cả vòng đời lead); lead rời bỏ sớm có giá trị rất nhỏ nên mô hình học "giá trị nhỏ = khó chuyển đổi";
# - khi dự đoán, lead đang xử lý có SoNgayTuKhiTaoLead = tuổi HIỆN TẠI của lead, nên lead vừa tạo bị trừ điểm
#   rất nặng dù chưa có kết quả gì (ngược logic nghiệp vụ).
# API vẫn nhận đủ 12 đặc trưng, chỉ không đưa cột này vào mô hình.
LOAI_LECH_THOI_DIEM = ["SoNgayTuKhiTaoLead"]

# Tên hiển thị tiếng Việt cho giao diện CRM
TEN_HIEN_THI = {
    "NguonLead": "Nguồn lead",
    "KenhTiepCan": "Kênh tiếp cận",
    "DaTungLaKhachHang": "Từng là khách hàng",
    "BandDiemHienTai": "Band điểm hiện tại",
    "MucTieuBandDiem": "Band điểm mục tiêu",
    "DaLamTestDauVao": "Đã làm test đầu vào",
    "DoiTuong": "Đối tượng",
    "Tuoi": "Tuổi",
    "SoNgayDenHanThi": "Số ngày đến hạn thi",
    "SoLanTuongTac": "Số lần tương tác",
    "SoNgayTuLanTuongTacGanNhat": "Ngày từ lần tương tác gần nhất",
    "SoNgayTuKhiTaoLead": "Ngày từ khi tạo lead",
    FLAG_THIEU_BAND: "Thiếu band điểm hiện tại",
}


def chuan_bi_dac_trung(df: pd.DataFrame) -> pd.DataFrame:
    """Nhận DataFrame có 12 cột FEATURES_RAW, trả về DataFrame 13 cột: đã capping và có thêm cờ ThieuBandDiemHienTai.

    Giữ nguyên logic của notebook (Phần 3.2) để huấn luyện và dự đoán không bị lệch nhau.
    """
    out = df[FEATURES_RAW].copy()
    for c in NUM_COLS + ["DaTungLaKhachHang", "DaLamTestDauVao"]:
        out[c] = pd.to_numeric(out[c], errors="coerce").astype(float)
    out["SoNgayDenHanThi"] = out["SoNgayDenHanThi"].clip(DEADLINE_MIN, DEADLINE_MAX)   # capping (mục 3.4.2.2)
    out[FLAG_THIEU_BAND] = out["BandDiemHienTai"].isna().astype(int)                   # cờ thiếu band (mục 3.4.2.1)
    for c in CAT_COLS:
        out[c] = out[c].astype(object).where(out[c].notna(), np.nan)
    return out
