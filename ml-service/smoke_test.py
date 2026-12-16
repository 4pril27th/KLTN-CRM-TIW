"""Kiểm tra nhanh dịch vụ dự đoán đang chạy (mặc định http://127.0.0.1:8000)."""
import json
import sys
import urllib.error
import urllib.request

sys.stdout.reconfigure(encoding="utf-8")   # in được tiếng Việt trên console Windows
BASE = sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:8000"


def call(path, body=None):
    data = None if body is None else json.dumps(body).encode("utf-8")
    req = urllib.request.Request(BASE + path, data=data, headers={"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(req, timeout=10) as r:
            return r.status, json.loads(r.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        return e.code, json.loads(e.read().decode("utf-8"))


lead_tot = {"MaLead": "LD90001", "NguonLead": "Giới thiệu", "KenhTiepCan": "Zalo", "DaTungLaKhachHang": 1,
            "KhachHangQuayLai": "Có", "BandDiemHienTai": 5.5, "MucTieuBandDiem": 6.5, "DaLamTestDauVao": 1, "DoiTuong": "Sinh viên", "Tuoi": 21,
            "SoNgayDenHanThi": 110, "SoLanTuongTac": 6, "SoNgayTuLanTuongTacGanNhat": 1,
            "SoNgayTuLanLienLacDuocGanNhat": 1, "SoLanKhongNgheMayLienTiep": 0, "SoNgayTuKhiTaoLead": 12}
lead_thieu = {"MaLead": "LD90003", "NguonLead": "Fanpage", "KenhTiepCan": None, "DaTungLaKhachHang": 0,
              "KhachHangQuayLai": "Không", "BandDiemHienTai": None, "MucTieuBandDiem": 6.5, "DaLamTestDauVao": 0, "DoiTuong": "Người đi làm",
              "Tuoi": 27, "SoNgayDenHanThi": None, "SoLanTuongTac": 1, "SoNgayTuLanTuongTacGanNhat": 2,
              "SoNgayTuLanLienLacDuocGanNhat": 14, "SoLanKhongNgheMayLienTiep": 3, "SoNgayTuKhiTaoLead": 14}

print("health:", call("/health"))
print("predict:", json.dumps(call("/predict", {"leads": [lead_tot, lead_thieu]}), ensure_ascii=False))
st, body = call("/predict", {"leads": [{"MaLead": "X"}]})
print("predict thiếu trường bắt buộc -> HTTP", st)
print("explain:", json.dumps(call("/explain", lead_tot), ensure_ascii=False))
st, info = call("/model-info")
print("model-info:", info["mo_hinh"], info["phien_ban"], info["nguong_phan_loai"])
print("permutation:", [(p["dac_trung"], p["gia_tri"]) for p in info["permutation_importance"][:5]])
