# Mô hình dự đoán khả năng chuyển đổi
(Khóa luận mục 2.3, 3.4.1–3.4.7; Bảng 3.31, 3.42; notebook `D:\KLTN_mo_hinh_du_doan_chuyen_doi (5).ipynb`)

## Dữ liệu và đơn vị quan sát
- Mỗi lead đã có kết quả (Đã chuyển đổi = 1, Rời bỏ = 0) là một mẫu dữ liệu.
- Đặc trưng lấy từ `ChiTietLead` tại thời điểm chốt kết quả. Không dùng họ tên, SĐT, email, `DiemDuDoan`.
- Nguồn dữ liệu: `D:\Du_lieu_mo_phong_lead_TIW (1).xlsx`.

## Pipeline (phải giữ đúng thứ tự, đóng gói bằng `imblearn.Pipeline` + `joblib`)
1. Tạo cờ `ThieuBandDiemHienTai` (1 nếu `BandDiemHienTai` NULL).
2. Giới hạn ngoại lai (capping):
   - `SoNgayDenHanThi` nằm trong [0, 1095];
   - các cột đếm và số ngày không âm.
3. One-Hot cho `NguonLead`, `KenhTiepCan`; `StandardScaler` cho các cột số.
4. `KNNImputer(weights="distance", k=20)` cho các cột số còn thiếu.
5. **SMOTE-NC chỉ trên tập huấn luyện** (không bao giờ trên tập kiểm định hoặc kiểm tra).
6. Mô hình.

- Loại `DoiTuong` (tương quan cao với `Tuoi`, |r| > 0,8). Vẫn nhận `DoiTuong` trong request API nhưng không đưa vào mô hình.
- Chia dữ liệu **theo thời gian** 70% / 15% / 15% (huấn luyện / kiểm định / kiểm tra).
- Các mô hình đã so sánh: Logistic Regression, Decision Tree, Random Forest, XGBoost.
- **Mô hình triển khai: Logistic Regression, C = 0,01, penalty L1, ngưỡng phân loại 0,507** (Recall ≈ 0,695; AUC-ROC ≈ 0,647 trên tập kiểm tra).
- Cấu hình ở `ml-service/models/cau_hinh_mo_hinh.json`. Phiên bản hiện tại: `LogReg-v1.0`.

## API (Bảng 3.42)
- Endpoint: `POST /predict`, nhận một hoặc nhiều lead.
- **Request** — mỗi lead gồm `MaLead` và các đặc trưng:
  - `NguonLead`, `KenhTiepCan`, `DaTungLaKhachHang`;
  - `BandDiemHienTai`, `MucTieuBandDiem`, `DaLamTestDauVao`;
  - `DoiTuong`, `Tuoi`, `SoNgayDenHanThi`;
  - `SoLanTuongTac`, `SoNgayTuLanTuongTacGanNhat`, `SoNgayTuKhiTaoLead`.
- **Response:**
  - mỗi lead có `MaLead`, `XacSuatChuyenDoi` (0–100), `UuTien`;
  - kèm `PhienBanModel` và `NguongPhanLoai`.
- Thiếu trường bắt buộc hoặc sai định dạng: trả mã lỗi 422 kèm thông báo. CRM hiển thị lỗi cho TVV (IT_02).
- Timeout phía CRM là 3 giây. Hết thời gian thì xử lý graceful (IT_03, UAT_14).

## Tích hợp CRM
- Trước khi gọi API, lớp Business tính lại đặc trưng của lead đang xử lý theo Bảng 3.19.
- Kết quả được lưu như sau:
  - `Lead.DiemDuDoan = XacSuatChuyenDoi / 100`;
  - `NgayDuDoan = thời điểm gọi`;
  - `PhienBanModel`.
- Chấm lại hằng ngày lúc **06:00**, khi TVV mở danh sách (nếu điểm cũ) và sau khi ghi nhận tương tác hoặc sửa lead.
- Lead đã kết thúc không chấm lại; giữ điểm tại thời điểm chốt.
- **Mức điểm** (cấu hình `DuDoan:NguongCao` / `NguongThap`):
  - Cao ≥ 70%;
  - Trung bình từ 40% đến dưới 70%;
  - Thấp < 40%.
  - Màu ô điểm: Cao xanh, Trung bình vàng, **Thấp đỏ**.
- Trang "Xem chi tiết điểm" (UAT_13, Hình 3.25) hiển thị:
  - điểm %, mức, thời điểm cập nhật;
  - biểu đồ biến động điểm;
  - bảng dữ liệu đầu vào;
  - mức độ quan trọng của đặc trưng (hệ số mô hình).
  - Điểm ở danh sách và ở trang chi tiết phải là cùng một giá trị.
