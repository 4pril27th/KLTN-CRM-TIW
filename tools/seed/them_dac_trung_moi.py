"""Bổ sung 3 đặc trưng mới vào file dữ liệu huấn luyện ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx (mô hình v3.0).

1. KhachHangQuayLai (Có/Không) - sheet ChiTietLead, kèm cột Lead.MaLeadTruoc:
   - "Có" nếu lead đến từ khách hàng cũ (Lead.MaKhachHang khác rỗng: họ tên + SĐT trùng khách hàng đã có);
   - "Có" nếu lead là người từng để lại thông tin rồi rời bỏ, nay đăng ký lại (họ tên + SĐT trùng một lead cũ đã kết thúc).
     File gốc không có họ tên/SĐT nên phần này được MÔ PHỎNG: khoảng 7,7% lead không phải khách cũ được gắn ngẫu nhiên với
     một lead rời bỏ trước đó của cùng cơ sở (chốt kết quả trước ngày tạo ít nhất 14 ngày, mỗi lead cũ dùng một lần).
     Việc chọn lead KHÔNG phụ thuộc kết quả chuyển đổi (không tạo ra quan hệ giả với nhãn). Lead.MaLeadTruoc lưu lead cũ đó
     để generate_seed.py dùng chung họ tên + SĐT, giúp ô "Khách hàng quay lại" trên CRM tự đánh dấu đúng.
2. SoNgayTuLanLienLacDuocGanNhat, SoLanKhongNgheMayLienTiep - tính từ LichSuChamSoc theo app/features.py::dac_trung_lien_lac:
   lead đã có kết quả không tính lần tương tác chốt kết quả (lần cuối có kết quả đăng ký / rời bỏ).

Các cột được ghi thêm vào CUỐI sheet (không chèn giữa) để các công thức của sheet MoTa vẫn trỏ đúng cột.
Chạy:  ml-service\\.venv\\Scripts\\python.exe tools\\seed\\them_dac_trung_moi.py
"""
import sys
from datetime import timedelta
from pathlib import Path

import numpy as np
import openpyxl
import pandas as pd

sys.stdout.reconfigure(encoding="utf-8")
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "ml-service"))
from app.features import dac_trung_lien_lac  # noqa: E402

FILE = ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx"
TI_LE_QUAY_LAI = 0.077          # tỉ lệ lead (không phải khách cũ) mô phỏng là người từng rời bỏ nay đăng ký lại
CACH_TOI_THIEU = timedelta(days=14)
rng = np.random.default_rng(20261216)

