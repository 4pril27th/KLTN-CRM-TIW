"""Điều chỉnh file dữ liệu huấn luyện (ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx) tại chỗ, không sinh lại từ đầu:

1. Số lần tương tác: mỗi lead chỉ còn tối đa 8 lần chăm sóc (trước đây quy định "không để quá 3 ngày chưa liên hệ" sinh
   thêm nhiều lần theo dõi, có lead tới 40 lần). Các lần được giữ: lần liên hệ đầu tiên, lần hẹn test, lần làm test đầu vào
   và lần cuối cùng (lần chốt kết quả với lead đã có nhãn, lần gần nhất với lead đang xử lý); số còn lại chọn ngẫu nhiên.
   Số lần giữ lại tăng theo độ dài chăm sóc ban đầu nhưng không quá 8. Vì giữ lần đầu và lần cuối nên các cột
   SoNgayTuLanTuongTacGanNhat, SoNgayTuKhiTaoLead, NgayCapNhat và nhãn không đổi; chỉ tính lại SoLanTuongTac.
2. Tư vấn viên phụ trách: trong từng nhóm lead đã có nhãn cùng cơ sở và cùng tháng tạo, hoán đổi người phụ trách giữa các
   lead (số lead của mỗi tư vấn viên trong nhóm giữ nguyên) để tỉ lệ chuyển đổi của từng tư vấn viên nằm trong khoảng
   10-30%. Tư vấn viên không phải đặc trưng của mô hình nên việc này không làm đổi dữ liệu huấn luyện.

Chạy:  ml-service\\.venv\\Scripts\\python.exe tools\\seed\\dieu_chinh_tuong_tac.py
"""
import random
import sys
from pathlib import Path

import numpy as np
import openpyxl
import pandas as pd

sys.stdout.reconfigure(encoding="utf-8")
ROOT = Path(__file__).resolve().parents[2]
FILE = ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx"
TOI_DA = 8
KET_THUC = ("Đã chuyển đổi", "Rời bỏ")
rng = random.Random(20261216)

