# TIW CRM — Ứng dụng web Quản lý quan hệ khách hàng cho Hệ thống Anh ngữ The IELTS Workshop, tích hợp mô hình dự đoán khách hàng tiềm năng

Sản phẩm của khóa luận tốt nghiệp (Nguyễn Sơn Anh — HTTTQL 65A, NEU). Triển khai cho cơ sở Nguyễn Văn Cừ (Hà Nội), thiết kế đa cơ sở.

> **Dữ liệu mô phỏng.** Lead / ChiTietLead / LichSuChamSoc lấy nguyên từ `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx` (2.500 lead LD00001–LD02500, 10.723 lần tương tác, trích xuất lúc 03/11/2026 06:00): giữ nguyên ngày tạo, tư vấn viên, trạng thái, khách hàng cũ và đặc trưng; chỉ bổ sung họ tên, SĐT mà file cố ý bỏ trống. Từ 03/11/2026 đến ngày sinh dữ liệu, `tools/seed/generate_seed.py` **mô phỏng tiếp vận hành** theo nhịp của file: tư vấn viên chăm sóc lead hằng ngày (~6–10 lần tương tác/người/ngày), ~5 lead mới/ngày (hồ sơ lấy mẫu từ phân phối của file), một phần lead chốt kết quả (xác suất đăng ký theo điểm mô hình). Lead đã có kết quả trong file không bị thay đổi. Các bảng còn lại (người dùng, khách hàng, học viên, lớp, ghi danh, yêu cầu hỗ trợ, tri ân) được sinh nhất quán với lead (khách hàng cũ mã 13–897, lead đã chuyển đổi...). Điểm dự đoán của mọi lead do chính mô hình đã huấn luyện chấm. Không phải dữ liệu thật của trung tâm.

## Kiến trúc

```
Trình duyệt ──HTTP──▶ TIW.Crm.Web  (Tầng trình bày: ASP.NET Core MVC + Razor, cookie auth, RBAC)
                         │
                         ▼
                      TIW.Crm.Business (Tầng nghiệp vụ: quy tắc pipeline, chuyển đổi lead, chấm điểm, báo cáo...)
                         │                         │  HTTP POST /predict (JSON, timeout 3 giây)
                         ▼                         ▼
                      TIW.Crm.Data            ml-service (FastAPI + scikit-learn)
                      (EF Core → SQL Server)   Logistic Regression C=0,01 L1, ngưỡng 0,507
```

| Thành phần | Công nghệ | Thư mục |
|---|---|---|
| Ứng dụng web CRM | ASP.NET Core 9 MVC, Razor | `src/TIW.Crm.Web` |
| Tầng nghiệp vụ | C# class library | `src/TIW.Crm.Business` |
| Tầng dữ liệu | EF Core 9, SQL Server, migration | `src/TIW.Crm.Data` |
| Dịch vụ dự đoán | FastAPI, scikit-learn 1.8, imbalanced-learn, XGBoost | `ml-service` |
| Kiểm thử | xUnit (UT/IT), Python E2E (UAT) | `tests` |

## Chạy trên máy local

**Cần có:** .NET SDK 9, SQL Server (instance mặc định `localhost`, đăng nhập Windows), Python 3.11+.

```powershell
cd tiw-crm
.\scripts\chay-local.ps1
```

Script sẽ: tạo môi trường Python cho `ml-service` (nếu chưa có), mở dịch vụ dự đoán ở `http://127.0.0.1:8000` trong một cửa sổ riêng, rồi chạy web ở **http://localhost:5080**. Lần chạy đầu ứng dụng tự tạo CSDL `TIW_CRM` (EF migration) và nạp dữ liệu mô phỏng (~1 phút).

Chạy thủ công từng phần:

```powershell
# 1) dịch vụ dự đoán
cd ml-service
python -m venv .venv; .venv\Scripts\pip install -r requirements.txt
.venv\Scripts\python -m uvicorn app.main:app --port 8000      # tài liệu API: http://127.0.0.1:8000/docs

# 2) ứng dụng web (cửa sổ khác, tại thư mục gốc)
dotnet run --project src\TIW.Crm.Web --launch-profile http
```

