# Mô hình dự đoán khả năng chuyển đổi
(Khóa luận mục 2.3, 3.4.1–3.4.7; Bảng 3.34, 3.45; notebook `D:\KLTN_mo_hinh_du_doan_chuyen_doi (5).ipynb`)

## Dữ liệu và đơn vị quan sát
- Mỗi lead đã có kết quả (Đã chuyển đổi = 1, Rời bỏ = 0) là một mẫu dữ liệu.
- Đặc trưng lấy từ `ChiTietLead` tại thời điểm chốt kết quả. Không dùng họ tên, SĐT, email, `DiemDuDoan`.
- Nguồn dữ liệu: `D:\Du_lieu_mo_phong_lead_TIW (1).xlsx` (cơ sở Nguyễn Văn Cừ, bản sao `ml-service/data/Du_lieu_mo_phong_lead_TIW_CS01_goc.xlsx`), mở rộng bằng `tools/seed/mo_rong_du_lieu_huan_luyen.py` thành `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx`:
  - 7.350 lead của 3 cơ sở (CS01 2.500, CS02 3.300, CS03 1.550), 31.752 lần tương tác; 6.637 lead có nhãn (tỉ lệ chuyển đổi 26,2%);
  - `tools/seed/dieu_chinh_tuong_tac.py` giới hạn mỗi lead tối đa 8 lần tương tác (trung bình 4,3) và cân tỉ lệ chuyển đổi từng tư vấn viên theo tháng trong khoảng 10–30%;
  - `tools/seed/them_dac_trung_moi.py` (dữ liệu **v3.0**) thêm `Lead.MaLeadTruoc` và 3 cột `ChiTietLead`: `KhachHangQuayLai` (Có/Không; người từng rời bỏ nay đăng ký lại được mô phỏng ngẫu nhiên ~7,7% lead, không phụ thuộc nhãn), `SoNgayTuLanLienLacDuocGanNhat`, `SoLanKhongNgheMayLienTiep` (lead có nhãn không tính lần tương tác chốt kết quả).

## Pipeline (phải giữ đúng thứ tự, đóng gói bằng `imblearn.Pipeline` + `joblib`)
1. Tạo cờ `ThieuBandDiemHienTai` (1 nếu `BandDiemHienTai` NULL).
2. Giới hạn ngoại lai (capping):
   - `SoNgayDenHanThi` nằm trong [0, 1095];
   - các cột đếm và số ngày không âm.
3. One-Hot cho `NguonLead`, `KenhTiepCan`; **`OrdinalEncoder`** cho `KhachHangQuayLai` (thứ tự Không = 0, Có = 1); `StandardScaler` cho các cột số.
4. `KNNImputer(weights="distance")` cho các cột số còn thiếu; k chọn bằng kiểm tra masking trong {3, 5, 10, 20} (dữ liệu hiện tại: **k = 10**).
5. **SMOTE-NC chỉ trên tập huấn luyện** (không bao giờ trên tập kiểm định hoặc kiểm tra).
6. Mô hình.

- Loại đặc trưng trong mỗi cặp |r| > 0,8 (giữ đặc trưng có information gain cao hơn). Dữ liệu hiện tại loại `DoiTuong` (r = 0,84 với `Tuoi`).
- `SoNgayTuKhiTaoLead` **không phải đặc trưng ứng viên** (không có trong `FEATURES_RAW`, API không nhận): lúc huấn luyện là cả vòng đời lead đến khi chốt, lúc dự đoán là tuổi hiện tại của lead đang xử lý. Cột vẫn lưu trong `ChiTietLead` để hiển thị (không xóa khỏi CSDL).
- Không đưa vào mô hình (`LOAI_KHOI_MO_HINH` trong `ml-service/app/features.py`):
  - `SoLanTuongTac`: **lệch thời điểm giữa huấn luyện và dự đoán** (lúc huấn luyện đếm đủ cả vòng đời lead, gồm lần chốt kết quả và cuộc gọi không nghe máy; lúc dự đoán chỉ đếm đến hiện tại, nên lead vừa tạo bị trừ điểm). Trên tập huấn luyện số lần tương tác tương quan r = 0,86 với độ dài vòng đời lead;
  - `SoNgayTuLanTuongTacGanNhat`: lúc huấn luyện tính cả **lần tương tác chốt kết quả** (rò rỉ nhãn: lead chốt sớm luôn bằng 0) và coi cuộc gọi không nghe máy như một lần tương tác, nên ý nghĩa bị đảo ngược. Thay bằng `SoNgayTuLanLienLacDuocGanNhat` và `SoLanKhongNgheMayLienTiep` (không tính lần chốt; gọi không được thì điểm giảm). Cột cũ vẫn lưu để nhắc TVV liên hệ.
