"""Tạo file dữ liệu huấn luyện 3 cơ sở từ file mô phỏng gốc của cơ sở Nguyễn Văn Cừ.

Đầu vào : ml-service/data/Du_lieu_mo_phong_lead_TIW_CS01_goc.xlsx (bản sao file gốc 2.500 lead của cơ sở 1)
Đầu ra  : ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx (file train.py, notebook và generate_seed.py dùng)

1. Cơ sở 1 (Nguyễn Văn Cừ): giữ nguyên 2.500 lead (mã 1-2.500), hồ sơ, nhãn, tư vấn viên, ngày tạo, thời điểm chốt.
2. Cơ sở 2 (Trần Khát Chân, quy mô lớn hơn) và cơ sở 3 (Ngoại Giao Đoàn, quy mô nhỏ hơn): lead mới (mã từ 2.501) sinh theo
   mẫu một lead của cơ sở 1 (hồ sơ nhu cầu học, kết quả, chuỗi tương tác), có xáo trộn: ngày tạo lệch +-20 ngày, vòng đời
   co giãn 0,85-1,15 lần, nguồn/kênh lấy của lead khác cùng kết quả (35%), band hiện tại/mục tiêu lệch 0,5 (35%/25%),
   ngày sinh, hạn thi lệch vài tuần; tư vấn viên và khách hàng cũ thuộc cơ sở đó.
3. Quy định chăm sóc "không để lead quá 3 ngày chưa liên hệ" áp dụng cho TOÀN BỘ lịch sử (kể cả lead đã có kết quả):
   - lần liên hệ đầu tiên không quá 3 ngày sau khi tạo lead;
   - hai lần liên hệ liên tiếp cách nhau không quá 3 ngày;
   - từ lần liên hệ cuối đến lúc chốt kết quả (lead đã có nhãn) hoặc lúc trích xuất 03/11/2026 06:00 (lead đang xử lý)
     không quá 3 ngày. Lần liên hệ chốt kết quả được dời về sát thời điểm chốt; khoảng trống được bổ sung các lần liên hệ
     theo dõi (gọi lại, gửi thông tin, không nghe máy...), không đổi trạng thái và không làm thay đổi nhãn.
4. Tính lại các cột dẫn xuất của ChiTietLead (Bảng 3.21) từ Lead và LichSuChamSoc.

Chạy:  ml-service\\.venv\\Scripts\\python.exe tools\\seed\\mo_rong_du_lieu_huan_luyen.py
Sau đó chạy tools\\seed\\dieu_chinh_tuong_tac.py (mỗi lead tối đa 8 lần tương tác, cân tỉ lệ chuyển đổi theo tư vấn viên).
"""
import argparse
import math
import random
import sys
from copy import copy
from datetime import datetime, time, timedelta
from pathlib import Path

import numpy as np
import openpyxl
import pandas as pd

