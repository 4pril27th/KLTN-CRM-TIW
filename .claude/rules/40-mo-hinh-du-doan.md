# Mô hình dự đoán khả năng chuyển đổi
(Khóa luận mục 2.3, 3.4.1–3.4.7; Bảng 3.34, 3.45; notebook `D:\KLTN_mo_hinh_du_doan_chuyen_doi (5).ipynb`)

## Dữ liệu và đơn vị quan sát
- Mỗi lead đã có kết quả (Đã chuyển đổi = 1, Rời bỏ = 0) là một mẫu dữ liệu.
- Đặc trưng lấy từ `ChiTietLead` tại thời điểm chốt kết quả. Không dùng họ tên, SĐT, email, `DiemDuDoan`.
- Nguồn dữ liệu: `D:\Du_lieu_mo_phong_lead_TIW (1).xlsx` (cơ sở Nguyễn Văn Cừ, bản sao `ml-service/data/Du_lieu_mo_phong_lead_TIW_CS01_goc.xlsx`), mở rộng bằng `tools/seed/mo_rong_du_lieu_huan_luyen.py` thành `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx`:
  - 7.350 lead của 3 cơ sở (CS01 2.500, CS02 3.300, CS03 1.550), 31.752 lần tương tác; 6.637 lead có nhãn (tỉ lệ chuyển đổi 26,2%);
  - `tools/seed/dieu_chinh_tuong_tac.py` giới hạn mỗi lead tối đa 8 lần tương tác (trung bình 4,3) và cân tỉ lệ chuyển đổi từng tư vấn viên theo tháng trong khoảng 10–30%.

## Pipeline (phải giữ đúng thứ tự, đóng gói bằng `imblearn.Pipeline` + `joblib`)
1. Tạo cờ `ThieuBandDiemHienTai` (1 nếu `BandDiemHienTai` NULL).
2. Giới hạn ngoại lai (capping):
   - `SoNgayDenHanThi` nằm trong [0, 1095];
   - các cột đếm và số ngày không âm.
3. One-Hot cho `NguonLead`, `KenhTiepCan`; `StandardScaler` cho các cột số.
4. `KNNImputer(weights="distance")` cho các cột số còn thiếu; k chọn bằng kiểm tra masking trong {3, 5, 10, 20} (dữ liệu hiện tại: **k = 5**).
5. **SMOTE-NC chỉ trên tập huấn luyện** (không bao giờ trên tập kiểm định hoặc kiểm tra).
6. Mô hình.

- Loại đặc trưng trong mỗi cặp |r| > 0,8 (giữ đặc trưng có information gain cao hơn). Dữ liệu hiện tại loại `DoiTuong` (r = 0,84 với `Tuoi`) và `SoLanTuongTac` (r = 0,86 với `SoNgayTuKhiTaoLead`: lead mở càng lâu càng được liên hệ nhiều lần).
- Loại thêm `SoNgayTuKhiTaoLead` vì **lệch thời điểm giữa huấn luyện và dự đoán** (`LOAI_LECH_THOI_DIEM` trong `ml-service/app/features.py`): lúc huấn luyện là số ngày từ khi tạo đến khi chốt kết quả (cả vòng đời lead, lead rời bỏ sớm có giá trị rất nhỏ), lúc dự đoán là tuổi hiện tại của lead đang xử lý, nên lead vừa tạo bị trừ điểm nặng. Còn **10 đặc trưng** (19 cột sau mã hóa). API vẫn nhận đủ 12 đặc trưng trong request nhưng không đưa ba cột này vào mô hình. Không đưa lại `SoLanTuongTac` vì có cùng vấn đề.
- Chia dữ liệu **theo thời gian** 70% / 15% / 15% (huấn luyện / kiểm định / kiểm tra).
- Các mô hình đã so sánh: Logistic Regression, Decision Tree, Random Forest, XGBoost.
- Chọn mô hình trên tập kiểm định: ưu tiên Recall, rồi AUC-ROC, với sàn Precision 1,25 × tỉ lệ chuyển đổi nền.
- **Mô hình triển khai: Decision Tree, `max_depth` = 6, `min_samples_split` = 50, `min_samples_leaf` = 20, ngưỡng phân loại 0,371** (kiểm định ở ngưỡng 0,5: Recall 0,652 / AUC 0,668; tập kiểm tra ở ngưỡng đã chọn: Recall 0,745, Precision 0,345, F1 0,471, AUC-ROC 0,626). Cây có 36 lá nên điểm chỉ có khoảng 30 mức khác nhau.
- Cấu hình ở `ml-service/models/cau_hinh_mo_hinh.json`. Phiên bản hiện tại: `DTree-v2.1` (v2.0 là Random Forest còn dùng `SoNgayTuKhiTaoLead`).

## API (Bảng 3.45)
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
- Trước khi gọi API, lớp Business tính lại đặc trưng của lead đang xử lý theo Bảng 3.21.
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
  - đóng góp của từng đặc trưng vào điểm của lead (điểm %, theo đường đi trên cây; `POST /explain`) và mức độ quan trọng của đặc trưng (permutation importance).
  - Điểm ở danh sách và ở trang chi tiết phải là cùng một giá trị.
