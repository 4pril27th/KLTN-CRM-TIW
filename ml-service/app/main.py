"""Dịch vụ dự đoán tỉ lệ chuyển đổi lead (mục 3.4.7 khóa luận) - FastAPI.

Endpoint chính:  POST /predict   (Bảng 3.45)
Phụ trợ:         POST /explain   (đóng góp của từng đặc trưng vào điểm của một lead, đơn vị điểm %: theo hệ số với Logistic Regression,
                                  theo đường đi trên cây với Decision Tree / Random Forest)
                 GET  /model-info, GET /health

Chạy:  .venv\\Scripts\\python.exe -m uvicorn app.main:app --port 8000
"""
import json
import logging
import os
from contextlib import asynccontextmanager
from pathlib import Path
from typing import Literal, Optional

import joblib
import numpy as np
import pandas as pd
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

from .features import CAT_COLS, TEN_HIEN_THI, chuan_bi_dac_trung

MODEL_DIR = Path(os.environ.get("TIW_MODEL_DIR", Path(__file__).resolve().parent.parent / "models"))
log = logging.getLogger("tiw.ml")
STATE: dict = {}


@asynccontextmanager
async def lifespan(_: FastAPI):
    STATE["model"] = joblib.load(MODEL_DIR / "mo_hinh_chuyen_doi.joblib")
    clf = STATE["model"].steps[-1][1]
    if hasattr(clf, "n_jobs"):
        clf.n_jobs = 1          # mỗi request chỉ vài trăm lead: chạy tuần tự nhanh hơn khởi động nhiều luồng
    with open(MODEL_DIR / "cau_hinh_mo_hinh.json", encoding="utf-8") as f:
        STATE["cfg"] = json.load(f)
    log.info("Đã nạp mô hình %s (%s)", STATE["cfg"]["mo_hinh"], STATE["cfg"]["phien_ban"])
    yield
    STATE.clear()


app = FastAPI(title="TIW CRM - Dịch vụ dự đoán chuyển đổi lead", version="1.0", lifespan=lifespan)


class LeadFeatures(BaseModel):
    """Bản ghi ChiTietLead gồm 15 đặc trưng gốc (FEATURES_RAW). Trường không có giá trị mặc định là bắt buộc."""
    MaLead: str = Field(..., max_length=10)
    NguonLead: str = Field(..., min_length=1, max_length=30)
    KenhTiepCan: Optional[str] = Field(None, max_length=30)
    DaTungLaKhachHang: int = Field(..., ge=0, le=1)
    KhachHangQuayLai: Literal["Có", "Không"]
    BandDiemHienTai: Optional[float] = Field(None, ge=0, le=9)
    MucTieuBandDiem: Optional[float] = Field(None, ge=0, le=9)
    DaLamTestDauVao: int = Field(..., ge=0, le=1)
    DoiTuong: Literal["Học sinh", "Sinh viên", "Người đi làm"]
    Tuoi: Optional[float] = Field(None, ge=0, le=120)
    SoNgayDenHanThi: Optional[float] = None
    SoLanTuongTac: int = Field(..., ge=0)
    SoNgayTuLanTuongTacGanNhat: Optional[float] = Field(None, ge=0)
    SoNgayTuLanLienLacDuocGanNhat: int = Field(..., ge=0)
    SoLanKhongNgheMayLienTiep: int = Field(..., ge=0)
    SoNgayTuKhiTaoLead: int = Field(..., ge=0)


class PredictRequest(BaseModel):
    leads: list[LeadFeatures] = Field(..., min_length=1, max_length=10000)


class KetQuaLead(BaseModel):
    MaLead: str
    XacSuatChuyenDoi: float = Field(..., description="Xác suất chuyển đổi, thang 0 - 100")
    UuTien: bool = Field(..., description="True nếu xác suất >= ngưỡng phân loại của mô hình")


class PredictResponse(BaseModel):
    PhienBanModel: str
    NguongPhanLoai: float
    KetQua: list[KetQuaLead]


def _to_frame(leads: list[LeadFeatures]) -> pd.DataFrame:
    df = pd.DataFrame([l.model_dump() for l in leads])
    return chuan_bi_dac_trung(df)[STATE["cfg"]["dac_trung_dua_vao_mo_hinh"]]


@app.get("/health")
def health():
    return {"status": "ok", "model_loaded": "model" in STATE}


@app.get("/model-info")
def model_info():
    cfg = STATE["cfg"]
    keys = ["phien_ban", "mo_hinh", "sieu_tham_so", "nguong_phan_loai", "knn_k", "dac_trung_dau_vao_api",
            "dac_trung_dua_vao_mo_hinh", "dac_trung_bi_loai", "chia_tap", "hieu_suat_kiem_dinh",
            "hieu_suat_kiem_tra_nguong_0_5", "hieu_suat_mo_hinh_chon_kiem_tra", "permutation_importance",
            "thoi_diem_huan_luyen", "ghi_chu"]
    return {k: cfg.get(k) for k in keys}