Nếu SQL Server là bản Express, sửa `ConnectionStrings:CrmDb` trong `src/TIW.Crm.Web/appsettings.json` thành `Server=localhost\SQLEXPRESS;...`.
Khởi tạo lại dữ liệu ban đầu: dừng web rồi chạy `.\scripts\khoi-tao-lai-csdl.ps1`.
Làm mới dữ liệu mô phỏng đến **thời điểm hiện tại** (nên chạy khi mở app sau nhiều ngày, để lead không bị "bỏ quên"): dừng web, chạy `.\scripts\lam-moi-du-lieu.ps1`, rồi chạy lại `.\scripts\chay-local.ps1`.
Đối chiếu dữ liệu trong CSDL với file Excel và với mô hình: `ml-service\.venv\Scripts\python tools\seed\kiem_tra_du_lieu.py`.

### Tài khoản dùng thử (mật khẩu chung `Tiw@2026`)

| Tài khoản | Họ tên | Vai trò |
|---|---|---|
| `thuha`, `quangvinh`, `hongnhung`, `ducthang`, `minhanh` | 5 tư vấn viên (mã ND002–ND006 trong file dữ liệu) | Tư vấn viên |
| `minhkhoa`, `mailinh` | Trần Minh Khoa, Đặng Mai Linh | Nhân viên CSKH & quản lý lớp học |
| `hongvan` | Lương Thị Hồng Vân | Quản lý cơ sở Nguyễn Văn Cừ |
| `quocbao` | Ngô Quốc Bảo | Ban Giám đốc (toàn hệ thống) |

## Phân quyền theo vai trò (RBAC)

| Chức năng | TVV | CSKH | QLCS | BGD |
|---|:-:|:-:|:-:|:-:|
| Lead của tôi, tạo/sửa lead, ghi nhận chăm sóc, chuyển đổi (UC_07, UC_08) | ✔ (chỉ lead mình phụ trách) | | | |
| Lead toàn cơ sở / hệ thống, phân công lead (UAT_25) | | | ✔ cơ sở | ✔ toàn bộ |
| Điểm dự đoán | ✔ | | ✔ | ✔ |
| Tra cứu khách hàng, học viên, khóa học (UC_09) | ✔ | ✔ | ✔ | ✔ |
| Quản lý khách hàng, học viên, ghi danh, lớp học (UC_10–13) | | ✔ | xem | xem |
| Yêu cầu hỗ trợ (UC_14), thực hiện tri ân | | ✔ | xem | xem |
| Chương trình tri ân (UC_06), khóa học (UC_05) | | xem | ✔ | ✔ |
| Người dùng (UC_03) | | | ✔ TVV/CSKH trong cơ sở | ✔ mọi vai trò |
| Cơ sở (UC_04), danh mục nguồn lead (UAT_34) | | | | ✔ |
| Báo cáo BC_01 / BC_02 / BC_03 | | | ✔ cơ sở | ✔ toàn bộ / theo cơ sở |

Phạm vi dữ liệu được kiểm tra ở tầng nghiệp vụ (không chỉ ẩn menu). Phiên đăng nhập được kiểm tra lại mỗi request: khóa tài khoản hay đổi vai trò có hiệu lực ngay.

## Luồng chấm điểm dự đoán

1. `ChiTietLead` giữ 12 đặc trưng gốc. Các cột dẫn xuất (tuổi, số ngày đến hạn thi, số lần tương tác, số ngày từ lần tương tác gần nhất, số ngày từ khi tạo lead, đã từng là khách hàng) được tính lại theo đúng công thức của notebook mỗi khi ghi nhận tương tác, sửa lead, và trước khi gọi dịch vụ dự đoán.
2. Tầng nghiệp vụ gửi lô đặc trưng sang `POST /predict`. API áp dụng đúng `chuan_bi_dac_trung()` của notebook (capping hạn thi [0; 1.095], cờ `ThieuBandDiemHienTai`, bỏ `DoiTuong`) rồi chạy pipeline đã lưu (StandardScaler → One-Hot → KNNImputer k=20 → Logistic Regression).
3. Kết quả ghi đè `Lead.DiemDuDoan` (0–1, DECIMAL(4,2)), `NgayDuDoan`, `PhienBanModel`. Lead đã kết thúc giữ nguyên đặc trưng và điểm tại thời điểm chốt.
4. Tác vụ nền chấm lại toàn bộ lead đang xử lý lúc **06:00** mỗi ngày (và chạy bù khi ứng dụng khởi động). Khi mở danh sách lead, điểm cũ được chấm lại ngay (sơ đồ tuần tự Hình 3.6).
5. Dịch vụ dự đoán không phản hồi (timeout 3 giây): danh sách vẫn hoạt động, ẩn điểm và báo "Điểm dự đoán tạm thời chưa khả dụng", lỗi ghi vào `src/TIW.Crm.Web/logs/` (UAT_14, IT_03).
6. Trang điểm dự đoán có thêm: biến động điểm 8 ngày (tính lại từ lịch sử chăm sóc, vì CSDL chỉ lưu điểm mới nhất — mục 3.3.3), đóng góp của từng đặc trưng (hệ số × giá trị chuẩn hóa, `POST /explain`) và permutation importance của mô hình.

