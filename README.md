# TIW CRM — Ứng dụng web Quản lý quan hệ khách hàng cho Hệ thống Anh ngữ The IELTS Workshop, tích hợp mô hình dự đoán khách hàng tiềm năng

Sản phẩm của khóa luận tốt nghiệp (Nguyễn Sơn Anh — HTTTQL 65A, NEU). Triển khai cho cơ sở Nguyễn Văn Cừ (Hà Nội), thiết kế đa cơ sở.

> **Dữ liệu mô phỏng.** Lead / ChiTietLead / LichSuChamSoc lấy nguyên từ `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx` (2.500 lead LD00001–LD02500, 10.723 lần tương tác, trích xuất lúc 03/11/2026 06:00): giữ nguyên ngày tạo, tư vấn viên, trạng thái, khách hàng cũ và đặc trưng; chỉ bổ sung họ tên, SĐT mà file cố ý bỏ trống. Bổ sung 508 lead mô phỏng (mã sau LD02500, tạo 01–09/2026, đã có kết quả trước ngày trích xuất, **không thuộc dữ liệu huấn luyện**): 200 lead chuyển đổi và 8 lead rời bỏ được chăm sóc dày (điểm ≥ 70%), 300 lead rời bỏ sau khi mất liên lạc nhiều tuần (điểm < 40%), vì điểm mô hình trên file dồn quanh 50% nên file gần như không có hai nhóm này. Từ 03/11/2026 đến ngày sinh dữ liệu, `tools/seed/generate_seed.py` **mô phỏng tiếp vận hành**: ~4 lead mới/ngày (hồ sơ lấy mẫu từ phân phối của file) chia cho tư vấn viên đang ít lead nhất, mỗi lead đang xử lý được liên hệ ít nhất 2 ngày/lần (~10–13 lần tương tác/người/ngày), lead để lâu dễ chốt hơn, một phần lead chốt kết quả (xác suất đăng ký theo điểm mô hình). Lead đã có kết quả trong file không bị thay đổi. Các bảng còn lại (người dùng, khách hàng, học viên, lớp, ghi danh, yêu cầu hỗ trợ, tri ân) được sinh nhất quán với lead (khách hàng cũ mã 13–897, lead đã chuyển đổi...). Điểm dự đoán của mọi lead do chính mô hình đã huấn luyện chấm. Lead có khóa học dự kiến (và một phần có lớp dự kiến); lead chuyển đổi được ghi danh ngay vào lớp kèm tình trạng thanh toán (đã thanh toán hoặc một phần); mỗi khóa có nhiều lớp sắp khai giảng, gồm lớp kín chỗ, lớp còn chỗ và lớp chưa có học viên. Không phải dữ liệu thật của trung tâm.

## Ảnh giao diện

Chụp từ bản chạy local trên dữ liệu mô phỏng (rộng 1440 px). Đủ 33 ảnh trong [`docs/anh-giao-dien`](docs/anh-giao-dien).