- Còn **12 đặc trưng** (21 cột sau mã hóa): NguonLead, KenhTiepCan, DaTungLaKhachHang, KhachHangQuayLai, BandDiemHienTai, MucTieuBandDiem, DaLamTestDauVao, Tuoi, SoNgayDenHanThi, SoNgayTuLanLienLacDuocGanNhat, SoLanKhongNgheMayLienTiep, ThieuBandDiemHienTai. API nhận đủ **14 đặc trưng** trong request.
- Chia dữ liệu **theo thời gian** 70% / 15% / 15% (huấn luyện / kiểm định / kiểm tra).
- Các mô hình đã so sánh: Logistic Regression, Decision Tree, Random Forest, XGBoost.
- Chọn mô hình trên tập kiểm định: ưu tiên Recall, rồi AUC-ROC, với sàn Precision 1,25 × tỉ lệ chuyển đổi nền.
- **Mô hình triển khai: Logistic Regression, phạt L1, `C` = 0,01, solver liblinear, ngưỡng phân loại 0,437** (kiểm định ở ngưỡng 0,5: Recall 0,589 / Precision 0,292 / AUC 0,631; tập kiểm tra ở ngưỡng đã chọn: Recall 0,810, Precision 0,338, F1 0,477, AUC-ROC 0,634). Decision Tree có Recall kiểm định cao hơn (0,781) nhưng không qua sàn Precision (0,281).
- Hệ số chính: `NguonLead_Giới thiệu` +0,52, `KenhTiepCan_Form website` −0,40, `SoNgayDenHanThi` −0,17, `SoNgayTuLanLienLacDuocGanNhat` −0,16, `SoLanKhongNgheMayLienTiep` −0,08. Phạt L1 đưa hệ số `KhachHangQuayLai` (r = 0,74 với `DaTungLaKhachHang`), `MucTieuBandDiem`, `Tuoi` về 0.
- Điểm liên tục nhưng dồn quanh 50% (lead đang xử lý khoảng 26–70%), nên gần như không có lead mức Cao.
- Cấu hình ở `ml-service/models/cau_hinh_mo_hinh.json`. Phiên bản hiện tại: `LogReg-v3.0` (v2.1 là Decision Tree dùng `SoNgayTuLanTuongTacGanNhat`; v2.0 là Random Forest còn dùng `SoNgayTuKhiTaoLead`).

## API (Bảng 3.45)
- Endpoint: `POST /predict`, nhận một hoặc nhiều lead.
- **Request** — mỗi lead gồm `MaLead` và các đặc trưng:
  - `NguonLead`, `KenhTiepCan`, `DaTungLaKhachHang`, `KhachHangQuayLai` ("Có"/"Không");
  - `BandDiemHienTai`, `MucTieuBandDiem`, `DaLamTestDauVao`;
  - `DoiTuong`, `Tuoi`, `SoNgayDenHanThi`;
  - `SoLanTuongTac`, `SoNgayTuLanTuongTacGanNhat`;
  - `SoNgayTuLanLienLacDuocGanNhat`, `SoLanKhongNgheMayLienTiep` (số nguyên ≥ 0).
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
  - đóng góp của từng đặc trưng vào điểm của lead (điểm %, theo hệ số Logistic Regression so với lead trung bình của tập huấn luyện, tổng các đóng góp + mức nền = điểm; `POST /explain`) và mức độ quan trọng của đặc trưng (permutation importance);
  - các thông tin không đưa vào mô hình (đối tượng, số lần tương tác, số ngày từ lần tương tác gần nhất "dùng để nhắc liên hệ", số ngày từ khi tạo lead) ghi riêng là tham khảo.
  - Điểm ở danh sách và ở trang chi tiết phải là cùng một giá trị.