xl = pd.read_excel(FILE, sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
L, C, H = xl["Lead"], xl["ChiTietLead"], xl["LichSuChamSoc"]
if C.SoLanTuongTac.max() <= TOI_DA:
    sys.exit("File đã được điều chỉnh (không lead nào quá 8 lần tương tác), không chạy lại.")
H = H.sort_values(["MaLead", "NgayTuongTac", "MaLichSu"]).reset_index(drop=True)
DA_CO_NHAN = set(L.MaLead[L.TrangThaiPipeline.isin(KET_THUC)])
print(f"Trước: {len(H):,} lần tương tác, trung bình {C.SoLanTuongTac.mean():.1f}, tối đa {C.SoLanTuongTac.max()}")

# ------------------------------------------------------------------ 1. giảm số lần tương tác
giu = []
for ma, g in H.groupby("MaLead", sort=False):
    idx = list(g.index)
    n0 = len(idx)
    can = {idx[0], idx[-1]}
    for kq in ("Đã hẹn test", "Đã làm test đầu vào"):
        hit = g.index[g.KetQua == kq]
        if len(hit):
            can.add(hit[0])
    n = round(1 + 0.3 * n0 + rng.uniform(-1.5, 1.5))
    # lead đang xử lý lúc trích xuất còn được chăm sóc tiếp trên ứng dụng nên giữ tối đa 6 lần
    tran = TOI_DA if ma in DA_CO_NHAN else TOI_DA - 2
    n = min(n0, max(len(can), min(tran, n)))
    con_lai = [i for i in idx if i not in can]
    giu.extend(sorted(can) + rng.sample(con_lai, n - len(can)))
H2 = H.loc[sorted(giu)].sort_values("MaLichSu").reset_index(drop=True)
H2["MaLichSu"] = range(1, len(H2) + 1)

obs = C.set_index("MaLead")["NgayCapNhat"]
dem = H2[H2.NgayTuongTac <= H2.MaLead.map(obs)].groupby("MaLead").size()
C["SoLanTuongTac"] = C.MaLead.map(dem).fillna(0).astype(int)
cuoi_cu = H.groupby("MaLead").NgayTuongTac.max()
assert (H2.groupby("MaLead").NgayTuongTac.max() == cuoi_cu).all(), "lần tương tác cuối phải giữ nguyên"
assert C.SoLanTuongTac.max() <= TOI_DA

# ------------------------------------------------------------------ 2. cân lại tỉ lệ chuyển đổi theo tư vấn viên
L["_thang"] = L.NgayTao.dt.strftime("%Y-%m")
moi_tvv = {}
for (cs, thang), g in L[L.TrangThaiPipeline.isin(KET_THUC)].groupby(["MaCoSo", "_thang"]):
    tvv = g.MaNguoiDung.value_counts().sort_index()
    n = tvv.values.astype(float)
    so_cd = int((g.TrangThaiPipeline == "Đã chuyển đổi").sum())
    t = np.array([rng.uniform(0.12, 0.28) for _ in tvv])
    for _ in range(50):                       # chỉnh tỉ lệ mục tiêu để tổng số chuyển đổi khớp với nhóm
        t = np.clip(t * so_cd / max(1e-9, (t * n).sum()), 0.10, 0.31)
    mong = t * n
    c = np.minimum(np.floor(mong).astype(int), tvv.values)
    while c.sum() < so_cd:                    # phần dư (kể cả khi nhóm có tỉ lệ chung trên 31%) chia cho người đang thấp nhất
        i = int(np.argmin(np.where(c < tvv.values, (c + 1) / n, np.inf)))
        c[i] += 1
    cd = list(g.index[g.TrangThaiPipeline == "Đã chuyển đổi"])
    rb = list(g.index[g.TrangThaiPipeline != "Đã chuyển đổi"])
    rng.shuffle(cd)
    rng.shuffle(rb)
    for ma_nd, so, k in zip(tvv.index, tvv.values, c):
        for i in cd[:k] + rb[: so - k]:
            moi_tvv[L.at[i, "MaLead"]] = int(ma_nd)
        cd, rb = cd[k:], rb[so - k:]
    assert not cd and not rb
for i, r in L.iterrows():
    if r.MaLead in moi_tvv:
        L.at[i, "MaNguoiDung"] = moi_tvv[r.MaLead]
H2["MaNguoiDung"] = H2.MaLead.map(L.set_index("MaLead").MaNguoiDung)

# ------------------------------------------------------------------ ghi lại file (giữ định dạng, sheet MoTa)
wb = openpyxl.load_workbook(FILE)
ws = wb["Lead"]
cot = {c.value: c.column for c in ws[1]}
ma_nd_moi = L.set_index("MaLead").MaNguoiDung
for row in range(2, ws.max_row + 1):
    ws.cell(row, cot["MaNguoiDung"]).value = int(ma_nd_moi[ws.cell(row, cot["MaLead"]).value])
ws = wb["ChiTietLead"]
cot = {c.value: c.column for c in ws[1]}
so_moi = C.set_index("MaLead").SoLanTuongTac
for row in range(2, ws.max_row + 1):
    ws.cell(row, cot["SoLanTuongTac"]).value = int(so_moi[ws.cell(row, cot["MaLead"]).value])
ws = wb["LichSuChamSoc"]
dinh_dang = [c.number_format for c in ws[2]]
ws.delete_rows(2, ws.max_row)
for r in H2.itertuples(index=False):
    ws.append([int(r.MaLichSu), int(r.MaLead), int(r.MaNguoiDung), r.NgayTuongTac.to_pydatetime(), r.HinhThuc, r.NoiDung, r.KetQua])
for row in ws.iter_rows(min_row=2):
    for c, f in zip(row, dinh_dang):
        c.number_format = f
mo_ta = wb["MoTa"]
for row in mo_ta.iter_rows():
    for c in row:
        if isinstance(c.value, str) and "LichSuChamSoc!A2:A" in c.value:
            c.value = f"=COUNTA(LichSuChamSoc!A2:A{len(H2) + 1})"
        elif isinstance(c.value, str) and c.value.startswith("- Quy định chăm sóc"):
            c.value = ("- Số lần chăm sóc: mỗi lead có tối đa 8 lần tương tác (đa số 2-6 lần), lead chăm sóc càng lâu thì càng "
                       "nhiều lần; lần liên hệ đầu tiên, lần hẹn test, lần làm test đầu vào và lần chốt kết quả luôn được ghi nhận.")
        elif isinstance(c.value, str) and "khoảng cách band, độ gấp của hạn thi, tuổi và tư vấn viên" in c.value:
            c.value = c.value.replace("tuổi và tư vấn viên", "tuổi")
wb.save(FILE)

print(f"Sau  : {len(H2):,} lần tương tác, trung bình {C.SoLanTuongTac.mean():.1f}, tối đa {C.SoLanTuongTac.max()}")
print("Phân bố số lần tương tác:", C.SoLanTuongTac.value_counts().sort_index().to_dict())
print("Tương quan SoLanTuongTac - SoNgayTuKhiTaoLead:", round(np.corrcoef(C.SoLanTuongTac, C.SoNgayTuKhiTaoLead)[0, 1], 3))
lab = L[L.TrangThaiPipeline.isin(KET_THUC)]
ty_le = lab.groupby(["_thang", "MaNguoiDung"]).TrangThaiPipeline.apply(lambda s: (s == "Đã chuyển đổi").mean())
print("Tỉ lệ chuyển đổi theo tư vấn viên và tháng: min", round(ty_le.min(), 3), "max", round(ty_le.max(), 3))
print("Tỉ lệ chuyển đổi cả năm theo tư vấn viên:",
      lab.groupby("MaNguoiDung").TrangThaiPipeline.apply(lambda s: round((s == "Đã chuyển đổi").mean(), 3)).to_dict())