| | |
|---|---|
| <img src="docs/anh-giao-dien/01-dang-nhap.png" width="420"><br>Đăng nhập (logo The IELTS Workshop) | <img src="docs/anh-giao-dien/02-tvv-tong-quan.png" width="420"><br>Tư vấn viên: tổng quan; **toàn bộ** lead chưa chăm sóc hôm nay, xếp theo số ngày chưa liên hệ rồi theo điểm |
| <img src="docs/anh-giao-dien/03-tvv-lead-cua-toi.png" width="420"><br>Lead của tôi: sắp theo điểm dự đoán, SĐT che kèm nút hiện, phân trang « ‹ 1 2 3 … n-1 n › » | <img src="docs/anh-giao-dien/04-tvv-lead-diem-thap.png" width="420"><br>Khung điểm đổi màu theo mức (thấp: đỏ) |
| <img src="docs/anh-giao-dien/05-tvv-tao-lead.png" width="420"><br>Tạo lead: ô "Khách hàng đăng ký lại" tự tick khi trùng họ tên + SĐT; khóa học, lớp dự kiến kèm sĩ số | <img src="docs/anh-giao-dien/06-tvv-chi-tiet-lead.png" width="420"><br>Chi tiết lead: khóa học, lớp dự kiến, khách hàng đăng ký lại, lịch sử chăm sóc |
| <img src="docs/anh-giao-dien/20-tvv-chuyen-doi-thanh-toan.png" width="420"><br>Chuyển đổi: khóa học/lớp điền sẵn, mục thanh toán học phí | <img src="docs/anh-giao-dien/20b-tvv-chuyen-doi-chua-thanh-toan.png" width="420"><br>Chưa thanh toán thì không cho chuyển đổi |
| <img src="docs/anh-giao-dien/07-tvv-diem-du-doan.png" width="420"><br>Phân bố điểm dự đoán | <img src="docs/anh-giao-dien/08-tvv-bien-dong-diem.png" width="420"><br>Điểm dự đoán của một lead và biến động theo ngày |
| <img src="docs/anh-giao-dien/21-tvv-phan-tich.png" width="420"><br>Phân tích cá nhân của tư vấn viên | <img src="docs/anh-giao-dien/09-cskh-tong-quan.png" width="420"><br>CSKH: tổng quan, yêu cầu mình phụ trách, học viên mới ghi danh |
| <img src="docs/anh-giao-dien/10-cskh-yeu-cau-ho-tro.png" width="420"><br>CSKH: bảng yêu cầu hỗ trợ của chính mình (tạo là tự nhận) | <img src="docs/anh-giao-dien/25-chuong-thong-bao.png" width="420"><br>Chuông thông báo (học viên mới, điều chuyển) |
| <img src="docs/anh-giao-dien/22-cskh-hoc-vien.png" width="420"><br>Học viên: lớp, band điểm hiện tại, trạng thái | <img src="docs/anh-giao-dien/22b-cskh-hoc-vien-moi.png" width="420"><br>Học viên mới (7 ngày) kèm lớp và tình trạng thanh toán |
| <img src="docs/anh-giao-dien/24-cskh-lop-hoc.png" width="420"><br>Lớp học: sĩ số / sĩ số tối đa, lớp kín chỗ | <img src="docs/anh-giao-dien/11-cskh-khach-hang.png" width="420"><br>CSKH: khách hàng |
| <img src="docs/anh-giao-dien/12-cskh-tri-an.png" width="420"><br>Hoạt động tri ân | <img src="docs/anh-giao-dien/23-cskh-phan-tich.png" width="420"><br>Phân tích cá nhân của CSKH |
| <img src="docs/anh-giao-dien/13-qlcs-tong-quan.png" width="420"><br>Quản lý cơ sở: tổng quan | <img src="docs/anh-giao-dien/14-qlcs-quan-ly-lead.png" width="420"><br>Lead toàn cơ sở, điều chuyển nhiều lead |
| <img src="docs/anh-giao-dien/27-qlcs-dieu-chuyen-lead.png" width="420"><br>Điều chuyển lead sang tư vấn viên khác | <img src="docs/anh-giao-dien/28-qlcs-dieu-chuyen-yeu-cau.png" width="420"><br>Điều chuyển xử lý yêu cầu hỗ trợ |
| <img src="docs/anh-giao-dien/26-qlcs-phan-tich.png" width="420"><br>Phân tích cơ sở: từng tư vấn viên, CSKH, khóa học và lớp | <img src="docs/anh-giao-dien/15-qlcs-bao-cao.png" width="420"><br>Báo cáo BC_01 |
| <img src="docs/anh-giao-dien/16-bgd-tong-quan.png" width="420"><br>Ban giám đốc: tổng quan hệ thống | <img src="docs/anh-giao-dien/29-bgd-phan-tich.png" width="420"><br>Phân tích toàn công ty và từng cơ sở |
| <img src="docs/anh-giao-dien/30-bgd-phan-tich-co-so.png" width="420"><br>Ban giám đốc xem chi tiết một cơ sở | <img src="docs/anh-giao-dien/17-bgd-bao-cao-bc03.png" width="420"><br>BC_03 dự đoán theo mức điểm (tháng 9/2026) |
| <img src="docs/anh-giao-dien/18-hop-xac-nhan.png" width="420"><br>Hộp xác nhận riêng thay cho `confirm()` của trình duyệt (thao tác nguy hiểm: biểu tượng và nút đỏ) | <img src="docs/anh-giao-dien/19-loi-nhap-lieu.png" width="420"><br>Báo lỗi tiếng Việt ngay dưới từng ô, kèm khung tổng hợp |
| <img src="docs/anh-giao-dien/31-qlcs-khoa-tai-khoan-chon-nguoi-nhan.png" width="420"><br>Khóa tài khoản còn lead đang xử lý: bắt buộc chọn tư vấn viên nhận lại trước khi khóa | |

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

**Cần có:** .NET SDK 9 (repo ghim bằng `global.json`), SQL Server (bản đầy đủ, Express hoặc LocalDB; hoặc Docker), Python 3.11–3.14.

### Máy mới vừa clone repo

