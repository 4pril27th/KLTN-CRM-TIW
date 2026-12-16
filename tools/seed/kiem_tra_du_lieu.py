"""Đối chiếu dữ liệu TRONG CSDL TIW_CRM với file Excel gốc và với mô hình đã huấn luyện.

Kiểm tra:
 1. 7.350 lead của file Excel (3 cơ sở) có trong CSDL (LD00001-LD07350) với cùng ngày tạo, ngày sinh, hạn thi, tư vấn viên, cơ sở, khách hàng cũ.
 2. Lead ĐÃ CÓ KẾT QUẢ trong file (Đã chuyển đổi / Rời bỏ): trạng thái và toàn bộ đặc trưng ChiTietLead giữ nguyên.
 3. Lead đang xử lý trong file: hồ sơ nhu cầu học (nguồn, kênh, đối tượng, band mục tiêu) giữ nguyên.
 4. 82.934 lần tương tác của file có trong LichSuChamSoc với cùng thời điểm, hình thức, nội dung, kết quả.
 5. DiemDuDoan của MỌI lead = xác suất mô hình (ml-service/models) tính trên đặc trưng ChiTietLead hiện có trong CSDL.

Chạy (khi CSDL đã được nạp):  ml-service\\.venv\\Scripts\\python.exe tools\\seed\\kiem_tra_du_lieu.py [--server localhost]
"""
import argparse
import io
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import joblib
import numpy as np
import pandas as pd

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "ml-service"))
from app.features import chuan_bi_dac_trung  # noqa: E402

ap = argparse.ArgumentParser()
ap.add_argument("--server", default="localhost")
ap.add_argument("--db", default="TIW_CRM")
args = ap.parse_args()
sys.stdout.reconfigure(encoding="utf-8")


def sql(q):
    """Chạy truy vấn bằng sqlcmd (đăng nhập Windows), trả về DataFrame.
    Kết quả ghi ra file Unicode (-u) để tiếng Việt không bị đổi mã trang dù chạy từ PowerShell hay Git Bash."""
    with tempfile.TemporaryDirectory() as tmp:
        f = Path(tmp) / "kq.txt"
        subprocess.run(["sqlcmd", "-S", args.server, "-d", args.db, "-E", "-C", "-u", "-o", str(f), "-s", "\t", "-W",
                        "-Q", "SET NOCOUNT ON; " + q], check=True)
        out = f.read_text(encoding="utf-16")
    lines = [ln for i, ln in enumerate(out.splitlines()) if i != 1 and ln.strip()]   # bỏ dòng gạch ngang
    return pd.read_csv(io.StringIO("\n".join(lines)), sep="\t", na_values=["NULL"], keep_default_na=False)


loi = []


def kiem(dk, thong_bao):
    print(("  OK   " if dk else "  LỖI  ") + thong_bao)
    if not dk:
        loi.append(thong_bao)