@app.post("/predict", response_model=PredictResponse)
def predict(req: PredictRequest):
    cfg = STATE["cfg"]
    try:
        proba = STATE["model"].predict_proba(_to_frame(req.leads))[:, 1]
    except Exception as ex:  # lỗi bất thường của mô hình -> 500 có thông điệp rõ ràng
        log.exception("Lỗi khi dự đoán")
        raise HTTPException(status_code=500, detail=f"Lỗi khi chạy mô hình: {ex}") from ex
    nguong = float(cfg["nguong_phan_loai"])
    return PredictResponse(
        PhienBanModel=cfg["phien_ban"], NguongPhanLoai=round(nguong, 4),
        KetQua=[KetQuaLead(MaLead=l.MaLead, XacSuatChuyenDoi=round(float(p) * 100, 2), UuTien=bool(p >= nguong))
                for l, p in zip(req.leads, proba)])


def _gop_theo_dac_trung(names, values):
    """Cộng đóng góp của các cột One-Hot về đặc trưng gốc, sắp theo độ lớn giảm dần."""
    tong: dict[str, float] = {}
    for name, v in zip(names, values):
        goc = next((c for c in CAT_COLS if name.startswith(c + "_")), name)
        tong[goc] = tong.get(goc, 0.0) + float(v)
    return sorted(({"dac_trung": k, "ten": TEN_HIEN_THI.get(k, k), "dong_gop": round(v, 4)}
                   for k, v in tong.items() if abs(v) > 1e-9), key=lambda r: -abs(r["dong_gop"]))


def _dong_gop_cay(cay_list, z):
    """Đóng góp theo đường đi trên cây (phân rã kiểu treeinterpreter): mỗi lần rẽ nhánh làm xác suất lớp "chuyển đổi"
    thay đổi một lượng, lượng đó được tính cho đặc trưng dùng để rẽ nhánh. Gốc + tổng đóng góp = xác suất của mô hình."""
    dong_gop = np.zeros(len(z))
    goc = 0.0
    for cay in cay_list:
        t = cay.tree_
        p = t.value[:, 0, :] / t.value[:, 0, :].sum(axis=1, keepdims=True)
        nut = 0
        goc += p[0, 1]
        while t.children_left[nut] != -1:
            f = t.feature[nut]
            con = t.children_left[nut] if z[f] <= t.threshold[nut] else t.children_right[nut]
            dong_gop[f] += p[con, 1] - p[nut, 1]
            nut = con
    return goc / len(cay_list), dong_gop / len(cay_list)


def _trung_binh_huan_luyen(model):
    """Giá trị trung bình của từng cột (sau chuẩn hóa, mã hóa) trên tập huấn luyện, lấy từ dữ liệu KNNImputer đã học."""
    if "z_tb" not in STATE:
        STATE["z_tb"] = np.nanmean(np.asarray(model.named_steps["imp"]._fit_X, dtype=float), axis=0)
    return STATE["z_tb"]


def _dong_gop_tuyen_tinh(clf, z, z_tb):
    """Đóng góp (theo xác suất) của từng cột với Logistic Regression, so với lead trung bình của tập huấn luyện.
    c_i = hệ số_i x (z_i - trung bình_i) là đóng góp theo log-odds; chênh lệch xác suất p - p_nền được chia cho các cột
    theo tỉ lệ c_i. Tỉ số (p - p_nền) / tổng c_i là độ dốc trung bình của hàm sigmoid trên đoạn đó (luôn dương, <= 0,25),
    nên mỗi đóng góp giữ đúng dấu của c_i và các đóng góp cộng lại đúng bằng p - p_nền."""
    coef = clf.coef_.ravel()
    sig = lambda x: 1.0 / (1.0 + np.exp(-x))
    nen = float(clf.intercept_[0] + np.dot(coef, z_tb))
    c = coef * (z - z_tb)
    p0, p = sig(nen), sig(nen + c.sum())
    doc = (p - p0) / c.sum() if abs(c.sum()) > 1e-12 else p0 * (1 - p0)
    return p0, p, c * doc


@app.post("/explain")
def explain(lead: LeadFeatures):
    """Đóng góp của từng đặc trưng vào điểm của MỘT lead, đơn vị điểm phần trăm xác suất (gốc + tổng đóng góp = điểm dự đoán).
    - Logistic Regression (mô hình đang triển khai): so với "lead trung bình" của tập huấn luyện, xem _dong_gop_tuyen_tinh.
    - Decision Tree / Random Forest: đóng góp theo đường đi trên (các) cây."""
    model = STATE["model"]
    clf = model.named_steps["clf"]
    X = _to_frame([lead])
    z = np.asarray(model[:-2].transform(X)[0], dtype=float)      # sau chuẩn hóa, mã hóa + KNN điền
    names = [t.split("__", 1)[1] for t in model[:-2].get_feature_names_out()]
    if hasattr(clf, "estimators_") or hasattr(clf, "tree_"):
        cay = list(clf.estimators_) if hasattr(clf, "estimators_") else [clf]
        goc, dg = _dong_gop_cay(cay, z.astype(np.float32))
        return {"ho_tro": True, "don_vi": "điểm %", "phuong_phap": "duong_di_cay", "goc": round(goc * 100, 2),
                "xac_suat": round((goc + dg.sum()) * 100, 2), "dong_gop": _gop_theo_dac_trung(names, dg * 100)}
    if hasattr(clf, "coef_"):
        goc, p, dg = _dong_gop_tuyen_tinh(clf, z, _trung_binh_huan_luyen(model))
        return {"ho_tro": True, "don_vi": "điểm %", "phuong_phap": "he_so_tuyen_tinh", "goc": round(goc * 100, 2),
                "xac_suat": round(p * 100, 2), "dong_gop": _gop_theo_dac_trung(names, dg * 100)}
    return {"ho_tro": False, "dong_gop": []}
