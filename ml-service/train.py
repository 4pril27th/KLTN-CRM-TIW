"""Huấn luyện mô hình dự đoán tỉ lệ chuyển đổi lead - tái hiện ĐÚNG pipeline trong notebook
`notebooks/KLTN_mo_hinh_du_doan_chuyen_doi.ipynb` (mục 3.4 khóa luận) dưới dạng script để chạy lại được.

Chạy:  .venv\\Scripts\\python.exe train.py [--data data/Du_lieu_mo_phong_lead_TIW.xlsx]
Kết quả: models/mo_hinh_chuyen_doi.joblib + models/cau_hinh_mo_hinh.json
"""
import argparse
import json
import sys
import warnings
from datetime import datetime
from pathlib import Path

import joblib
import numpy as np
import pandas as pd
from imblearn.over_sampling import SMOTENC
from imblearn.pipeline import Pipeline as ImbPipeline
from sklearn.compose import ColumnTransformer
from sklearn.ensemble import RandomForestClassifier
from sklearn.feature_selection import mutual_info_classif
from sklearn.impute import KNNImputer, SimpleImputer
from sklearn.inspection import permutation_importance
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import (accuracy_score, f1_score, precision_recall_curve, precision_score,
                             recall_score, roc_auc_score)
from sklearn.model_selection import ParameterGrid
from sklearn.pipeline import Pipeline as SkPipeline
from sklearn.preprocessing import OneHotEncoder, OrdinalEncoder, StandardScaler
from sklearn.tree import DecisionTreeClassifier
from xgboost import XGBClassifier

from app.features import (BIN_COLS, CAT_COLS, DEADLINE_MAX, DEADLINE_MIN, FEATURES_MODEL, FEATURES_RAW,
                          FLAG_THIEU_BAND, LOAI_KHOI_MO_HINH, NUM_COLS, ORD_CATEGORIES, ORD_COLS, PRECISION_FLOOR_FACTOR,
                          RANDOM_STATE, TARGET, TARGET_RECALL, TEN_HIEN_THI, TRAIN_RATIO, VAL_RATIO, chuan_bi_dac_trung,
                          dac_trung_lien_lac)

warnings.filterwarnings("ignore")
sys.stdout.reconfigure(encoding="utf-8")   # in được tiếng Việt trên console Windows
BASE = Path(__file__).resolve().parent
# phiên bản mô hình = tên viết tắt của mô hình được chọn + số phiên bản dữ liệu huấn luyện
# (v1.0: 1 cơ sở; v2.0: 3 cơ sở, lịch sử chăm sóc theo quy định không quá 3 ngày chưa liên hệ;
#  dữ liệu giảm còn tối đa 8 lần tương tác/lead vẫn cho đúng mô hình này vì SoLanTuongTac không đưa vào mô hình;
#  v2.1: cùng dữ liệu v2.0, bỏ SoNgayTuKhiTaoLead do lệch thời điểm huấn luyện - dự đoán;
#  v3.0: thêm KhachHangQuayLai, SoNgayTuLanLienLacDuocGanNhat, SoLanKhongNgheMayLienTiep; bỏ SoNgayTuLanTuongTacGanNhat khỏi mô hình;
#  SoNgayTuKhiTaoLead không còn là đặc trưng ứng viên nên SoLanTuongTac được loại vì cùng lý do lệch thời điểm, mô hình giữ nguyên)
VIET_TAT = {"Logistic Regression": "LogReg", "Decision Tree": "DTree", "Random Forest": "RF", "XGBoost": "XGB"}
PHIEN_BAN_DU_LIEU = "v3.0"


def log(msg):
    print(msg, flush=True)