xl = pd.read_excel(ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx", sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
lx, cx, hx = xl["Lead"], xl["ChiTietLead"], xl["LichSuChamSoc"]
for d in (lx, cx, hx):
    d["MaLead"] = d["MaLead"].map(lambda i: f"LD{int(i):05d}")
cx["KhachHangQuayLai"] = (cx["KhachHangQuayLai"] == "Có").astype(int)      # file lưu Có/Không, CSDL lưu bit

ld = sql("SELECT MaLead, CONVERT(varchar(19), NgayTao, 126) NgayTao, CONVERT(varchar(10), NgaySinhHocVien, 23) NgaySinh, "
         "CONVERT(varchar(10), ThoiHanThi, 23) ThoiHanThi, TrangThai, MaNguoiDung, MaCoSo, MaKhachHang, DiemDuDoan FROM Lead")
ct = sql("SELECT MaLead, NguonLead, KenhTiepCan, CAST(DaTungLaKhachHang AS int) DaTungLaKhachHang, CAST(DaLamTestDauVao AS int) DaLamTestDauVao, "
         "BandDiemHienTai, MucTieuBandDiem, DoiTuong, Tuoi, SoNgayDenHanThi, SoLanTuongTac, SoNgayTuLanTuongTacGanNhat, SoNgayTuKhiTaoLead, "
         "CAST(KhachHangQuayLai AS int) KhachHangQuayLai, SoNgayTuLanLienLacDuocGanNhat, SoLanKhongNgheMayLienTiep, "
         "CONVERT(varchar(19), NgayCapNhat, 126) NgayCapNhat FROM ChiTietLead")
ls = sql("SELECT MaLead, CONVERT(varchar(19), NgayTuongTac, 126) NgayTuongTac, HinhThuc, NoiDung, KetQua FROM LichSuChamSoc")
print(f"CSDL: {len(ld)} lead, {len(ls)} lần tương tác | Excel: {len(lx)} lead, {len(hx)} lần tương tác\n")

print("1. Lead của file Excel")
m = lx.merge(ld, on="MaLead", how="left", suffixes=("_x", ""))
kiem(m["TrangThai"].notna().all(), f"đủ {len(lx)} lead LD00001-LD{len(lx):05d} trong CSDL")
d = lambda s, f: pd.to_datetime(s).dt.strftime(f).fillna("")
kiem((d(m.NgayTao_x, "%Y-%m-%dT%H:%M:%S") == m.NgayTao.fillna("")).all(), "ngày tạo lead trùng khớp")
kiem((d(m.NgaySinh_x, "%Y-%m-%d") == m.NgaySinh.fillna("")).all(), "ngày sinh học viên trùng khớp (kể cả bỏ trống)")
kiem((d(m.ThoiHanThi_x, "%Y-%m-%d") == m.ThoiHanThi.fillna("")).all(), "thời hạn thi trùng khớp")
kiem((m.MaNguoiDung_x.map(lambda i: f"ND{int(i):03d}") == m.MaNguoiDung).all(), "tư vấn viên phụ trách trùng khớp")
kiem((m.MaCoSo_x.map(lambda i: f"CS{int(i):02d}") == m.MaCoSo).all(), "cơ sở trùng khớp")
kiem((m.MaKhachHang_x.map(lambda i: "" if pd.isna(i) else f"KH{int(i):05d}") == m.MaKhachHang.fillna("")).all(),
     f"khách hàng cũ trùng khớp ({m.MaKhachHang_x.notna().sum()} lead đến từ khách hàng cũ)")

print("2. Lead đã có kết quả trong file: giữ nguyên trạng thái và đặc trưng")
dong = m[m.TrangThaiPipeline.isin(["Đã chuyển đổi", "Rời bỏ"])]
kiem((dong.TrangThaiPipeline == dong.TrangThai).all(), f"{len(dong)} lead giữ nguyên trạng thái")
FEAT = ["NguonLead", "KenhTiepCan", "DaTungLaKhachHang", "DaLamTestDauVao", "BandDiemHienTai", "MucTieuBandDiem", "DoiTuong",
        "Tuoi", "SoNgayDenHanThi", "SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead",
        "KhachHangQuayLai", "SoNgayTuLanLienLacDuocGanNhat", "SoLanKhongNgheMayLienTiep"]
cm = cx.merge(ct, on="MaLead", suffixes=("_x", ""))
cm_dong = cm[cm.MaLead.isin(dong.MaLead)]


def bang(a, b):
    a, b = a.reset_index(drop=True), b.reset_index(drop=True)
    if pd.api.types.is_numeric_dtype(a) or pd.api.types.is_numeric_dtype(b):
        a, b = pd.to_numeric(a, errors="coerce").astype(float), pd.to_numeric(b, errors="coerce").astype(float)
        return ((a - b).abs() < 1e-9) | (a.isna() & b.isna())
    return a.fillna("").astype(str) == b.fillna("").astype(str)


sai = [f for f in FEAT if not bang(cm_dong[f + "_x"], cm_dong[f]).all()]
kiem(not sai, f"{len(FEAT)} đặc trưng ChiTietLead của {len(cm_dong)} lead trùng khớp" + (f" (lệch: {sai})" if sai else ""))
kiem((d(cm_dong.NgayCapNhat_x, "%Y-%m-%dT%H:%M:%S").values == cm_dong.NgayCapNhat.values).all(), "thời điểm chốt (NgayCapNhat) giữ nguyên")

print("3. Lead đang xử lý trong file: hồ sơ nhu cầu học giữ nguyên")
cm_dang = cm[~cm.MaLead.isin(dong.MaLead)]
sai = [f for f in ("NguonLead", "KenhTiepCan", "DoiTuong", "MucTieuBandDiem") if not bang(cm_dang[f + "_x"], cm_dang[f]).all()]
kiem(not sai, f"{len(cm_dang)} lead giữ nguyên nguồn, kênh, đối tượng, band mục tiêu" + (f" (lệch: {sai})" if sai else ""))
tt = m[~m.MaLead.isin(dong.MaLead)].TrangThai.value_counts().to_dict()
print(f"       trạng thái hiện tại (sau thời điểm trích xuất file): {tt}")

print("4. Lịch sử chăm sóc của file")
hx["NgayTuongTac"] = d(hx.NgayTuongTac, "%Y-%m-%dT%H:%M:%S")
k = ["MaLead", "NgayTuongTac", "HinhThuc", "NoiDung", "KetQua"]
co = hx[k].merge(ls[k].drop_duplicates(), on=k, how="left", indicator=True)
kiem((co["_merge"] == "both").all(), f"đủ {len(hx)} lần tương tác của file trong CSDL (thêm {len(ls) - len(hx)} lần của lead bổ sung và giai đoạn sau ngày trích xuất)")

print("5. Điểm dự đoán = mô hình đã huấn luyện")
model = joblib.load(ROOT / "ml-service" / "models" / "mo_hinh_chuyen_doi.joblib")
cfg = json.loads((ROOT / "ml-service" / "models" / "cau_hinh_mo_hinh.json").read_text(encoding="utf-8"))
x = ct[["MaLead"] + cfg["dac_trung_dau_vao_api"]].copy()
for c in ("DaTungLaKhachHang", "DaLamTestDauVao", "KhachHangQuayLai"):
    x[c] = x[c].astype(int)
x["KenhTiepCan"] = x["KenhTiepCan"].replace("", np.nan)
p = model.predict_proba(chuan_bi_dac_trung(x)[cfg["dac_trung_dua_vao_mo_hinh"]])[:, 1]
s = x[["MaLead"]].assign(MoHinh=p).merge(ld[["MaLead", "DiemDuDoan"]], on="MaLead")
s = s[s.DiemDuDoan.notna()]
lech = (s.MoHinh - s.DiemDuDoan.astype(float)).abs()
kiem((lech <= 0.0051).all(), f"{len(s)} lead: DiemDuDoan khớp xác suất của mô hình {cfg['phien_ban']} (lệch lớn nhất {lech.max():.4f}, do làm tròn 2 chữ số)")

print("\nKẾT QUẢ:", "TẤT CẢ ĐỀU KHỚP" if not loi else f"{len(loi)} mục lệch")
sys.exit(1 if loi else 0)