xl = pd.read_excel(FILE, sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
lead, ct, ls = xl["Lead"], xl["ChiTietLead"], xl["LichSuChamSoc"]
if "KhachHangQuayLai" in ct.columns:
    sys.exit("File đã có các cột mới, không chạy lại.")
lead = lead.merge(ct[["MaLead", "NgayCapNhat"]], on="MaLead")
co_nhan = lead["TrangThaiPipeline"].isin(["Đã chuyển đổi", "Rời bỏ"])

# ---------------- 1. khách hàng quay lại
quay_lai, truoc = {}, {}
da_dung = set()
roi_bo = lead[(lead.TrangThaiPipeline == "Rời bỏ") & lead.MaKhachHang.isna()].sort_values("NgayCapNhat")
for r in lead.sort_values(["NgayTao", "MaLead"]).itertuples():
    if pd.notna(r.MaKhachHang):
        quay_lai[r.MaLead] = "Có"
        continue
    quay_lai[r.MaLead] = "Không"
    if rng.random() >= TI_LE_QUAY_LAI:
        continue
    ung_vien = roi_bo[(roi_bo.MaCoSo == r.MaCoSo) & (roi_bo.NgayCapNhat <= r.NgayTao - CACH_TOI_THIEU)
                      & ~roi_bo.MaLead.isin(da_dung) & (roi_bo.MaLead != r.MaLead)]
    if ung_vien.empty:
        continue
    e = int(ung_vien.MaLead.iloc[rng.integers(len(ung_vien))])
    da_dung.add(e)
    quay_lai[r.MaLead] = "Có"
    truoc[r.MaLead] = e

# ---------------- 2. đặc trưng liên lạc
ls = ls.sort_values(["MaLead", "NgayTuongTac", "MaLichSu"])
theo_lead = {k: list(zip(g.NgayTuongTac, g.KetQua)) for k, g in ls.groupby("MaLead")}
lien_lac = {}
for r, nhan in zip(lead.itertuples(), co_nhan):
    lien_lac[r.MaLead] = dac_trung_lien_lac(theo_lead.get(r.MaLead, []), r.NgayCapNhat, r.NgayTao, chot=bool(nhan))

# ---------------- ghi vào file (thêm cột cuối sheet)
wb = openpyxl.load_workbook(FILE)


def them_cot(ws, ten, gia_tri_theo_ma):
    cot = ws.max_column + 1
    ws.cell(row=1, column=cot, value=ten)
    for i in range(2, ws.max_row + 1):
        ma = ws.cell(row=i, column=1).value
        if ma is not None:
            ws.cell(row=i, column=cot, value=gia_tri_theo_ma(int(ma)))


them_cot(wb["Lead"], "MaLeadTruoc", lambda m: truoc.get(m))
ws = wb["ChiTietLead"]
them_cot(ws, "KhachHangQuayLai", lambda m: quay_lai[m])
them_cot(ws, "SoNgayTuLanLienLacDuocGanNhat", lambda m: int(lien_lac[m][0]))
them_cot(ws, "SoLanKhongNgheMayLienTiep", lambda m: int(lien_lac[m][1]))

mo_ta = wb["MoTa"]
dong = mo_ta.max_row + 2
ghi_chu = [
    ("6. Đặc trưng bổ sung (mô hình v3.0, ghi ở cuối các sheet)", None),
    ("KhachHangQuayLai", "Có/Không. Có nếu lead đến từ khách hàng cũ (Lead.MaKhachHang khác rỗng) hoặc là người từng để lại thông tin "
                         "rồi rời bỏ nay đăng ký lại (Lead.MaLeadTruoc). Phần đăng ký lại sau khi rời bỏ được MÔ PHỎNG ngẫu nhiên "
                         "(khoảng 7,7% lead không phải khách cũ), không phụ thuộc kết quả chuyển đổi."),
    ("SoNgayTuLanLienLacDuocGanNhat", "Số ngày từ lần liên lạc được gần nhất (kết quả khác 'Không nghe máy', 'Không liên lạc được') "
                                      "đến NgayCapNhat; chưa liên lạc được lần nào thì tính từ Lead.NgayTao."),
    ("SoLanKhongNgheMayLienTiep", "Số lần 'Không nghe máy' / 'Không liên lạc được' liên tiếp tính từ lần tương tác gần nhất trở về trước."),
    ("Lần chốt kết quả", "Với lead đã có nhãn, hai cột liên lạc không tính lần tương tác cuối nếu đó là lần chốt kết quả "
                         "(Đã đăng ký khóa học, Chưa có nhu cầu, Từ chối vì học phí, Lịch học không phù hợp, Chọn trung tâm khác, "
                         "Không liên lạc được), vì đó chính là kết quả cần dự đoán."),
]
for a, b in ghi_chu:
    mo_ta.cell(row=dong, column=1, value=a)
    if b:
        mo_ta.cell(row=dong, column=2, value=b)
    dong += 1
wb.save(FILE)

# ---------------- tóm tắt
d = lead.assign(QL=lead.MaLead.map(quay_lai), KTKH=lead.MaKhachHang.notna().astype(int),
                LL=lead.MaLead.map(lambda m: lien_lac[m][0]), KN=lead.MaLead.map(lambda m: lien_lac[m][1]))
lab = d[co_nhan.values]
y = (lab.TrangThaiPipeline == "Đã chuyển đổi").astype(int)
print(f"Khách hàng quay lại: {(d.QL == 'Có').mean():.1%} (khách cũ {d.KTKH.mean():.1%}, đăng ký lại sau khi rời bỏ {len(truoc)} lead)")
print("Tỉ lệ chuyển đổi theo KhachHangQuayLai:", lab.groupby("QL").TrangThaiPipeline.apply(lambda s: round((s == "Đã chuyển đổi").mean(), 3)).to_dict())
print("Tương quan KhachHangQuayLai - DaTungLaKhachHang:", round(np.corrcoef((d.QL == "Có").astype(int), d.KTKH)[0, 1], 3))
print("Tỉ lệ chuyển đổi theo số lần không nghe máy liên tiếp:", lab.groupby(lab.KN.clip(upper=3)).TrangThaiPipeline.apply(
    lambda s: (len(s), round((s == "Đã chuyển đổi").mean(), 3))).to_dict())
print("Ngày từ lần liên lạc được gần nhất (lead có nhãn):", lab.LL.describe().round(2).to_dict())
print(f"Đã ghi {FILE}")