sys.stdout.reconfigure(encoding="utf-8")
ROOT = Path(__file__).resolve().parents[2]
_ap = argparse.ArgumentParser()
_ap.add_argument("--goc", default=str(ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW_CS01_goc.xlsx"))
_ap.add_argument("--ra", default=str(ROOT / "ml-service" / "data" / "Du_lieu_mo_phong_lead_TIW.xlsx"))
ARGS = _ap.parse_args()

SNAPSHOT = datetime(2026, 11, 3, 6, 0)        # thời điểm trích xuất dữ liệu
HAN_TAO_CO_NHAN = datetime(2026, 8, 16)       # lead đã có nhãn được tạo trước 16/08/2026
TAO_DANG_XU_LY_TU = datetime(2026, 9, 10)     # lead đang xử lý được tạo từ 10/09/2026
TOI_DA = 3                                    # số ngày tối đa giữa hai lần chăm sóc
KET_THUC = ("Đã chuyển đổi", "Rời bỏ")
CO_SO_MOI = {   # MaCoSo: số lead, tư vấn viên (MaNguoiDung, tỉ trọng), dải mã khách hàng cũ
    2: {"so_lead": 3300, "tvv": [(11, 18), (12, 16), (13, 15), (14, 14), (15, 13), (16, 12), (17, 12)], "kh": (901, 2100)},
    3: {"so_lead": 1550, "tvv": [(22, 40), (23, 33), (24, 27)], "kh": (2101, 2650)},
}
rng = random.Random(2027)

# ------------------------------------------------------------------ đọc file gốc
xl = pd.read_excel(ARGS.goc, sheet_name=["Lead", "ChiTietLead", "LichSuChamSoc"])
L, C, H = xl["Lead"], xl["ChiTietLead"].set_index("MaLead"), xl["LichSuChamSoc"]
H = H.sort_values(["MaLead", "NgayTuongTac", "MaLichSu"])


def ts(x):
    return None if pd.isna(x) else pd.Timestamp(x).to_pydatetime()


def num(x):
    return None if x is None or pd.isna(x) else float(x)


ev_theo_lead = {}
for r in H.itertuples():
    ev_theo_lead.setdefault(int(r.MaLead), []).append([ts(r.NgayTuongTac), r.HinhThuc, r.NoiDung, r.KetQua])

leads = []
for r in L.itertuples():
    c = C.loc[r.MaLead]
    leads.append({
        "ma": int(r.MaLead), "cs": int(r.MaCoSo), "nd": int(r.MaNguoiDung),
        "kh": None if pd.isna(r.MaKhachHang) else int(r.MaKhachHang),
        "ns": ts(r.NgaySinh), "han": ts(r.ThoiHanThi), "tt": r.TrangThaiPipeline, "tao": ts(r.NgayTao), "obs": ts(c.NgayCapNhat),
        "NguonLead": c.NguonLead, "KenhTiepCan": None if pd.isna(c.KenhTiepCan) else c.KenhTiepCan,
        "BandDiemHienTai": num(c.BandDiemHienTai), "MucTieuBandDiem": num(c.MucTieuBandDiem),
        "DaLamTestDauVao": int(c.DaLamTestDauVao), "DoiTuong": c.DoiTuong,
        "evs": [list(e) for e in ev_theo_lead.get(int(r.MaLead), [])],
    })
goc = list(leads)
print(f"File gốc: {len(goc):,} lead, {len(H):,} lần tương tác")

# ------------------------------------------------------------------ nhóm nội dung tương tác (lấy từ file gốc)
CAP = H.groupby(["KetQua", "HinhThuc", "NoiDung"]).size().reset_index(name="n")
CAP_THEO_KQ = {kq: (list(zip(g.HinhThuc, g.NoiDung)), g.n.tolist()) for kq, g in CAP.groupby("KetQua")}
TRUNG_TINH = ["Cần gọi lại", "Không nghe máy", "Đang cân nhắc học phí", "Hỏi ý kiến phụ huynh", "Đã gửi bảng giá và lộ trình",
              "Quan tâm, cần tư vấn thêm", "Đã gửi thông tin khóa học", "Hỏi học phí và lịch học"]
DAU = ["Quan tâm, cần tư vấn thêm", "Hỏi học phí và lịch học", "Không nghe máy", "Cần gọi lại", "Đã gửi thông tin khóa học"]
KHONG_LIEN_LAC = ["Không nghe máy", "Không nghe máy", "Không nghe máy", "Cần gọi lại"]
TRONG_SO_KQ = H.KetQua.value_counts().to_dict()


def noi_dung(kq):
    cap, w = CAP_THEO_KQ[kq]
    return cap[rng.choices(range(len(cap)), weights=w)[0]]


def tuong_tac_theo_doi(nhom, doi_tuong):
    ds = [k for k in nhom if not (k == "Hỏi ý kiến phụ huynh" and doi_tuong == "Người đi làm")]
    kq = rng.choices(ds, weights=[TRONG_SO_KQ[k] for k in ds])[0]
    return [*noi_dung(kq), kq]


def gio_lam_viec(ngay, gio_tu=8, gio_den=20):
    return datetime.combine(ngay, time(rng.randint(gio_tu, gio_den), rng.randint(0, 59)))


def lop_tuoi(t):
    return "Học sinh" if t < 18 else ("Sinh viên" if t < 23 else "Người đi làm")


def tuoi(ns, tai):
    return math.floor((tai - ns).days / 365.25)


# ------------------------------------------------------------------ lead cơ sở 2, 3 sinh theo mẫu lead cơ sở 1
theo_nhan = {}
for l in goc:
    theo_nhan.setdefault(l["tt"] if l["tt"] in KET_THUC else "dang", []).append(l)


def sap_xep_thoi_gian(evs, tao, obs):
    """Giữ chuỗi tương tác tăng dần, sau lúc tạo lead và trước thời điểm quan sát."""
    truoc = tao + timedelta(minutes=10)
    for e in evs:
        if e[0] <= truoc:
            e[0] = truoc + timedelta(minutes=rng.randint(20, 150))
        if e[0].hour >= 21:
            e[0] = gio_lam_viec(e[0].date() + timedelta(days=1), 8, 10)
        if e[0] >= obs and e[0].date() == obs.date():        # cùng ngày chốt: trước giờ chốt
            e[0] = max(truoc + timedelta(minutes=10), obs - timedelta(minutes=rng.randint(30, 240)))
        truoc = e[0]
    return [e for e in evs if e[0] < obs]


def sinh_theo_mau(m, cs, cau_hinh):
    l = {k: (list(map(list, v)) if k == "evs" else v) for k, v in m.items()}
    l["cs"] = cs
    l["nd"] = rng.choices([t for t, _ in cau_hinh["tvv"]], weights=[w for _, w in cau_hinh["tvv"]])[0]
    l["kh"] = rng.randint(*cau_hinh["kh"]) if m["kh"] is not None else None
    vong_doi = (m["obs"].date() - m["tao"].date()).days
    if m["tt"] in KET_THUC:
        for _ in range(40):
            lech = rng.randint(-20, 20)
            vong_doi2 = max(1, round(vong_doi * rng.uniform(0.85, 1.15))) if vong_doi > 3 else vong_doi
            tao2 = m["tao"] + timedelta(days=lech, minutes=rng.randint(-90, 90))
            tao2 = tao2.replace(hour=min(20, max(8, tao2.hour)))
            obs2 = datetime.combine(tao2.date() + timedelta(days=vong_doi2), m["obs"].time())
            if datetime(2026, 1, 1, 8) <= tao2 < HAN_TAO_CO_NHAN and obs2 < SNAPSHOT - timedelta(days=1):
                break
        else:
            lech, vong_doi2, tao2, obs2 = 0, vong_doi, m["tao"], m["obs"]
        he_so = vong_doi2 / vong_doi if vong_doi else 1
    else:
        tu = max(-6, (TAO_DANG_XU_LY_TU.date() - m["tao"].date()).days)
        lech = rng.randint(tu, 0) if tu <= 0 else 0
        tao2, obs2, he_so = m["tao"] + timedelta(days=lech), SNAPSHOT, 1
    l["tao"], l["obs"] = tao2, obs2
    for e in l["evs"]:
        o = (e[0].date() - m["tao"].date()).days
        o2 = min(round(o * he_so), (obs2.date() - tao2.date()).days)
        e[0] = datetime.combine(tao2.date() + timedelta(days=o2), e[0].time())
        if e[3] in TRUNG_TINH and rng.random() < 0.15:       # đổi cách diễn đạt, giữ nguyên kết quả
            e[1], e[2] = noi_dung(e[3])
    l["evs"] = sap_xep_thoi_gian(sorted(l["evs"], key=lambda e: e[0]), tao2, obs2)
    # hồ sơ nhu cầu học: xáo trộn nhẹ để không trùng lặp với lead mẫu
    if rng.random() < 0.35:
        donor = rng.choice(theo_nhan[m["tt"] if m["tt"] in KET_THUC else "dang"])
        l["NguonLead"], l["KenhTiepCan"] = donor["NguonLead"], donor["KenhTiepCan"]
    if l["BandDiemHienTai"] is not None and rng.random() < 0.35:
        l["BandDiemHienTai"] = min(8.5, max(2.0, l["BandDiemHienTai"] + rng.choice([-0.5, 0.5])))
    if l["MucTieuBandDiem"] is not None and rng.random() < 0.25:
        l["MucTieuBandDiem"] = min(9.0, max(4.0, l["MucTieuBandDiem"] + rng.choice([-0.5, 0.5])))
    if m["ns"] is not None:
        ns_goc = m["ns"] + timedelta(days=lech)
        ns2 = ns_goc + timedelta(days=rng.randint(-180, 180))
        l["ns"] = ns2 if lop_tuoi(tuoi(ns2, tao2)) == lop_tuoi(tuoi(ns_goc, tao2)) else ns_goc
    if m["han"] is not None:
        han_lech = (m["han"].date() - m["tao"].date()).days + rng.randint(-15, 15)
        l["han"] = datetime.combine(tao2.date() + timedelta(days=han_lech), time())
    return l


moi = []
for cs, ch in CO_SO_MOI.items():
    for _ in range(ch["so_lead"]):
        moi.append(sinh_theo_mau(rng.choice(goc), cs, ch))
moi.sort(key=lambda l: l["tao"])
for i, l in enumerate(moi, len(goc) + 1):
    l["ma"] = i
leads = goc + moi

# ------------------------------------------------------------------ quy định chăm sóc: không quá 3 ngày chưa liên hệ
khoang_chot = [(l["obs"].date() - l["evs"][-1][0].date()).days for l in goc if l["tt"] in KET_THUC and l["evs"]]
KHOANG_CHOT = [d for d in khoang_chot if d <= TOI_DA]      # phân phối "lần liên hệ cuối -> chốt" hợp lệ của file gốc
so_bo_sung = 0


def buoc():
    return rng.choices([1, 2, 3], weights=[1, 3, 6])[0]


def ap_quy_dinh(l):
    global so_bo_sung
    evs, tao, obs = l["evs"], l["tao"], l["obs"]
    if l["tt"] in KET_THUC and evs and (obs.date() - evs[-1][0].date()).days > TOI_DA:
        r = rng.choice(KHOANG_CHOT)
        moc = gio_lam_viec(obs.date() - timedelta(days=r), 8, 17 if r == 0 else 20)
        truoc = evs[-2][0] if len(evs) > 1 else tao
        evs[-1][0] = max(moc, truoc + timedelta(minutes=30))
    diem = [("tao", tao, None)] + [("ev", e[0], e) for e in evs] + [("obs", obs, None)]
    them = []
    khong_lien_lac = l["tt"] == "Rời bỏ" and (not evs or evs[-1][3] == "Không liên lạc được")
    for (loai_a, a, _), (loai_b, b, eb) in zip(diem, diem[1:]):
        hien_tai = a.date()
        while (b.date() - hien_tai).days > TOI_DA:
            hien_tai += timedelta(days=buoc())
            chua_lien_he = loai_a == "tao" and not them
            if khong_lien_lac and (eb is None or eb[3] == "Không liên lạc được"):
                nhom = KHONG_LIEN_LAC
            elif chua_lien_he:
                nhom = DAU
            else:
                nhom = TRUNG_TINH
            them.append([gio_lam_viec(hien_tai), *tuong_tac_theo_doi(nhom, l["DoiTuong"])])
    so_bo_sung += len(them)
    l["evs"] = sorted(evs + them, key=lambda e: e[0])
    if l["tt"] == "Mới" and l["evs"]:
        l["tt"] = "Đang tư vấn"          # đã được liên hệ thì không còn ở trạng thái Mới


for l in leads:
    ap_quy_dinh(l)


def kiem_tra(l):
    mocs = [l["tao"]] + [e[0] for e in l["evs"]]
    assert mocs[0] < min(mocs[1:], default=datetime.max) and all(x <= y for x, y in zip(mocs, mocs[1:])), l["ma"]
    assert all(e[0] < l["obs"] for e in l["evs"]), l["ma"]
    ngay = [m.date() for m in mocs] + [l["obs"].date()]
    assert all((y - x).days <= TOI_DA for x, y in zip(ngay, ngay[1:])), (l["ma"], ngay)


for l in leads:
    kiem_tra(l)

# ------------------------------------------------------------------ cột dẫn xuất ChiTietLead (Bảng 3.21)
for l in leads:
    obs, evs = l["obs"], [e for e in l["evs"] if e[0] <= l["obs"]]
    l["DaTungLaKhachHang"] = int(l["kh"] is not None)
    l["Tuoi"] = None if l["ns"] is None else tuoi(l["ns"], obs)
    l["SoNgayDenHanThi"] = None if l["han"] is None else (l["han"].date() - l["tao"].date()).days
    l["SoLanTuongTac"] = len(evs)
    l["SoNgayTuLanTuongTacGanNhat"] = None if not evs else (obs.date() - evs[-1][0].date()).days
    l["SoNgayTuKhiTaoLead"] = (obs.date() - l["tao"].date()).days

lich_su = sorted(((e[0], l["ma"], l["nd"], e[1], e[2], e[3]) for l in leads for e in l["evs"]), key=lambda x: (x[0], x[1]))

# ------------------------------------------------------------------ ghi file Excel (giữ định dạng và sheet MoTa của file gốc)
wb = openpyxl.load_workbook(ARGS.goc)
COT = {
    "Lead": ["MaLead", "MaKhachHang", "NgaySinh", "ThoiHanThi", "TrangThaiPipeline", "MaNguoiDung", "MaCoSo", "NgayTao"],
    "ChiTietLead": ["MaLead", "NguonLead", "KenhTiepCan", "DaTungLaKhachHang", "BandDiemHienTai", "MucTieuBandDiem", "DaLamTestDauVao",
                    "DoiTuong", "Tuoi", "SoNgayDenHanThi", "SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead", "NgayCapNhat"],
    "LichSuChamSoc": ["MaLichSu", "MaLead", "MaNguoiDung", "NgayTuongTac", "HinhThuc", "NoiDung", "KetQua"],
}
DONG = {
    "Lead": [(l["ma"], l["kh"], l["ns"].date() if l["ns"] else None, l["han"].date() if l["han"] else None, l["tt"], l["nd"], l["cs"], l["tao"])
             for l in leads],
    "ChiTietLead": [(l["ma"], l["NguonLead"], l["KenhTiepCan"], l["DaTungLaKhachHang"], l["BandDiemHienTai"], l["MucTieuBandDiem"],
                     l["DaLamTestDauVao"], l["DoiTuong"], l["Tuoi"], l["SoNgayDenHanThi"], l["SoLanTuongTac"],
                     l["SoNgayTuLanTuongTacGanNhat"], l["SoNgayTuKhiTaoLead"], l["obs"]) for l in leads],
    "LichSuChamSoc": [(i, ma, nd, t, ht, ndg, kq) for i, (t, ma, nd, ht, ndg, kq) in enumerate(lich_su, 1)],
}
for ten, cot in COT.items():
    cu = wb[ten]
    vi_tri = wb.sheetnames.index(ten)
    kieu_dau = [copy(c._style) for c in cu[1]]
    dinh_dang = [c.number_format for c in cu[2]]
    rong = {k: v.width for k, v in cu.column_dimensions.items()}
    dong_bang = cu.freeze_panes
    wb.remove(cu)
    ws = wb.create_sheet(ten, vi_tri)
    ws.append(cot)
    for c, k in zip(ws[1], kieu_dau):
        c._style = k
    for dong in DONG[ten]:
        ws.append(list(dong))
    for j, f in enumerate(dinh_dang, 1):
        if f != "General":
            for (c,) in ws.iter_rows(min_row=2, min_col=j, max_col=j):
                c.number_format = f
    for k, v in rong.items():
        ws.column_dimensions[k].width = v
    ws.freeze_panes = dong_bang

mt = wb["MoTa"]
n_lead, n_ls = len(leads) + 1, len(lich_su) + 1
for row in mt.iter_rows():
    for c in row:
        if isinstance(c.value, str) and c.value.startswith("="):
            c.value = c.value.replace("2501", str(n_lead)).replace("10724", str(n_ls))
mt["A1"] = ("Dữ liệu mô phỏng cho mô hình dự đoán tỉ lệ chuyển đổi lead - The IELTS Workshop "
            "(3 cơ sở: Nguyễn Văn Cừ, Trần Khát Chân, Ngoại Giao Đoàn)")
mt["B6"] = "Lead: ngày sinh, hạn thi, trạng thái pipeline, tư vấn viên phụ trách, cơ sở, ngày tạo. Không có HoTen, SDT, Email."
them_dong = [
    "- Ba cơ sở (MaCoSo): 1 = Nguyễn Văn Cừ (lead 1-2.500, dữ liệu gốc); 2 = Trần Khát Chân (quy mô lớn hơn) và 3 = Ngoại Giao Đoàn "
    "(quy mô nhỏ hơn), lead từ 2.501, sinh theo mẫu hồ sơ và kết quả của lead cơ sở 1, có xáo trộn ngày tạo, vòng đời, nguồn/kênh, "
    "band điểm, ngày sinh, hạn thi; tư vấn viên và khách hàng cũ riêng của từng cơ sở.",
    "- Quy định chăm sóc: không để lead quá 3 ngày chưa liên hệ. Lịch sử chăm sóc của mọi lead (kể cả lead đã có kết quả) bảo đảm: "
    "lần liên hệ đầu tiên không quá 3 ngày sau khi tạo lead, hai lần liên hệ liên tiếp cách nhau không quá 3 ngày, từ lần liên hệ cuối "
    "đến lúc chốt kết quả hoặc lúc trích xuất không quá 3 ngày (các lần liên hệ theo dõi được bổ sung, không làm đổi trạng thái hay nhãn).",
]
dong_mau = mt.max_row
for i, txt in enumerate(them_dong, dong_mau + 1):
    mt.cell(i, 1, txt)._style = copy(mt.cell(dong_mau, 1)._style)
    mt.merge_cells(start_row=i, start_column=1, end_row=i, end_column=4)
    mt.row_dimensions[i].height = mt.row_dimensions[dong_mau].height
wb.save(ARGS.ra)

# ------------------------------------------------------------------ tóm tắt
df = pd.DataFrame([{k: l[k] for k in ("cs", "tt", "SoLanTuongTac", "SoNgayTuLanTuongTacGanNhat", "SoNgayTuKhiTaoLead")} for l in leads])
print(f"Đã ghi {ARGS.ra}: {len(leads):,} lead, {len(lich_su):,} lần tương tác (bổ sung {so_bo_sung:,} lần liên hệ theo dõi)")
print(pd.crosstab(df.cs, df.tt, margins=True).to_string())
co_nhan = df[df.tt.isin(KET_THUC)]
print("Tỉ lệ chuyển đổi theo cơ sở:", co_nhan.groupby("cs").tt.apply(lambda s: round((s == "Đã chuyển đổi").mean(), 4)).to_dict())
print("Ngày từ lần tương tác gần nhất (lead có nhãn):", co_nhan.SoNgayTuLanTuongTacGanNhat.value_counts(dropna=False).sort_index().to_dict())
print("Tương quan SoLanTuongTac - SoNgayTuKhiTaoLead:", round(co_nhan[["SoLanTuongTac", "SoNgayTuKhiTaoLead"]].astype(float).corr().iloc[0, 1], 3))
