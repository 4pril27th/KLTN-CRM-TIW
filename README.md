# TIW CRM — Ứng dụng web Quản lý quan hệ khách hàng cho Hệ thống Anh ngữ The IELTS Workshop, tích hợp mô hình dự đoán khách hàng tiềm năng

Sản phẩm của khóa luận tốt nghiệp (Nguyễn Sơn Anh — HTTTQL 65A, NEU). Triển khai cho cơ sở Nguyễn Văn Cừ (Hà Nội), thiết kế đa cơ sở.

> **Dữ liệu mô phỏng.** Lead / ChiTietLead / LichSuChamSoc lấy nguyên từ `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx` (2.500 lead LD00001–LD02500, 10.723 lần tương tác, trích xuất lúc 03/11/2026 06:00): giữ nguyên ngày tạo, tư vấn viên, trạng thái, khách hàng cũ và đặc trưng; chỉ bổ sung họ tên, SĐT mà file cố ý bỏ trống. Bổ sung 508 lead mô phỏng (mã sau LD02500, tạo 01–09/2026, đã có kết quả trước ngày trích xuất, **không thuộc dữ liệu huấn luyện**): 200 lead chuyển đổi và 8 lead rời bỏ được chăm sóc dày (điểm ≥ 70%), 300 lead rời bỏ sau khi mất liên lạc nhiều tuần (điểm < 40%), vì điểm mô hình trên file dồn quanh 50% nên file gần như không có hai nhóm này. Từ 03/11/2026 đến ngày sinh dữ liệu, `tools/seed/generate_seed.py` **mô phỏng tiếp vận hành**: ~4 lead mới/ngày (hồ sơ lấy mẫu từ phân phối của file) chia cho tư vấn viên đang ít lead nhất, mỗi lead đang xử lý được liên hệ ít nhất 2 ngày/lần (~10–13 lần tương tác/người/ngày), lead để lâu dễ chốt hơn, một phần lead chốt kết quả (xác suất đăng ký theo điểm mô hình). Lead đã có kết quả trong file không bị thay đổi. Các bảng còn lại (người dùng, khách hàng, học viên, lớp, ghi danh, yêu cầu hỗ trợ, tri ân) được sinh nhất quán với lead (khách hàng cũ mã 13–897, lead đã chuyển đổi...). Điểm dự đoán của mọi lead do chính mô hình đã huấn luyện chấm. Không phải dữ liệu thật của trung tâm.

## Ảnh giao diện

Chụp từ bản chạy local trên dữ liệu mô phỏng (1440×900). Đủ 19 ảnh trong [`docs/anh-giao-dien`](docs/anh-giao-dien).

| | |
|---|---|
| <img src="docs/anh-giao-dien/02-tvv-tong-quan.png" width="420"><br>Tư vấn viên: tổng quan; lead ưu tiên liên hệ hôm nay (lead mới chưa liên hệ đứng đầu, kèm SĐT và kênh tiếp cận) | <img src="docs/anh-giao-dien/03-tvv-lead-cua-toi.png" width="420"><br>Lead của tôi: sắp theo điểm dự đoán, SĐT che kèm nút hiện, phân trang « ‹ 1 2 3 … n-1 n › » |
| <img src="docs/anh-giao-dien/04-tvv-lead-diem-thap.png" width="420"><br>Khung điểm đổi màu theo mức (thấp: đỏ) | <img src="docs/anh-giao-dien/08-tvv-bien-dong-diem.png" width="420"><br>Điểm dự đoán của một lead và biến động theo ngày |
| <img src="docs/anh-giao-dien/05-tvv-tao-lead.png" width="420"><br>Tạo lead: kiểm tra trùng SĐT, ô ngày dd/mm/yyyy | <img src="docs/anh-giao-dien/07-tvv-diem-du-doan.png" width="420"><br>Phân bố điểm dự đoán |
| <img src="docs/anh-giao-dien/09-cskh-tong-quan.png" width="420"><br>CSKH: tổng quan | <img src="docs/anh-giao-dien/11-cskh-khach-hang.png" width="420"><br>CSKH: khách hàng |
| <img src="docs/anh-giao-dien/14-qlcs-quan-ly-lead.png" width="420"><br>Quản lý cơ sở: lead toàn cơ sở, phân công | <img src="docs/anh-giao-dien/15-qlcs-bao-cao.png" width="420"><br>Báo cáo BC_01 |
| <img src="docs/anh-giao-dien/16-bgd-tong-quan.png" width="420"><br>Ban giám đốc: tổng quan hệ thống | <img src="docs/anh-giao-dien/17-bgd-bao-cao-bc03.png" width="420"><br>BC_03 dự đoán theo mức điểm (tháng 9/2026) |
| <img src="docs/anh-giao-dien/18-hop-xac-nhan.png" width="420"><br>Hộp xác nhận riêng thay cho `confirm()` của trình duyệt (thao tác nguy hiểm: biểu tượng và nút đỏ) | <img src="docs/anh-giao-dien/19-loi-nhap-lieu.png" width="420"><br>Báo lỗi tiếng Việt ngay dưới từng ô, kèm khung tổng hợp, thay cho bong bóng "Please fill out this field" |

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