```powershell
git clone https://github.com/4pril27th/KLTN-CRM-TIW.git; cd KLTN-CRM-TIW
.\scripts\cai-dat.ps1            # kiểm tra công cụ, dò SQL Server, tạo cấu hình, cài gói .NET + Python
.\scripts\cai-dat.ps1 -CaiThieu  # như trên và tự cài bằng winget những gì còn thiếu (.NET SDK 9, Python 3.12, SQL Server Express)
.\scripts\cai-dat.ps1 -Docker    # máy không có SQL Server: chạy SQL Server trong Docker (docker-compose.yml)
```

Script tự dò SQL Server trên máy (instance mặc định → `SQLEXPRESS` → instance khác → LocalDB) rồi ghi chuỗi kết nối vào `src/TIW.Crm.Web/appsettings.Local.json` (riêng từng máy, không đưa lên git; mẫu ở `appsettings.Local.example.json`). Biến môi trường `ConnectionStrings__CrmDb` nếu có sẽ được ưu tiên. Lần đầu chạy `Mo-TIW-CRM.cmd` mà chưa có file cấu hình này thì script cài đặt cũng tự chạy. Công cụ `dotnet-ef` được ghim trong `.config/dotnet-tools.json` (`dotnet tool restore`); gói Python ghim trong `ml-service/requirements.txt` (scikit-learn 1.8.0, imbalanced-learn 0.14.2 khớp với file mô hình đã lưu). File mô hình `ml-service/models/mo_hinh_chuyen_doi.joblib`, dữ liệu Excel và dữ liệu seed đều có sẵn trong repo, nên không cần huấn luyện lại.

### Chạy ứng dụng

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

Đổi SQL Server: sửa `src/TIW.Crm.Web/appsettings.Local.json` (hoặc chạy lại `.\scripts\cai-dat.ps1 -GhiDe`), không cần sửa `appsettings.json`.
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
| Lead toàn cơ sở / hệ thống | | | ✔ cơ sở | ✔ toàn bộ |
| Điều chuyển lead giữa tư vấn viên, điều chuyển yêu cầu hỗ trợ giữa CSKH (UC_15, UAT_25, UAT_40) | | | ✔ cơ sở | |
| Phân tích, báo cáo theo vai trò `/PhanTich` (UC_16) | ✔ cá nhân + khách hàng phụ trách | ✔ cá nhân + khách hàng, học viên cơ sở | ✔ cơ sở + từng nhân viên | ✔ toàn công ty + từng cơ sở |
| Thông báo (chuông): điều chuyển, học viên mới | ✔ | ✔ | ✔ | ✔ |
| Điểm dự đoán | ✔ | | ✔ | ✔ |
| Tra cứu khách hàng, học viên, khóa học (UC_09) | ✔ | ✔ | ✔ | ✔ |
| Quản lý khách hàng, học viên, ghi danh, lớp học (UC_10–13) | | ✔ | xem | xem |
| Yêu cầu hỗ trợ (UC_14): người tạo tự phụ trách, mỗi CSKH chỉ thấy yêu cầu của mình; thực hiện tri ân | | ✔ | xem toàn cơ sở | xem |
| Chương trình tri ân (UC_06), khóa học (UC_05) | | xem | ✔ | ✔ |
| Người dùng (UC_03) | | | ✔ TVV/CSKH trong cơ sở | ✔ mọi vai trò |
| Cơ sở (UC_04), danh mục nguồn lead (UAT_34) | | | | ✔ |
| Báo cáo BC_01 / BC_02 / BC_03 | | | ✔ cơ sở | ✔ toàn bộ / theo cơ sở |
| Số điện thoại đầy đủ (danh sách hiện dạng che `0901 ••• 567`, bấm biểu tượng mắt để hiện) | lead mình phụ trách | khách hàng trong cơ sở | lead, khách hàng trong cơ sở | toàn bộ |

Phạm vi dữ liệu được kiểm tra ở tầng nghiệp vụ (không chỉ ẩn menu). Phiên đăng nhập được kiểm tra lại mỗi request: khóa tài khoản hay đổi vai trò có hiệu lực ngay. Tài khoản còn lead đang xử lý hoặc yêu cầu hỗ trợ chưa giải quyết thì phải chọn người nhận lại (đang hoạt động, cùng cơ sở, đúng vai trò) mới khóa/vô hiệu hóa được; việc được chuyển, người nhận được thông báo và tài khoản đổi trạng thái trong cùng một giao dịch (UC_03, sơ đồ tuần tự Hình 3.7).

## Luồng chấm điểm dự đoán