Huấn luyện lại mô hình (tái hiện đúng notebook, cho ra cùng kết quả: Recall 0,695 / AUC 0,647 trên tập kiểm tra):

```powershell
cd ml-service; .venv\Scripts\python train.py
```

## Kiểm thử

```powershell
dotnet test                                                        # 33 ca: UT_01–03, IT_01–03 và quy tắc nghiệp vụ
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py           # 66 kiểm tra UAT trên app đang chạy (sẽ tạo thêm dữ liệu)
ml-service\.venv\Scripts\python ml-service\smoke_test.py            # kiểm tra nhanh dịch vụ dự đoán
```

## Ghi chú thiết kế CSDL

Các bảng, kiểu dữ liệu và ràng buộc bám theo mục 3.3 (Bảng 3.15–3.30, sơ đồ DSD). Khóa chính VARCHAR(10) sinh bằng SEQUENCE (`LD00001`, `KH00001`, `HV00001`...). Mọi khóa ngoại NO ACTION; tài khoản không xóa vật lý. Một số điểm phải bổ sung để thực hiện được các use case / UAT đã đặc tả:

| Bổ sung | Lý do |
|---|---|
| `NguoiDung.BatBuocDoiMatKhau` | UC_03: buộc đổi mật khẩu ở lần đăng nhập đầu |
| `Lead`: `SDT` (UNIQUE), `ThoiHanThi`, `NgayTao`, `MaKhachHang`, `NgayDuDoan`, `PhienBanModel` | Có trong mô tả mục 3.3.2 / Bảng 3.19 và DSD nhưng thiếu trong Bảng 3.17 |
| `ChiTietLead.DaLamTestDauVao` | Có trong Bảng 3.18 và dữ liệu huấn luyện |
| `KhachHang.MaLead` cho phép NULL | Khách hàng cũ (mã 13–897 được lead tham chiếu) có từ trước khi có CRM nên không có bản ghi lead |
| `HocVien.MaLead`, `HocVien.TrangThai` | Mục 3.3.2 + UAT_15 (liên kết lead gốc); UC_11 (Đang học / Đã hoàn thành / Bảo lưu) |
| `LopHoc.SiSoToiDa` | UC_12: kiểm tra sĩ số còn trống |
| `HoatDongTriAn.TrangThai` | Sơ đồ UC 3.3: "Cập nhật trạng thái" chương trình tri ân |
| Bảng `DanhMucNguonLead` | UAT_34: Ban Giám đốc thêm nguồn lead (vd TikTok) |

`DieuKienApDung` lưu dạng văn bản chuẩn đọc được bằng máy, ví dụ `Hạng Thân thiết trở lên; Hoàn thành khóa học` hoặc `Hạng VIP trở lên; Định kỳ 90 ngày`, để hệ thống tự gợi ý khách hàng cần tri ân. Hạng thành viên: 1 khóa = Thường, 2 = Thân thiết, ≥ 3 = VIP (cấu hình `NghiepVu`).

## Lưu ý khi đọc kết quả

- Mô hình được chọn (Logistic Regression, điều chuẩn L1 mạnh) cho điểm dồn quanh 40–60%, nên với ngưỡng mức điểm của BC_03 (Cao ≥ 70%, Thấp < 40%) hầu như không có lead "Cao". Đây là đặc điểm của mô hình đã chọn trong khóa luận, không phải lỗi hiển thị; có thể chỉnh ngưỡng trong `DuDoan:NguongCao` / `NguongThap`.
- Dữ liệu được mô phỏng đến lúc chạy `generate_seed.py`. Nếu mở ứng dụng nhiều ngày sau đó mà không làm mới, lead đang xử lý sẽ dần "quá 3 ngày chưa tương tác" (vì không ai ghi nhận thêm) và điểm giảm theo số ngày không tương tác. Chạy `.\scripts\lam-moi-du-lieu.ps1` để mô phỏng tiếp đến hôm nay.