def main(data_path: Path, out_dir: Path):
    # ---------------- Phần 1: tải dữ liệu, xác định nhãn ----------------
    sheets = pd.read_excel(data_path, sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
    lead, chitiet, lichsu = sheets["Lead"], sheets["ChiTietLead"], sheets["LichSuChamSoc"]
    nhan = {"Đã chuyển đổi": 1, "Rời bỏ": 0}
    df_all = chitiet.merge(lead[["MaLead", "TrangThaiPipeline", "NgayTao", "NgaySinh", "ThoiHanThi", "MaKhachHang"]],
                           on="MaLead", how="left")
    df_all[TARGET] = df_all["TrangThaiPipeline"].map(nhan)
    df_raw = df_all.dropna(subset=[TARGET]).copy()
    df_raw[TARGET] = df_raw[TARGET].astype(int)
    log(f"Lead đã có nhãn: {len(df_raw):,} | tỉ lệ chuyển đổi {df_raw[TARGET].mean():.1%}")

    # ---------------- Phần 3: feature engineering ----------------
    ls = lichsu.merge(df_raw[["MaLead", "NgayCapNhat"]], on="MaLead")
    ls = ls[ls["NgayTuongTac"] <= ls["NgayCapNhat"]]
    agg = ls.groupby("MaLead")["NgayTuongTac"].agg(so_lan="count", gan_nhat="max")
    obs = df_raw["NgayCapNhat"].dt.normalize()
    tinh = pd.DataFrame(index=df_raw.index)
    tinh["DaTungLaKhachHang"] = df_raw["MaKhachHang"].notna().astype(int)
    tinh["Tuoi"] = np.floor((df_raw["NgayCapNhat"] - df_raw["NgaySinh"]).dt.days / 365.25)
    tinh["SoNgayDenHanThi"] = (df_raw["ThoiHanThi"].dt.normalize() - df_raw["NgayTao"].dt.normalize()).dt.days
    tinh["SoLanTuongTac"] = df_raw["MaLead"].map(agg["so_lan"]).fillna(0)
    tinh["SoNgayTuLanTuongTacGanNhat"] = (obs - df_raw["MaLead"].map(agg["gan_nhat"]).dt.normalize()).dt.days
    # đặc trưng liên lạc: không tính lần tương tác chốt kết quả (app/features.py::dac_trung_lien_lac)
    lich = lichsu.sort_values(["MaLead", "NgayTuongTac", "MaLichSu"])
    theo_lead = {k: list(zip(g["NgayTuongTac"], g["KetQua"])) for k, g in lich.groupby("MaLead")}
    lien_lac = [dac_trung_lien_lac(theo_lead.get(m, []), q, t, chot=True)
                for m, q, t in zip(df_raw["MaLead"], df_raw["NgayCapNhat"], df_raw["NgayTao"])]
    tinh["SoNgayTuLanLienLacDuocGanNhat"] = [a for a, _ in lien_lac]
    tinh["SoLanKhongNgheMayLienTiep"] = [b for _, b in lien_lac]
    lech = {c: int((tinh[c].astype(float).fillna(-999) != df_raw[c].astype(float).fillna(-999)).sum()) for c in tinh.columns}
    log(f"Số dòng lệch giữa đặc trưng tính lại và ChiTietLead: {lech}")

    nguon = df_raw[["NguonLead", "KenhTiepCan", "DoiTuong", "BandDiemHienTai", "MucTieuBandDiem", "DaLamTestDauVao",
                    "KhachHangQuayLai"]].join(tinh)
    data = chuan_bi_dac_trung(nguon)
    data["NgayTao"] = df_raw["NgayTao"].values
    data[TARGET] = df_raw[TARGET].values

    # ---------------- Phần 4: chia theo thời gian ----------------
    data = data.sort_values("NgayTao").reset_index(drop=True)
    n = len(data)
    n_train, n_val = int(n * TRAIN_RATIO), int(n * VAL_RATIO)
    train, val, test = data.iloc[:n_train], data.iloc[n_train:n_train + n_val], data.iloc[n_train + n_val:]
    X_train, y_train = train[FEATURES_MODEL], train[TARGET]
    X_val, y_val = val[FEATURES_MODEL], val[TARGET]
    X_test, y_test = test[FEATURES_MODEL], test[TARGET]
    tom_tat_tap = {}
    for ten, d in (("train", train), ("val", val), ("test", test)):
        tom_tat_tap[ten] = {"so_lead": len(d), "tu_ngay": str(d["NgayTao"].min().date()), "den_ngay": str(d["NgayTao"].max().date()),
                            "so_chuyen_doi": int(d[TARGET].sum()), "ti_le": round(float(d[TARGET].mean()), 4)}
    log(f"Chia tập: {tom_tat_tap}")

    # ---------------- Phần 5: lựa chọn đặc trưng (chỉ trên tập train) ----------------
    oh_tmp = OneHotEncoder(handle_unknown="ignore", sparse_output=False)
    oh_arr = oh_tmp.fit_transform(train[CAT_COLS].fillna("Không xác định"))
    oh_names = oh_tmp.get_feature_names_out(CAT_COLS)
    ord_tmp = OrdinalEncoder(categories=ORD_CATEGORIES).fit(train[ORD_COLS])
    ord_arr = ord_tmp.transform(train[ORD_COLS])
    train_enc = pd.concat([train[NUM_COLS + BIN_COLS].reset_index(drop=True), pd.DataFrame(ord_arr, columns=ORD_COLS),
                           pd.DataFrame(oh_arr, columns=oh_names)], axis=1)
    nhom_goc = {c: c for c in NUM_COLS + BIN_COLS + ORD_COLS}
    nhom_goc.update({nm: next(c for c in CAT_COLS if nm.startswith(c + "_")) for nm in oh_names})
    corr = train_enc.corr()
    cols = list(train_enc.columns)
    cap_cao = [(a, b, round(float(corr.loc[a, b]), 2)) for i, a in enumerate(cols) for b in cols[i + 1:]
               if nhom_goc[a] != nhom_goc[b] and abs(corr.loc[a, b]) > 0.8]
    cap_xet = [p for p in cap_cao if FLAG_THIEU_BAND not in p[:2]]

    knn_k_tmp = 5
    X_mi = X_train.copy()
    _sc = StandardScaler().fit(X_train[NUM_COLS])
    _M = np.hstack([_sc.transform(X_train[NUM_COLS]), X_train[BIN_COLS].values, ord_arr, oh_arr])
    _M = KNNImputer(n_neighbors=knn_k_tmp, weights="distance").fit_transform(_M)
    X_mi[NUM_COLS] = _M[:, :len(NUM_COLS)]
    X_mi[ORD_COLS] = ord_arr
    for c in CAT_COLS:
        X_mi[c] = X_mi[c].fillna("Không xác định").astype("category").cat.codes
    roi_rac = [c in CAT_COLS + BIN_COLS + ORD_COLS for c in X_mi.columns]
    mi = pd.Series(mutual_info_classif(X_mi, y_train, discrete_features=roi_rac, random_state=RANDOM_STATE), index=X_mi.columns)

    to_drop = set()
    for a, b, _ in cap_xet:
        va, vb = nhom_goc[a], nhom_goc[b]
        to_drop.add(va if mi[va] < mi[vb] else vb)
    ly_do_loai = {c: "tương quan cao (|r| > 0,8), information gain thấp hơn" for c in to_drop}
    # loại thêm đặc trưng không đưa vào mô hình (lệch thời điểm / không phân biệt liên lạc được - xem LOAI_KHOI_MO_HINH)
    for c, ly_do in LOAI_KHOI_MO_HINH.items():
        to_drop.add(c)
        ly_do_loai[c] = ly_do
    log(f"Loại thêm (không đưa vào mô hình): {list(LOAI_KHOI_MO_HINH)}")
    features_final = [c for c in FEATURES_MODEL if c not in to_drop]
    num_used = [c for c in NUM_COLS if c in features_final]
    bin_used = [c for c in BIN_COLS if c in features_final]
    ord_used = [c for c in ORD_COLS if c in features_final]
    cat_used = [c for c in CAT_COLS if c in features_final]
    X_train, X_val, X_test = X_train[features_final], X_val[features_final], X_test[features_final]
    log(f"Cặp tương quan cao: {cap_cao} -> loại {sorted(to_drop)}; dùng {len(features_final)} đặc trưng")

    # ---------------- Phần 6: pipeline tiền xử lý + SMOTE-NC ----------------
    def build_encoder():
        return ColumnTransformer([
            ("num", StandardScaler(), num_used),
            ("bin", "passthrough", bin_used),
            ("ord", OrdinalEncoder(categories=[ORD_CATEGORIES[ORD_COLS.index(c)] for c in ord_used]), ord_used),
            ("cat", SkPipeline([("imp", SimpleImputer(strategy="constant", fill_value="Không xác định")),
                                ("oh", OneHotEncoder(handle_unknown="ignore", sparse_output=False))]), cat_used),
        ])

    # 6.2 chọn số láng giềng k bằng kiểm tra masking (không dùng nhãn)
    M = build_encoder().fit(X_train).transform(X_train)
    cot_thieu = [j for j in range(len(num_used)) if np.isnan(M[:, j]).any()]

    def mae_masking(j, imputer, ti_le=0.2, so_lan=5):
        sai_so = []
        for r in range(so_lan):
            rng = np.random.default_rng(RANDOM_STATE + r)
            co = np.where(~np.isnan(M[:, j]))[0]
            chon = rng.choice(co, size=int(ti_le * len(co)), replace=False)
            Mg = M.copy(); that = M[chon, j].copy(); Mg[chon, j] = np.nan
            sai_so.append(np.abs(imputer.fit_transform(Mg)[chon, j] - that).mean())
        return float(np.mean(sai_so))

    ket_qua_k = {k: float(np.mean([mae_masking(j, KNNImputer(n_neighbors=k, weights="distance")) for j in cot_thieu]))
                 for k in (3, 5, 10, 20)}
    knn_k = min(ket_qua_k, key=ket_qua_k.get)
    log(f"Sai số masking theo k: { {k: round(v, 3) for k, v in ket_qua_k.items()} } -> KNN_K = {knn_k}")

    def build_pipeline(clf, seed=RANDOM_STATE):
        pre = SkPipeline([("enc", build_encoder()), ("imp", KNNImputer(n_neighbors=knn_k, weights="distance"))])
        pre.fit(X_train)
        width = len(pre.get_feature_names_out())
        cat_idx = list(range(len(num_used), width))
        return ImbPipeline(pre.steps + [("smote", SMOTENC(categorical_features=cat_idx, random_state=seed)), ("clf", clf)])

    # ---------------- Phần 7: Grid Search trên tập kiểm định ----------------
    models = {
        "Logistic Regression": (LogisticRegression, dict(max_iter=2000, solver="liblinear", random_state=RANDOM_STATE),
                                {"C": [0.01, 0.1, 1, 10], "penalty": ["l1", "l2"]}),
        "Decision Tree": (DecisionTreeClassifier, dict(random_state=RANDOM_STATE),
                          {"max_depth": [3, 4, 5, 6, 8], "min_samples_split": [10, 20, 50], "min_samples_leaf": [5, 10, 20]}),
        "Random Forest": (RandomForestClassifier, dict(random_state=RANDOM_STATE, n_jobs=-1),
                          {"n_estimators": [100, 200, 300], "max_depth": [4, 6, 8], "max_features": ["sqrt", 0.5]}),
        "XGBoost": (XGBClassifier, dict(random_state=RANDOM_STATE, eval_metric="logloss", n_jobs=-1, tree_method="hist"),
                    {"n_estimators": [100, 200, 300], "max_depth": [2, 3, 4], "learning_rate": [0.03, 0.1], "subsample": [0.7, 0.9]}),
    }

    def danh_gia(y_true, proba, thr=0.5):
        pred = (proba >= thr).astype(int)
        return {"Accuracy": accuracy_score(y_true, pred), "Precision": precision_score(y_true, pred, zero_division=0),
                "Recall": recall_score(y_true, pred), "F1": f1_score(y_true, pred), "AUC": roc_auc_score(y_true, proba)}

    san_precision = PRECISION_FLOOR_FACTOR * y_val.mean()
    best_params, bang_val, best_models, bang_overfit = {}, {}, {}, {}
    for ten, (cls, co_dinh, luoi) in models.items():
        rows = []
        for params in ParameterGrid(luoi):
            pipe = build_pipeline(cls(**co_dinh, **params)).fit(X_train, y_train)
            rows.append({"params": params, **danh_gia(y_val, pipe.predict_proba(X_val)[:, 1])})
        df = pd.DataFrame(rows)
        hop_le = df[df["Precision"] >= san_precision]
        if hop_le.empty:
            hop_le = df
        i = hop_le.sort_values(["Recall", "AUC"], ascending=False).index[0]
        best_params[ten] = df.loc[i, "params"]
        bang_val[ten] = {k: round(float(df.loc[i, k]), 4) for k in ["Accuracy", "Precision", "Recall", "F1", "AUC"]}
        best_models[ten] = build_pipeline(cls(**co_dinh, **best_params[ten])).fit(X_train, y_train)
        auc_tr = roc_auc_score(y_train, best_models[ten].predict_proba(X_train)[:, 1])
        bang_overfit[ten] = {"AUC_train": round(float(auc_tr), 4), "AUC_val": bang_val[ten]["AUC"]}
        log(f"{ten}: {len(df)} tổ hợp | tốt nhất {best_params[ten]} | kiểm định {bang_val[ten]}")

    # ---------------- Phần 8: đánh giá tập kiểm tra, chọn mô hình + ngưỡng trên tập kiểm định ----------------
    bang_test = {ten: {k: round(float(v), 4) for k, v in danh_gia(y_test, m.predict_proba(X_test)[:, 1]).items()}
                 for ten, m in best_models.items()}
    xep = sorted(bang_val, key=lambda t: (bang_val[t]["Precision"] >= san_precision, bang_val[t]["Recall"], bang_val[t]["AUC"]), reverse=True)
    ten_chon = xep[0]
    mo_hinh = best_models[ten_chon]
    p_val = mo_hinh.predict_proba(X_val)[:, 1]
    prec, rec, thr = precision_recall_curve(y_val, p_val)
    ung_vien = np.where(rec[:-1] >= TARGET_RECALL)[0]
    nguong = float(thr[ung_vien[np.argmax(prec[:-1][ung_vien])]]) if len(ung_vien) else 0.5
    p_test = mo_hinh.predict_proba(X_test)[:, 1]
    ket_qua_chon = {"nguong_0_5": {k: round(float(v), 4) for k, v in danh_gia(y_test, p_test, 0.5).items()},
                    "nguong_da_chon": {k: round(float(v), 4) for k, v in danh_gia(y_test, p_test, nguong).items()}}
    log(f"Mô hình được chọn: {ten_chon} | ngưỡng {nguong:.4f} | tập kiểm tra {ket_qua_chon}")
    log(f"Bảng tập kiểm tra (ngưỡng 0,5): {bang_test}")

    # ---------------- Phần 9: mức độ quan trọng của đặc trưng ----------------
    pi = permutation_importance(mo_hinh, X_val, y_val, scoring="roc_auc", n_repeats=30, random_state=RANDOM_STATE)
    perm = sorted(({"dac_trung": c, "ten": TEN_HIEN_THI.get(c, c), "gia_tri": round(float(v), 4)}
                   for c, v in zip(X_val.columns, pi.importances_mean)), key=lambda r: -r["gia_tri"])
    clf = mo_hinh.named_steps["clf"]
    ten_cot = [t.split("__", 1)[1] for t in mo_hinh[:-2].get_feature_names_out()]
    he_so = {}
    if hasattr(clf, "coef_"):
        he_so = {t: round(float(h), 4) for t, h in zip(ten_cot, clf.coef_.ravel())}

    # ---------------- Phần 10: lưu mô hình ----------------
    out_dir.mkdir(parents=True, exist_ok=True)
    joblib.dump(mo_hinh, out_dir / "mo_hinh_chuyen_doi.joblib")
    cau_hinh = {
        "phien_ban": f"{VIET_TAT[ten_chon]}-{PHIEN_BAN_DU_LIEU}",
        "mo_hinh": ten_chon,
        "sieu_tham_so": {k: (v.item() if hasattr(v, "item") else v) for k, v in best_params[ten_chon].items()},
        "nguong_phan_loai": nguong,
        "knn_k": knn_k,
        "dac_trung_dau_vao_api": FEATURES_RAW,
        "dac_trung_dua_vao_mo_hinh": features_final,
        "dac_trung_bi_loai": sorted(to_drop),
        "ly_do_loai": {c: ly_do_loai[c] for c in sorted(to_drop)},
        "deadline_cap": [DEADLINE_MIN, DEADLINE_MAX],
        "chia_tap": tom_tat_tap,
        "hieu_suat_kiem_dinh": bang_val,
        "hieu_suat_kiem_tra_nguong_0_5": bang_test,
        "hieu_suat_mo_hinh_chon_kiem_tra": ket_qua_chon,
        "auc_train_vs_val": bang_overfit,
        "permutation_importance": perm,
        "he_so_logistic": he_so,
        "ten_cot_sau_tien_xu_ly": ten_cot,
        "thoi_diem_huan_luyen": datetime.now().isoformat(timespec="seconds"),
        "ghi_chu": "Huấn luyện trên dữ liệu MÔ PHỎNG, chỉ dùng để kiểm tra quy trình.",
    }
    with open(out_dir / "cau_hinh_mo_hinh.json", "w", encoding="utf-8") as f:
        json.dump(cau_hinh, f, ensure_ascii=False, indent=2)
    log(f"Đã lưu mô hình vào {out_dir}")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--data", default=str(BASE / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx"))
    ap.add_argument("--out", default=str(BASE / "models"))
    a = ap.parse_args()
    main(Path(a.data), Path(a.out))