1. `ChiTietLead` giữ 12 đặc trưng gốc. Các cột dẫn xuất (tuổi, số ngày đến hạn thi, số lần tương tác, số ngày từ lần tương tác gần nhất, số ngày từ khi tạo lead, đã từng là khách hàng) được tính lại theo đúng công thức của notebook mỗi khi ghi nhận tương tác, sửa lead, và trước khi gọi dịch vụ dự đoán.
2. Tầng nghiệp vụ gửi lô đặc trưng sang `POST /predict`. API áp dụng đúng `chuan_bi_dac_trung()` của notebook (capping hạn thi [0; 1.095], cờ `ThieuBandDiemHienTai`, bỏ `DoiTuong`) rồi chạy pipeline đã lưu (StandardScaler → One-Hot → KNNImputer k=20 → Logistic Regression).
3. Kết quả ghi đè `Lead.DiemDuDoan` (0–1, DECIMAL(4,2)), `NgayDuDoan`, `PhienBanModel`. Lead đã kết thúc giữ nguyên đặc trưng và điểm tại thời điểm chốt.
4. Tác vụ nền chấm lại toàn bộ lead đang xử lý lúc **06:00** mỗi ngày (và chạy bù khi ứng dụng khởi động). Khi mở danh sách lead, điểm cũ được chấm lại ngay (mục 3.4.7.3).
5. Dịch vụ dự đoán không phản hồi (timeout 3 giây): danh sách vẫn hoạt động, ẩn điểm và báo "Điểm dự đoán tạm thời chưa khả dụng", lỗi ghi vào `src/TIW.Crm.Web/logs/` (UAT_14, IT_03).
6. Trang điểm dự đoán có thêm: biến động điểm 8 ngày (tính lại từ lịch sử chăm sóc, vì CSDL chỉ lưu điểm mới nhất — mục 3.3.3), đóng góp của từng đặc trưng (hệ số × giá trị chuẩn hóa, `POST /explain`) và permutation importance của mô hình.

Huấn luyện lại mô hình (tái hiện đúng notebook, cho ra cùng kết quả: Recall 0,695 / AUC 0,647 trên tập kiểm tra):

```powershell
cd ml-service; .venv\Scripts\python train.py
```

## Kiểm thử

```powershell
dotnet test                                                                  # 42 ca: UT_01–08, IT_01–03 và quy tắc nghiệp vụ
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py                     # UAT_01–UAT_41 (trừ UAT_14) trên app đang chạy
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py --khong-ml          # UAT_14: chạy khi đã TẮT dịch vụ dự đoán
ml-service\.venv\Scripts\python ml-service\smoke_test.py                      # kiểm tra nhanh dịch vụ dự đoán
```

Script E2E đặt tên kiểm tra theo đúng mã test case trong khóa luận, cuối cùng in bảng tổng hợp từng UAT kèm mức ưu tiên và tiêu chí chấp nhận (100% ca Cao đạt, tổng ≥ 90%). UAT_37–UAT_41 kiểm thử các chức năng bổ sung: thanh toán khi chuyển đổi, khách hàng đăng ký lại, danh sách ưu tiên liên hệ, điều chuyển yêu cầu hỗ trợ, phân tích theo vai trò. Kết quả lần chạy gần nhất (15/12/2026): **40/40 UAT đạt** (154 kiểm tra) và UAT_14 đạt 5/5. UAT_36 (mức độ dễ sử dụng) chỉ kiểm tra tự động được phần thay thế; đánh giá thật cần một người dùng chưa từng dùng hệ thống. Script tạo thêm dữ liệu, chạy xong nên drop DB để app seed lại:

```powershell
dotnet ef database drop --force --project src/TIW.Crm.Data --startup-project src/TIW.Crm.Web
```

Hộp xác nhận và thông báo lỗi nhập liệu được kiểm tra trên Edge thật (khóa tài khoản, đổi trạng thái lead, hủy yêu cầu, ô ngày sai, ô bắt buộc bỏ trống…): không còn hộp thoại hay bong bóng mặc định của trình duyệt, không có lỗi JavaScript.

Quy tắc phát triển bám theo khóa luận (kiến trúc, use case, CSDL, mô hình, giao diện, danh sách UAT) nằm trong `.claude/rules/`.

## Ghi chú thiết kế CSDL

Các bảng, kiểu dữ liệu và ràng buộc bám theo mục 3.3 (Bảng 3.17–3.33, sơ đồ DSD). Khóa chính VARCHAR(10) sinh bằng SEQUENCE (`LD00001`, `KH00001`, `HV00001`...). Mọi khóa ngoại NO ACTION; tài khoản không xóa vật lý. Một số điểm phải bổ sung để thực hiện được các use case / UAT đã đặc tả:

| Bổ sung | Lý do |
|---|---|
| `NguoiDung.BatBuocDoiMatKhau` | UC_03: buộc đổi mật khẩu ở lần đăng nhập đầu |
| `Lead`: `SDT` (UNIQUE), `ThoiHanThi`, `NgayTao`, `MaKhachHang`, `NgayDuDoan`, `PhienBanModel` | Có trong mô tả mục 3.3.2 / Bảng 3.21 và DSD nhưng thiếu trong Bảng 3.19 |
| `ChiTietLead.DaLamTestDauVao` | Có trong Bảng 3.20 và dữ liệu huấn luyện |
| `KhachHang.MaLead` cho phép NULL | Khách hàng cũ (mã 13–897 được lead tham chiếu) có từ trước khi có CRM nên không có bản ghi lead |
| `HocVien.MaLead`, `HocVien.TrangThai` | Mục 3.3.2 + UAT_15 (liên kết lead gốc); UC_11 (Đang học / Đã hoàn thành / Bảo lưu) |
| `LopHoc.SiSoToiDa` | UC_12: kiểm tra sĩ số còn trống |
| `HoatDongTriAn.TrangThai` | Sơ đồ UC 3.3: "Cập nhật trạng thái" chương trình tri ân |
| Bảng `DanhMucNguonLead` | UAT_34: Ban Giám đốc thêm nguồn lead (vd TikTok) |
| `Lead.MaKhoaHoc` (bắt buộc khi tạo), `Lead.MaLopHoc` (NULL được) | Khóa học, lớp dự kiến khi tạo lead (UC_07, UAT_05); điền sẵn khi chuyển đổi (UAT_37). Đã thêm vào bảng mô tả `Lead` trong khóa luận chỉnh sửa |
| `Lead.SDT`: chỉ mục UNIQUE **có lọc** theo lead đang xử lý | Khách hàng cũ đăng ký lại được tạo lead mới cùng SĐT; ô "Khách hàng đăng ký lại" tự tick khi trùng họ tên + SĐT (UAT_38). Trùng SĐT với lead đang xử lý vẫn bị chặn (UAT_08) |
| `LopHoc.SiSo` (+ CHECK `SiSo <= SiSoToiDa`) | Sĩ số hiện tại, tăng khi ghi danh; lớp kín chỗ không chọn được (UC_12, UAT_18, UAT_37). Đã thêm vào bảng mô tả `LopHoc` |
| `HocVien.BandDiemHienTai` | Danh sách học viên cần mức điểm hiện tại; lấy từ lead lúc chuyển đổi (UC_11) |
| `YeuCauHoTro.MaNguoiDung` NOT NULL | CSKH tạo yêu cầu thì tự phụ trách, không còn danh sách chung (UC_14, UAT_20) |
| Bảng `ThongBao` | Thông báo điều chuyển lead / yêu cầu cho người cũ và người mới, học viên mới cho CSKH (UC_15, UAT_25, UAT_40) |

`DieuKienApDung` lưu dạng văn bản chuẩn đọc được bằng máy, ví dụ `Hạng Thân thiết trở lên; Hoàn thành khóa học` hoặc `Hạng VIP trở lên; Định kỳ 90 ngày`, để hệ thống tự gợi ý khách hàng cần tri ân. Hạng thành viên: 1 khóa = Thường, 2 = Thân thiết, ≥ 3 = VIP (cấu hình `NghiepVu`).

## Lưu ý khi đọc kết quả

- Mô hình được chọn (Logistic Regression, điều chuẩn L1 mạnh) cho điểm dồn quanh 40–60%, nên với ngưỡng mức điểm của BC_03 (Cao ≥ 70%, Thấp < 40%) lead "Cao" chỉ chiếm phần nhỏ (ví dụ tháng 9/2026: 17/100 lead). Đây là đặc điểm của mô hình đã chọn trong khóa luận, không phải lỗi hiển thị; có thể chỉnh ngưỡng trong `DuDoan:NguongCao` / `NguongThap`.
- Dữ liệu được mô phỏng đến lúc chạy `generate_seed.py`. Lúc sinh, mọi lead đang xử lý đều mới được liên hệ trong vòng 2 ngày. Nếu mở ứng dụng nhiều ngày sau đó mà không làm mới, lead đang xử lý sẽ dần "quá 3 ngày chưa tương tác" (vì không ai ghi nhận thêm) và điểm giảm theo số ngày không tương tác. Chạy `.\scripts\lam-moi-du-lieu.ps1` để mô phỏng tiếp đến hôm nay.