**Cách nhanh nhất:** nháy đúp file **`Mo-TIW-CRM.cmd`** ở thư mục gốc dự án. Hoặc trong PowerShell (ở thư mục nào cũng được):

```powershell
C:\Users\Admin\tiw-crm\scripts\chay-local.ps1      # hoặc .\scripts\chay-local.ps1 khi đang ở thư mục gốc
```

Script sẽ: tạo môi trường Python cho `ml-service` (nếu chưa có), mở dịch vụ dự đoán ở `http://127.0.0.1:8000` trong một cửa sổ riêng, chạy web ở **http://localhost:5080** và tự mở trình duyệt khi web sẵn sàng. Nếu app đang chạy sẵn, script chỉ mở trình duyệt (không chạy bản thứ hai, tránh lỗi trùng cổng). Lần chạy đầu ứng dụng tự tạo CSDL `TIW_CRM` (EF migration) và nạp dữ liệu mô phỏng (~1 phút). Dừng app: Ctrl+C trong cửa sổ web và đóng cửa sổ dịch vụ dự đoán.

Lưu ý: nháy đúp trực tiếp file `.ps1` sẽ chỉ mở nó trong Notepad (mặc định của Windows), nên hãy dùng `Mo-TIW-CRM.cmd`.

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

Ứng dụng không ghi nhớ đăng nhập: mỗi lần mở lại app (hoặc đóng hẳn trình duyệt) đều phải đăng nhập lại.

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
| Số điện thoại đầy đủ (danh sách hiện dạng che `0901 ••• 567`, bấm biểu tượng mắt để hiện) | lead mình phụ trách | khách hàng trong cơ sở | lead, khách hàng trong cơ sở | toàn bộ |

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
dotnet test                                                                  # 35 ca: UT_01–03, IT_01–03 và quy tắc nghiệp vụ
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py                     # UAT_01–UAT_36 (trừ UAT_14) trên app đang chạy
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py --khong-ml          # UAT_14: chạy khi đã TẮT dịch vụ dự đoán
ml-service\.venv\Scripts\python ml-service\smoke_test.py                      # kiểm tra nhanh dịch vụ dự đoán
```

Script E2E đặt tên kiểm tra theo đúng mã test case trong khóa luận (Bảng 3.46–3.51), cuối cùng in bảng tổng hợp từng UAT kèm mức ưu tiên và tiêu chí chấp nhận (100% ca Cao đạt, tổng ≥ 90%). Kết quả lần chạy gần nhất (12/12/2026): **36/36 UAT đạt** (116 kiểm tra + 5 kiểm tra UAT_14). UAT_36 (mức độ dễ sử dụng) chỉ kiểm tra tự động được phần thay thế; đánh giá thật cần một người dùng chưa từng dùng hệ thống. Script tạo thêm dữ liệu, chạy xong nên drop DB để app seed lại:

```powershell
dotnet ef database drop --force --project src/TIW.Crm.Data --startup-project src/TIW.Crm.Web
```

Hộp xác nhận và thông báo lỗi nhập liệu được kiểm tra trên Edge thật (khóa tài khoản, đổi trạng thái lead, hủy yêu cầu, ô ngày sai, ô bắt buộc bỏ trống…): không còn hộp thoại hay bong bóng mặc định của trình duyệt, không có lỗi JavaScript.

Quy tắc phát triển bám theo khóa luận (kiến trúc, use case, CSDL, mô hình, giao diện, danh sách UAT) nằm trong `.claude/rules/`.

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

- Mô hình được chọn (Logistic Regression, điều chuẩn L1 mạnh) cho điểm dồn quanh 40–60%, nên với ngưỡng mức điểm của BC_03 (Cao ≥ 70%, Thấp < 40%) lead "Cao" chỉ chiếm phần nhỏ (ví dụ tháng 9/2026: 17/100 lead). Đây là đặc điểm của mô hình đã chọn trong khóa luận, không phải lỗi hiển thị; có thể chỉnh ngưỡng trong `DuDoan:NguongCao` / `NguongThap`.
- Dữ liệu được mô phỏng đến lúc chạy `generate_seed.py`. Lúc sinh, mọi lead đang xử lý đều mới được liên hệ trong vòng 2 ngày. Nếu mở ứng dụng nhiều ngày sau đó mà không làm mới, lead đang xử lý sẽ dần "quá 3 ngày chưa tương tác" (vì không ai ghi nhận thêm) và điểm giảm theo số ngày không tương tác. Chạy `.\scripts\lam-moi-du-lieu.ps1` để mô phỏng tiếp đến hôm nay.
