"""Dịch vụ dự đoán tỉ lệ chuyển đổi lead (mục 3.4.7 khóa luận) - FastAPI.

Endpoint chính:  POST /predict   (Bảng 3.42)
Phụ trợ:         POST /explain   (đóng góp của từng đặc trưng vào điểm của một lead - chỉ với mô hình tuyến tính)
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
    with open(MODEL_DIR / "cau_hinh_mo_hinh.json", encoding="utf-8") as f:
        STATE["cfg"] = json.load(f)
    log.info("Đã nạp mô hình %s (%s)", STATE["cfg"]["mo_hinh"], STATE["cfg"]["phien_ban"])
    yield
    STATE.clear()


app = FastAPI(title="TIW CRM - Dịch vụ dự đoán chuyển đổi lead", version="1.0", lifespan=lifespan)


class LeadFeatures(BaseModel):
    """Bản ghi ChiTietLead gồm 12 đặc trưng gốc (FEATURES_RAW). Trường không có giá trị mặc định là bắt buộc."""
    MaLead: str = Field(..., max_length=10)
    NguonLead: str = Field(..., min_length=1, max_length=30)
    KenhTiepCan: Optional[str] = Field(None, max_length=30)
    DaTungLaKhachHang: int = Field(..., ge=0, le=1)
    BandDiemHienTai: Optional[float] = Field(None, ge=0, le=9)
    MucTieuBandDiem: Optional[float] = Field(None, ge=0, le=9)
    DaLamTestDauVao: int = Field(..., ge=0, le=1)
    DoiTuong: Literal["Học sinh", "Sinh viên", "Người đi làm"]
    Tuoi: Optional[float] = Field(None, ge=0, le=120)
    SoNgayDenHanThi: Optional[float] = None
    SoLanTuongTac: int = Field(..., ge=0)
    SoNgayTuLanTuongTacGanNhat: Optional[float] = Field(None, ge=0)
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


@app.post("/explain")
def explain(lead: LeadFeatures):
    """Đóng góp (log-odds) của từng đặc trưng vào điểm của MỘT lead: hệ số x giá trị đã chuẩn hóa.
    Chỉ có nghĩa với mô hình tuyến tính (Logistic Regression - mô hình đang triển khai)."""
    model, cfg = STATE["model"], STATE["cfg"]
    clf = model.named_steps["clf"]
    if not hasattr(clf, "coef_"):
        return {"ho_tro": False, "dong_gop": []}
    X = _to_frame([lead])
    z = model[:-2].transform(X)[0]                    # sau chuẩn hóa + KNN điền
    coef = clf.coef_.ravel()
    names = [t.split("__", 1)[1] for t in model[:-2].get_feature_names_out()]
    tong: dict[str, float] = {}
    for name, h, v in zip(names, coef, z):
        goc = next((c for c in CAT_COLS if name.startswith(c + "_")), name)
        tong[goc] = tong.get(goc, 0.0) + float(h * v)
    dong_gop = sorted(({"dac_trung": k, "ten": TEN_HIEN_THI.get(k, k), "dong_gop": round(v, 4)}
                       for k, v in tong.items() if abs(v) > 1e-9), key=lambda r: -abs(r["dong_gop"]))
    log_odds = float(clf.intercept_[0] + np.dot(coef, z))
    return {"ho_tro": True, "he_so_chan": round(float(clf.intercept_[0]), 4), "log_odds": round(log_odds, 4),
            "xac_suat": round(100 / (1 + np.exp(-log_odds)), 2), "dong_gop": dong_gop}
