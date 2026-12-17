# TIW CRM — Ứng dụng web Quản lý quan hệ khách hàng cho Hệ thống Anh ngữ The IELTS Workshop, tích hợp mô hình dự đoán khách hàng tiềm năng

Sản phẩm của khóa luận tốt nghiệp (Nguyễn Sơn Anh — HTTTQL 65A, NEU). Dữ liệu mô phỏng 3 cơ sở tại Hà Nội: Nguyễn Văn Cừ (CS01), Trần Khát Chân (CS02, quy mô lớn hơn), Ngoại Giao Đoàn (CS03, quy mô nhỏ hơn); thiết kế đa cơ sở.

> **Dữ liệu mô phỏng.** File gốc của cơ sở Nguyễn Văn Cừ (`ml-service/data/Du_lieu_mo_phong_lead_TIW_CS01_goc.xlsx`, 2.500 lead) được `tools/seed/mo_rong_du_lieu_huan_luyen.py` mở rộng thành `Du_lieu_mo_phong_lead_TIW.xlsx`: **7.350 lead của 3 cơ sở** (CS01 2.500, CS02 3.300, CS03 1.550; lead CS02/CS03 dựng từ hồ sơ lead CS01, dời ngày, đổi nguồn/kênh, band, ngày sinh trong cùng nhóm tuổi), **31.752 lần tương tác**, trích xuất lúc 03/11/2026 06:00. `tools/seed/dieu_chinh_tuong_tac.py` rút lịch sử chăm sóc còn **tối đa 8 lần tương tác mỗi lead** (đa số 2–6 lần; giữ lần đầu, lần cuối, các mốc hẹn test / làm test) và cân lại phân công để tỉ lệ chuyển đổi của từng tư vấn viên theo tháng nằm trong khoảng 10–30%; `tools/seed/them_dac_trung_moi.py` (dữ liệu v3.0) thêm 3 cột cho `ChiTietLead`: `KhachHangQuayLai` (Có/Không; khách hàng cũ, hoặc người từng rời bỏ nay đăng ký lại - phần này mô phỏng ngẫu nhiên ~7,7% lead, không phụ thuộc kết quả), `SoNgayTuLanLienLacDuocGanNhat` và `SoLanKhongNgheMayLienTiep` (tính từ lịch sử chăm sóc, lead đã có kết quả không tính lần tương tác chốt). SoNgayTuKhiTaoLead không phải đặc trưng ứng viên (chỉ lưu để hiển thị); SoLanTuongTac và SoNgayTuLanTuongTacGanNhat không đưa vào mô hình (lệch thời điểm huấn luyện - dự đoán; đếm cả lần chốt kết quả và cuộc gọi không nghe máy), mô hình triển khai là Logistic Regression `LogReg-v3.0`. Lead / ChiTietLead / LichSuChamSoc được nạp nguyên từ file (chỉ bổ sung họ tên, SĐT mà file cố ý bỏ trống). Từ 03/11/2026 đến ngày sinh dữ liệu, `tools/seed/generate_seed.py` **mô phỏng tiếp vận hành** từng cơ sở: lead mới mỗi ngày (~30 lead/ngày: CS01 ~10, CS02 ~14, CS03 ~6; hồ sơ lấy mẫu từ phân phối của file) chia cho tư vấn viên của cơ sở đang ít lead nhất, lead đang xử lý được liên hệ vài ngày một lần (tối đa 8 lần); kết quả (đăng ký ~25%, theo điểm mô hình) và số ngày từ lúc tạo đến lúc chốt rút theo phân phối của file (đăng ký: trung vị ~16 ngày), tỉ lệ chuyển đổi của từng tư vấn viên theo tháng không quá 30%. Lead đã có kết quả trong file không bị thay đổi. Các bảng còn lại (người dùng, khách hàng, học viên, lớp, ghi danh, yêu cầu hỗ trợ, tri ân) được sinh riêng cho từng cơ sở và nhất quán với lead. Điểm dự đoán của mọi lead do chính mô hình đã huấn luyện chấm. Lead có khóa học dự kiến (và một phần có lớp dự kiến tại cơ sở của lead); lead chuyển đổi được ghi danh ngay vào lớp (đã thanh toán toàn bộ học phí); lớp khai giảng theo lịch 2–4 tuần/khóa, các cơ sở lệch lịch nhau nên luôn có lớp gần ngày đăng ký; mỗi lớp có ngày dự kiến kết thúc (8–12 tuần); lớp sắp khai giảng có lớp kín chỗ và lớp mới có vài học viên. Số lead và doanh thu mỗi tháng **lên xuống theo mùa nhưng khớp với nhau**: lead tiếp nhận ~930 lead/tháng nhân hệ số mùa tuyển sinh (thấp dịp Tết tháng 2 và tháng 10–11, cao mùa hè tháng 6–8; 842–1.080 lead/tháng). File gốc không có lead tạo trong 16/08–09/09/2026 và tháng 3–5, 9–10 ít lead, nên seed **bổ sung lead mô phỏng** vào những ngày còn thiếu, chăm sóc và chốt theo cùng quy tắc (lead bổ sung tháng 9–10 gánh phần chuyển đổi của lead file còn mở lúc trích xuất); các lead này và lead sau 03/11 **không thuộc dữ liệu huấn luyện**, lead của file giữ nguyên. Tỉ lệ chuyển đổi theo lứa lead của mỗi tháng ~23–28%. Doanh thu **không ép theo mức mục tiêu**: doanh thu tháng = học phí ghi danh khi chuyển đổi lead trong tháng (BC_04 mã 210) + học viên cũ học tiếp khóa sau (mã 220; ~30% học viên học xong một khóa đăng ký khóa tiếp theo, như dữ liệu khách hàng cũ 07/2023–12/2025). Năm 2026: tháng 2–11 khoảng 2,3–3,6 tỷ/tháng (cao nhất tháng 8, sau đợt lead mùa hè), tháng 1 ~1,6 tỷ vì CRM bắt đầu nhận lead từ 01/2026 và lead cần trung bình 2–3 tuần mới chốt đăng ký. Tháng đang diễn ra chỉ có số liệu đến ngày sinh dữ liệu (đến 18/12/2026: ~540 lead, ~120 lượt chuyển đổi, ~1,8 tỷ). ad, ~2,8 tỷ do cao điểm ghi danh cuối năm). Không phải dữ liệu thật của trung tâm.

## Ảnh giao diện

Chụp từ bản chạy local trên dữ liệu mô phỏng (rộng 1440 px). Đủ 44 ảnh trong [`docs/anh-giao-dien`](docs/anh-giao-dien).

| | |
|---|---|
| <img src="docs/anh-giao-dien/01-dang-nhap.png" width="420"><br>Đăng nhập (logo The IELTS Workshop) | <img src="docs/anh-giao-dien/02-tvv-tong-quan.png" width="420"><br>Tư vấn viên: tổng quan; **toàn bộ** lead chưa chăm sóc hôm nay, xếp theo số ngày chưa liên hệ rồi theo điểm |
| <img src="docs/anh-giao-dien/03-tvv-lead-cua-toi.png" width="420"><br>Lead của tôi: sắp theo điểm dự đoán, SĐT che kèm nút hiện, phân trang « ‹ 1 2 3 … n-1 n › »; bấm tên lead mở trang chi tiết, bấm vùng khác của dòng mở khung thông tin bên phải | <img src="docs/anh-giao-dien/04-tvv-lead-diem-thap.png" width="420"><br>Khung điểm đổi màu theo mức (thấp: đỏ) |
| <img src="docs/anh-giao-dien/05-tvv-tao-lead.png" width="420"><br>Tạo lead: ô "Khách hàng quay lại" tự tick khi trùng họ tên + SĐT; khóa học, lớp dự kiến kèm sĩ số | <img src="docs/anh-giao-dien/06-tvv-chi-tiet-lead.png" width="420"><br>Chi tiết lead: khóa học, lớp dự kiến, khách hàng quay lại, đặc trưng liên lạc (không nghe máy liên tiếp), lịch sử chăm sóc |
| <img src="docs/anh-giao-dien/20-tvv-chuyen-doi-thanh-toan.png" width="420"><br>Chuyển đổi: khóa học/lớp điền sẵn, ô tick "Đã thanh toán toàn bộ học phí" | <img src="docs/anh-giao-dien/20b-tvv-chuyen-doi-chua-thanh-toan.png" width="420"><br>Chưa tick "Đã thanh toán" thì không cho chuyển đổi, báo lỗi tại ô |
| <img src="docs/anh-giao-dien/07-tvv-diem-du-doan.png" width="420"><br>Phân bố điểm dự đoán | <img src="docs/anh-giao-dien/08-tvv-bien-dong-diem.png" width="420"><br>Điểm dự đoán của một lead, biến động theo ngày, dữ liệu đầu vào và đóng góp của từng đặc trưng (Logistic Regression) |
| <img src="docs/anh-giao-dien/21-tvv-phan-tich.png" width="420"><br>Phân tích cá nhân của tư vấn viên | <img src="docs/anh-giao-dien/09-cskh-tong-quan.png" width="420"><br>CSKH: tổng quan, yêu cầu mình phụ trách, học viên mới ghi danh |
| <img src="docs/anh-giao-dien/10-cskh-yeu-cau-ho-tro.png" width="420"><br>CSKH: bảng yêu cầu hỗ trợ của chính mình (tạo là tự nhận) | <img src="docs/anh-giao-dien/25-chuong-thong-bao.png" width="420"><br>Chuông thông báo (học viên mới, điều chuyển) |
| <img src="docs/anh-giao-dien/22-cskh-hoc-vien.png" width="420"><br>Học viên: lớp, band điểm hiện tại, trạng thái | <img src="docs/anh-giao-dien/22b-cskh-hoc-vien-moi.png" width="420"><br>Học viên mới (7 ngày) kèm lớp và band |
| <img src="docs/anh-giao-dien/24-cskh-lop-hoc.png" width="420"><br>Lớp học: khai giảng, dự kiến kết thúc, sĩ số / sĩ số tối đa | <img src="docs/anh-giao-dien/11-cskh-khach-hang.png" width="420"><br>CSKH: khách hàng |
| <img src="docs/anh-giao-dien/12-cskh-tri-an.png" width="420"><br>Hoạt động tri ân | <img src="docs/anh-giao-dien/23-cskh-phan-tich.png" width="420"><br>Phân tích cá nhân của CSKH |
| <img src="docs/anh-giao-dien/13-qlcs-tong-quan.png" width="420"><br>Quản lý cơ sở: tổng quan | <img src="docs/anh-giao-dien/14-qlcs-quan-ly-lead.png" width="420"><br>Lead toàn cơ sở, điều chuyển nhiều lead |
| <img src="docs/anh-giao-dien/27-qlcs-dieu-chuyen-lead.png" width="420"><br>Điều chuyển lead sang tư vấn viên khác | <img src="docs/anh-giao-dien/28-qlcs-dieu-chuyen-yeu-cau.png" width="420"><br>Điều chuyển xử lý yêu cầu hỗ trợ |
| <img src="docs/anh-giao-dien/26-qlcs-phan-tich.png" width="420"><br>Phân tích cơ sở: từng tư vấn viên, CSKH, khóa học và lớp | <img src="docs/anh-giao-dien/15-qlcs-bao-cao.png" width="420"><br>Báo cáo BC_01 |
| <img src="docs/anh-giao-dien/16-bgd-tong-quan.png" width="420"><br>Ban giám đốc: tổng quan hệ thống | <img src="docs/anh-giao-dien/29-bgd-phan-tich.png" width="420"><br>Phân tích toàn công ty và từng cơ sở |
| <img src="docs/anh-giao-dien/30-bgd-phan-tich-co-so.png" width="420"><br>Ban giám đốc xem chi tiết một cơ sở | <img src="docs/anh-giao-dien/17-bgd-bao-cao-bc03.png" width="420"><br>BC_03 dự đoán theo mức điểm (từ ngày 01/11 đến ngày 30/11/2026) |
| <img src="docs/anh-giao-dien/18-hop-xac-nhan.png" width="420"><br>Hộp xác nhận riêng thay cho `confirm()` của trình duyệt (thao tác nguy hiểm: biểu tượng và nút đỏ) | <img src="docs/anh-giao-dien/19-loi-nhap-lieu.png" width="420"><br>Báo lỗi tiếng Việt ngay dưới từng ô, kèm khung tổng hợp |
| <img src="docs/anh-giao-dien/31-qlcs-khoa-tai-khoan-chon-nguoi-nhan.png" width="420"><br>Khóa tài khoản còn lead đang xử lý: bắt buộc chọn tư vấn viên nhận lại trước khi khóa | <img src="docs/anh-giao-dien/32-qlcs-xac-nhan-them-khoa-hoc.png" width="420"><br>Xác nhận trước khi thêm/sửa bản ghi (áp dụng cho mọi form thêm, sửa, đổi trạng thái) |
| <img src="docs/anh-giao-dien/33-bgd-bao-cao-bc04-doanh-thu.png" width="420"><br>BC_04 doanh thu theo khóa học và theo loại ghi danh (lần đầu / học tiếp) | <img src="docs/anh-giao-dien/34-bgd-bao-cao-bc05-co-so.png" width="420"><br>BC_05 kết quả kinh doanh so sánh giữa các cơ sở (chỉ Ban Giám đốc) |
| <img src="docs/anh-giao-dien/35-bgd-bao-cao-bc06-cham-soc.png" width="420"><br>BC_06 tình hình chăm sóc khách hàng (yêu cầu hỗ trợ, tri ân) | <img src="docs/anh-giao-dien/36-bgd-lead-toan-he-thong.png" width="420"><br>Danh sách tổng của Ban Giám đốc (chỉ xem và tra cứu): cột cơ sở, bộ lọc chung (cơ sở, tư vấn viên) và khoảng ngày |
| <img src="docs/anh-giao-dien/37-bgd-hoc-vien-loc-co-so.png" width="420"><br>Học viên lọc theo một cơ sở | <img src="docs/anh-giao-dien/38-cskh-chuong-trinh-tri-an.png" width="420"><br>CSKH: danh mục chương trình tri ân (chỉ xem) |
| <img src="docs/anh-giao-dien/39-cskh-ghi-danh-moi.png" width="420"><br>Ghi danh mới: gõ tên học viên, chọn trong gợi ý (mã học viên, SĐT), chọn khóa học rồi lớp, tick "Đã thanh toán" | <img src="docs/anh-giao-dien/40-cskh-chuyen-lop-cung-khoa.png" width="420"><br>Học viên đang học: chuyển sang lớp khác cùng khóa (giữ lượt ghi danh, học phí đã thu) |
| <img src="docs/anh-giao-dien/41-cskh-ghi-danh-lop-moi.png" width="420"><br>Học viên đã hoàn thành: ghi danh lớp mới (chọn khóa học rồi lớp, tick "Đã thanh toán") | <img src="docs/anh-giao-dien/42-tvv-canh-bao-trung-sdt.png" width="420"><br>Tạo lead chỉ trùng SĐT (khác họ tên) với khách hàng/lead cũ: cảnh báo trùng |
| <img src="docs/anh-giao-dien/43-tvv-chuong-trinh-tri-an.png" width="420"><br>Tư vấn viên: danh mục chương trình tri ân (chỉ xem) | |

## Kiến trúc

```
Trình duyệt ──HTTP──▶ TIW.Crm.Web  (Tầng trình bày: ASP.NET Core MVC + Razor, cookie auth, RBAC)
                         │
                         ▼
                      TIW.Crm.Business (Tầng nghiệp vụ: quy tắc pipeline, chuyển đổi lead, chấm điểm, báo cáo...)
                         │                         │  HTTP POST /predict (JSON, timeout 3 giây)
                         ▼                         ▼
                      TIW.Crm.Data            ml-service (FastAPI + scikit-learn)
                      (EF Core → SQL Server)   Logistic Regression (L1), ngưỡng 0,437
```

| Thành phần | Công nghệ | Thư mục |
|---|---|---|
| Ứng dụng web CRM | ASP.NET Core 9 MVC, Razor | `src/TIW.Crm.Web` |
| Tầng nghiệp vụ | C# class library | `src/TIW.Crm.Business` |
| Tầng dữ liệu | EF Core 9, SQL Server, migration | `src/TIW.Crm.Data` |
| Dịch vụ dự đoán | FastAPI, scikit-learn 1.8, imbalanced-learn, XGBoost | `ml-service` |
| Kiểm thử | xUnit (UT/IT), Python E2E (UAT) | `tests` |

## Chạy trên máy local

**Cần có sẵn:** Windows 10/11 có `winget` (App Installer) và Git. Các thành phần còn lại được script tự cài nếu máy chưa có: .NET SDK 9 (repo ghim bằng `global.json`), Python 3.12–3.14, SQL Server Express (hoặc dùng SQL Server/LocalDB có sẵn, hoặc Docker).

### Clone về và chạy

```powershell
git clone https://github.com/4pril27th/KLTN-CRM-TIW.git
cd KLTN-CRM-TIW
.\Mo-TIW-CRM.cmd        # hoặc nháy đúp file Mo-TIW-CRM.cmd trong thư mục vừa clone
```

Lần chạy đầu (chưa có `src/TIW.Crm.Web/appsettings.Local.json`), `Mo-TIW-CRM.cmd` tự chạy `scripts\cai-dat.ps1 -CaiThieu`:
1. cài bằng winget những gì còn thiếu (.NET SDK 9, Python 3.12, SQL Server 2022 Express; có thể hiện hộp thoại xin quyền quản trị);
2. dò SQL Server trên máy (instance mặc định → `SQLEXPRESS` → instance khác → LocalDB) và ghi chuỗi kết nối vào `appsettings.Local.json` (riêng từng máy, không đưa lên git; mẫu ở `appsettings.Local.example.json`);
3. `dotnet tool restore` (công cụ `dotnet-ef` ghim trong `.config/dotnet-tools.json`) và build solution (gói NuGet tự tải);
4. tạo `ml-service\.venv` và cài gói Python đã ghim phiên bản trong `ml-service/requirements.txt` (scikit-learn 1.8.0, imbalanced-learn 0.14.2, numpy 2.5.4 khớp với file mô hình đã lưu).

Sau đó dịch vụ dự đoán và web được mở, CSDL `TIW_CRM` được tạo bằng EF migration và nạp dữ liệu mô phỏng (~1 phút). File mô hình `ml-service/models/mo_hinh_chuyen_doi.joblib`, dữ liệu Excel, dữ liệu seed và thư viện giao diện (`wwwroot/lib`) đều có sẵn trong repo, nên không cần huấn luyện lại hay tải thêm gì.

Chạy riêng bước cài đặt (PowerShell, tại thư mục gốc repo):

```powershell
.\scripts\cai-dat.ps1            # chỉ kiểm tra công cụ (báo lỗi nếu thiếu), dò SQL Server, tạo cấu hình, cài gói .NET + Python
.\scripts\cai-dat.ps1 -CaiThieu  # như trên và tự cài bằng winget những gì còn thiếu
.\scripts\cai-dat.ps1 -Docker    # máy không có SQL Server: chạy SQL Server trong Docker (docker-compose.yml)
.\scripts\cai-dat.ps1 -Notebook  # cài thêm gói để mở notebook mô hình (ml-service/requirements-notebook.txt)
.\scripts\cai-dat.ps1 -GhiDe     # tạo lại appsettings.Local.json (ví dụ khi đổi SQL Server)
```

Biến môi trường `ConnectionStrings__CrmDb` nếu có sẽ được ưu tiên hơn `appsettings.Local.json`.

### Chạy ứng dụng

**Cách nhanh nhất:** nháy đúp file **`Mo-TIW-CRM.cmd`** ở thư mục gốc dự án. Hoặc trong PowerShell (ở thư mục nào cũng được):

```powershell
<thư mục repo>\scripts\chay-local.ps1      # hoặc .\scripts\chay-local.ps1 khi đang ở thư mục gốc
```

Script sẽ: tạo môi trường Python cho `ml-service` (nếu chưa có), mở dịch vụ dự đoán ở `http://127.0.0.1:8000` trong một cửa sổ riêng, chạy web ở **http://localhost:5080** và tự mở trình duyệt khi web sẵn sàng. Nếu app đang chạy sẵn, script chỉ mở trình duyệt (không chạy bản thứ hai, tránh lỗi trùng cổng). Dừng app: Ctrl+C trong cửa sổ web và đóng cửa sổ dịch vụ dự đoán.

Lưu ý: nháy đúp trực tiếp file `.ps1` sẽ chỉ mở nó trong Notepad (mặc định của Windows), nên hãy dùng `Mo-TIW-CRM.cmd`.

Chạy thủ công từng phần:

```powershell
# 1) dịch vụ dự đoán
cd ml-service
python -m venv .venv; .venv\Scripts\python -m pip install -r requirements.txt
.venv\Scripts\python -m uvicorn app.main:app --port 8000      # tài liệu API: http://127.0.0.1:8000/docs

# 2) ứng dụng web (cửa sổ khác, tại thư mục gốc)
dotnet run --project src\TIW.Crm.Web --launch-profile http
```

Đổi SQL Server: sửa `src/TIW.Crm.Web/appsettings.Local.json` (hoặc chạy lại `.\scripts\cai-dat.ps1 -GhiDe`), không cần sửa `appsettings.json`.
Khởi tạo lại dữ liệu ban đầu: dừng web rồi chạy `.\scripts\khoi-tao-lai-csdl.ps1`.
Dữ liệu seed trong repo được sinh đến **18/12/2026 09:30**. Làm mới dữ liệu mô phỏng đến **thời điểm hiện tại** (nên chạy khi mở app sau nhiều ngày, để lead không bị "bỏ quên"): dừng web, chạy `.\scripts\lam-moi-du-lieu.ps1`, rồi chạy lại `.\scripts\chay-local.ps1`.
Đối chiếu dữ liệu trong CSDL với file Excel và với mô hình: `ml-service\.venv\Scripts\python tools\seed\kiem_tra_du_lieu.py`.

### Notebook mô hình và huấn luyện lại

```powershell
.\scripts\cai-dat.ps1 -Notebook                                                              # một lần
ml-service\.venv\Scripts\jupyter lab ml-service\notebooks\KLTN_mo_hinh_du_doan_chuyen_doi.ipynb  # hoặc mở bằng VS Code, chọn kernel ml-service\.venv
cd ml-service; .venv\Scripts\python train.py                                                  # huấn luyện lại mô hình triển khai (ghi đè ml-service/models)
```

Notebook tự đọc dữ liệu ở `ml-service/data/Du_lieu_mo_phong_lead_TIW.xlsx`; mô hình notebook lưu ra nằm trong `ml-service/notebooks` (không đưa lên git), mô hình ứng dụng dùng là bản trong `ml-service/models`.

### Tài khoản dùng thử (mật khẩu chung `Tiw@2026`)

Ứng dụng không ghi nhớ đăng nhập: mỗi lần mở lại app (hoặc đóng hẳn trình duyệt) đều phải đăng nhập lại.

| Cơ sở | Quản lý cơ sở | Tư vấn viên | Nhân viên CSKH & quản lý lớp học |
|---|---|---|---|
| CS01 Nguyễn Văn Cừ | `hongvan` (Lương Thị Hồng Vân) | `thuha`, `quangvinh`, `hongnhung`, `ducthang`, `minhanh` (ND002–ND006) | `minhkhoa`, `mailinh` |
| CS02 Trần Khát Chân | `thanhhuong` (Hoàng Thị Thanh Hương) | `ngocanh`, `ductrung`, `thutrang`, `hoangnam`, `phuongthao`, `minhtuan`, `khanhlinh` (ND011–ND017) | `ngocmai`, `thanhlong`, `baongoc` |
| CS03 Ngoại Giao Đoàn | `vanhai` (Trần Văn Hải) | `thuydung`, `quochuy`, `thanhtam` (ND022–ND024) | `haiyen`, `minhhieu` |

Ban Giám đốc (toàn hệ thống, văn phòng trung tâm CS00): `quocbao` (Ngô Quốc Bảo).

## Phân quyền theo vai trò (RBAC)

| Chức năng | TVV | CSKH | QLCS | BGD |
|---|:-:|:-:|:-:|:-:|
| Lead của tôi, tạo/sửa lead, ghi nhận chăm sóc, chuyển đổi (UC_07, UC_08) | ✔ (chỉ lead mình phụ trách) | | | |
| Lead toàn cơ sở / hệ thống | | | ✔ cơ sở (tạo lead và phân công) | xem, tra cứu toàn bộ |
| Điều chuyển lead giữa tư vấn viên, điều chuyển yêu cầu hỗ trợ giữa CSKH (UC_15, UAT_25, UAT_40) | | | ✔ cơ sở | không (chỉ xem và tra cứu) |
| Phân tích, báo cáo theo vai trò `/PhanTich` (UC_16) | ✔ cá nhân + khách hàng phụ trách | ✔ cá nhân + khách hàng, học viên cơ sở | ✔ cơ sở + từng nhân viên | ✔ toàn công ty + từng cơ sở |
| Thông báo (chuông): điều chuyển, học viên mới | ✔ | ✔ | ✔ | ✔ |
| Màn hình điểm dự đoán `/DuDoan` (Ban Giám đốc xem điểm trong danh sách lead và BC_03) | ✔ | | ✔ | |
| Tra cứu khách hàng, học viên, khóa học (UC_09) | ✔ | ✔ | ✔ | ✔ |
| Quản lý khách hàng, học viên, ghi danh, lớp học (UC_10–13) | | ✔ | xem | xem |
| Yêu cầu hỗ trợ (UC_14): người tạo tự phụ trách, mỗi CSKH chỉ thấy yêu cầu của mình; thực hiện tri ân | | ✔ | xem toàn cơ sở | xem |
| Chương trình tri ân (UC_06) | xem | xem | ✔ | ✔ |
| Khóa học (UC_05) | | xem | ✔ | ✔ |
| Người dùng (UC_03) | | | ✔ TVV/CSKH trong cơ sở | ✔ mọi vai trò |
| Cơ sở (UC_04), danh mục nguồn lead (UAT_34) | | | | ✔ |
| Báo cáo BC_01 / BC_02 / BC_03, BC_04 doanh thu, BC_06 chăm sóc khách hàng | | | ✔ cơ sở | ✔ toàn bộ / theo cơ sở |
| Báo cáo BC_05 so sánh kết quả kinh doanh giữa các cơ sở | | | | ✔ |
| Số điện thoại đầy đủ (danh sách hiện dạng che `0901 ••• 567`, bấm biểu tượng mắt để hiện) | lead mình phụ trách, khách hàng trong cơ sở | khách hàng trong cơ sở | lead, khách hàng trong cơ sở | toàn bộ |

**Danh sách tổng của Ban Giám đốc** (lead toàn hệ thống, khách hàng, học viên, lớp học, ghi danh, yêu cầu hỗ trợ, tri ân, người dùng) có cột *Cơ sở* và một bộ lọc chung (`_BoLocChung`, tham số `coSo`, `nv`, `tu`, `den`): cơ sở (chỉ Ban Giám đốc), nhân viên phụ trách (tư vấn viên hoặc nhân viên CSKH tùy danh sách, chọn cơ sở thì chỉ còn nhân viên của cơ sở đó) và khoảng ngày. Phân tích, so sánh giữa các cơ sở (Tổng quan, Phân tích công ty, BC_05, các ô chọn cơ sở) chỉ gồm cơ sở kinh doanh, không tính Văn phòng Trung tâm. Kỳ của tổng quan, phân tích, báo cáo và yêu cầu hỗ trợ chọn theo dạng **từ ngày … đến ngày …** (cả hai ngày đều tính, mặc định tháng hiện tại); cột so sánh là kỳ liền trước cùng số ngày (chọn trọn tháng thì so với tháng trước). Mọi thẻ chỉ số đều bấm được và mở danh sách tương ứng (ví dụ *Lead đang xử lý* → danh sách lead đã lọc). Thanh toán học phí chỉ còn trạng thái *Đã thanh toán*: chuyển đổi lead và ghi danh đều bắt buộc tick ô "Đã thanh toán toàn bộ học phí" (không còn *Chưa thanh toán* hay thanh toán một phần). CSKH chuyển học viên đang học sang lớp khác **cùng khóa** (lượt ghi danh cũ được chuyển sang lớp mới, sĩ số lớp cũ giảm 1, lớp mới tăng 1, không phát sinh doanh thu mới), còn học viên đã hoàn thành thì ghi danh lớp mới (chọn khóa học rồi lớp). Hộp "Ghi danh mới" ở danh mục ghi danh cho gõ tên học viên và gợi ý kèm mã học viên, SĐT. Báo cáo có nút **Tải PDF** (tạo file PDF ngay trong trình duyệt, tải về mục Tải xuống của trình duyệt với tên `BC-0x_<cơ sở>_<từ ngày>_<đến ngày>.pdf`) bên cạnh nút In.

Phạm vi dữ liệu được kiểm tra ở tầng nghiệp vụ (không chỉ ẩn menu). Khi sửa hồ sơ, quản lý đổi được cả tên tài khoản (3–20 ký tự không dấu, không trùng; người đó đăng nhập bằng tên mới). Phiên đăng nhập được kiểm tra lại mỗi request: khóa tài khoản hay đổi vai trò có hiệu lực ngay. Tài khoản còn lead đang xử lý hoặc yêu cầu hỗ trợ chưa giải quyết thì phải chọn người nhận lại (đang hoạt động, cùng cơ sở, đúng vai trò) mới khóa/vô hiệu hóa được; việc được chuyển, người nhận được thông báo và tài khoản đổi trạng thái trong cùng một giao dịch (UC_03, sơ đồ tuần tự Hình 3.7).

## Luồng chấm điểm dự đoán

1. `ChiTietLead` giữ 14 đặc trưng gốc gửi sang dịch vụ dự đoán, cùng cột số ngày từ khi tạo lead (chỉ để hiển thị, không phải đặc trưng). Các cột dẫn xuất (tuổi, số ngày đến hạn thi, số lần tương tác, số ngày từ lần tương tác gần nhất, số ngày từ khi tạo lead, đã từng là khách hàng, khách hàng quay lại, số ngày từ lần liên lạc được gần nhất, số lần không nghe máy liên tiếp) được tính lại theo đúng công thức của notebook mỗi khi ghi nhận tương tác, sửa lead, và trước khi gọi dịch vụ dự đoán. Kết quả "Không nghe máy" / "Không liên lạc được" là lần liên lạc **không thành công**: không đặt lại số ngày từ lần liên lạc được và tăng số lần không nghe máy liên tiếp, nên điểm giảm.
2. Tầng nghiệp vụ gửi lô đặc trưng sang `POST /predict`. API áp dụng đúng `chuan_bi_dac_trung()` của notebook (capping hạn thi [0; 1.095], cờ `ThieuBandDiemHienTai`, bỏ `DoiTuong`) rồi chạy pipeline đã lưu (StandardScaler → One-Hot → OrdinalEncoder cho `KhachHangQuayLai` (Không = 0, Có = 1) → KNNImputer k=10 → Logistic Regression L1, C = 0,01; bỏ thêm `SoLanTuongTac` vì lệch thời điểm: lúc huấn luyện đếm đủ cả vòng đời lead, gồm lần chốt kết quả và cuộc gọi không nghe máy, lúc chấm điểm chỉ đếm đến hiện tại nên lead vừa tạo bị trừ điểm oan, và bỏ `SoNgayTuLanTuongTacGanNhat` vì lúc huấn luyện tính cả lần tương tác chốt kết quả (luôn bằng 0 ở lead chốt sớm) nên đảo chiều ý nghĩa; cột này vẫn lưu để nhắc tư vấn viên liên hệ). Mô hình còn 12 đặc trưng (21 cột sau mã hóa).
3. Kết quả ghi đè `Lead.DiemDuDoan` (0–1, DECIMAL(4,2)), `NgayDuDoan`, `PhienBanModel`. Lead đã kết thúc giữ nguyên đặc trưng và điểm tại thời điểm chốt.
4. Tác vụ nền chấm lại toàn bộ lead đang xử lý lúc **06:00** mỗi ngày (và chạy bù khi ứng dụng khởi động). Khi mở danh sách lead, điểm cũ được chấm lại ngay (mục 3.4.7.3).
5. Dịch vụ dự đoán không phản hồi (timeout 3 giây): danh sách vẫn hoạt động, ẩn điểm và báo "Điểm dự đoán tạm thời chưa khả dụng", lỗi ghi vào `src/TIW.Crm.Web/logs/` (UAT_14, IT_03).
6. Trang điểm dự đoán có thêm: biến động điểm 8 ngày (tính lại từ lịch sử chăm sóc, vì CSDL chỉ lưu điểm mới nhất — mục 3.3.3), đóng góp của từng đặc trưng (điểm %, theo hệ số Logistic Regression so với một lead trung bình của tập huấn luyện, `POST /explain`) và permutation importance của mô hình.

Huấn luyện lại mô hình (tái hiện đúng notebook, cho ra cùng kết quả: Logistic Regression, ngưỡng 0,437, Recall 0,810 / Precision 0,338 / F1 0,477 / AUC 0,634 trên tập kiểm tra; chọn trên tập kiểm định: ưu tiên Recall rồi AUC-ROC, sàn Precision 1,25 × tỉ lệ nền - Decision Tree có Recall cao hơn nhưng không qua sàn Precision):

```powershell
cd ml-service; .venv\Scripts\python train.py
```

## Kiểm thử

```powershell
dotnet test                                                                  # 53 ca: UT_01–08, IT_01–03, quy tắc nghiệp vụ, BC_04–06, kỳ theo khoảng ngày, bộ lọc chung
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py                     # UAT_01–UAT_41 (trừ UAT_14) trên app đang chạy
ml-service\.venv\Scripts\python tests\e2e\kiem_thu_e2e.py --khong-ml          # UAT_14: chạy khi đã TẮT dịch vụ dự đoán
ml-service\.venv\Scripts\python ml-service\smoke_test.py                      # kiểm tra nhanh dịch vụ dự đoán
```

Script E2E đặt tên kiểm tra theo đúng mã test case trong khóa luận, cuối cùng in bảng tổng hợp từng UAT kèm mức ưu tiên và tiêu chí chấp nhận (100% ca Cao đạt, tổng ≥ 90%). UAT_37–UAT_41 kiểm thử các chức năng bổ sung: thanh toán khi chuyển đổi, khách hàng quay lại (kèm cảnh báo chỉ trùng SĐT), danh sách ưu tiên liên hệ, điều chuyển yêu cầu hỗ trợ, phân tích theo vai trò. UAT_18 kiểm tra cả chuyển lớp cùng khóa và ghi danh lớp mới cho học viên đã hoàn thành. Ngoài danh sách UAT, script kiểm tra thêm ba báo cáo BC_04–BC_06 (cộng dồn mã số, dòng tổng, BC_05 chặn quản lý cơ sở, kỳ chưa có dữ liệu), nút Tải PDF, danh mục tri ân chỉ xem của CSKH và TVV, quản lý đổi tên tài khoản người dùng, gợi ý học viên khi ghi danh và MH_01 (gọi không nghe máy liên tiếp làm điểm giảm). Kết quả lần chạy gần nhất (17/12/2026, dữ liệu 3 cơ sở, mô hình `LogReg-v3.0`): **40/40 UAT đạt** (199 kiểm tra) và UAT_14 đạt 5/5. UAT_36 (mức độ dễ sử dụng) chỉ kiểm tra tự động được phần thay thế; đánh giá thật cần một người dùng chưa từng dùng hệ thống. Script tạo thêm dữ liệu, chạy xong nên drop DB để app seed lại:

```powershell
dotnet ef database drop --force --project src/TIW.Crm.Data --startup-project src/TIW.Crm.Web
```

Mọi form thêm, sửa, đổi trạng thái bản ghi đều hỏi xác nhận trước khi gửi (hộp xác nhận riêng, khai báo bằng `data-confirm`). Hộp xác nhận và thông báo lỗi nhập liệu được kiểm tra trên Edge thật (khóa tài khoản, đổi trạng thái lead, thêm khóa học, hủy yêu cầu, ô ngày sai, ô bắt buộc bỏ trống…): không còn hộp thoại hay bong bóng mặc định của trình duyệt, không có lỗi JavaScript.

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
| `Lead.SDT`: chỉ mục UNIQUE **có lọc** theo lead đang xử lý | Khách hàng cũ đăng ký lại được tạo lead mới cùng SĐT; ô "Khách hàng quay lại" tự tick khi trùng họ tên + SĐT, chỉ trùng SĐT thì cảnh báo trùng (UAT_38). Trùng SĐT với lead đang xử lý vẫn bị chặn (UAT_08) |
| `LopHoc.SiSo` (+ CHECK `SiSo <= SiSoToiDa`) | Sĩ số hiện tại, tăng khi ghi danh; lớp kín chỗ không chọn được (UC_12, UAT_18, UAT_37). Đã thêm vào bảng mô tả `LopHoc` |
| `LopHoc.NgayKetThucDuKien` (+ CHECK sau `NgayBatDau`) | Ngày dự kiến kết thúc lớp, dùng cho tab Đang học / Đã kết thúc và gợi ý tri ân hoàn thành khóa (UC_13, UC_10). Đã thêm vào bảng mô tả `LopHoc` |
| `HocVien.BandDiemHienTai` | Danh sách học viên cần mức điểm hiện tại; lấy từ lead lúc chuyển đổi (UC_11) |
| `YeuCauHoTro.MaNguoiDung` NOT NULL | CSKH tạo yêu cầu thì tự phụ trách, không còn danh sách chung (UC_14, UAT_20) |
| Bảng `ThongBao` | Thông báo điều chuyển lead / yêu cầu cho người cũ và người mới, học viên mới cho CSKH (UC_15, UAT_25, UAT_40) |
| `ChiTietLead.KhachHangQuayLai` (BIT), `SoNgayTuLanLienLacDuocGanNhat`, `SoLanKhongNgheMayLienTiep` (INT ≥ 0, `CK_ChiTietLead_LienLac`) | Đặc trưng của mô hình v3.0 (mục 3.4): khách hàng quay lại (UC_07, UAT_38, mã hóa OrdinalEncoder) và hai đặc trưng liên lạc thay `SoNgayTuLanTuongTacGanNhat` trong mô hình, để cuộc gọi không nghe máy làm điểm giảm thay vì được tính như một lần tương tác. `SoNgayTuLanTuongTacGanNhat` vẫn giữ để nhắc tư vấn viên liên hệ. Migration `BoSungDacTrungLienLacVaBoChuaThanhToan` điền giá trị ban đầu cho dữ liệu cũ |
| `GhiDanh.TrangThaiThanhToan` chỉ nhận 'Đã thanh toán' (CHECK, mặc định 'Đã thanh toán') | UC_07, UC_12: chỉ chuyển đổi / ghi danh khi đã thu toàn bộ học phí; bỏ hẳn "Chưa thanh toán" (cùng migration trên chuyển dữ liệu cũ sang "Đã thanh toán"). Chuyển lớp cùng khóa sửa `GhiDanh.MaLopHoc` của lượt ghi danh hiện tại thay vì thêm lượt mới, nên doanh thu không bị tính hai lần |

`DieuKienApDung` lưu dạng văn bản chuẩn đọc được bằng máy, ví dụ `Hạng Thân thiết trở lên; Hoàn thành khóa học` hoặc `Hạng VIP trở lên; Định kỳ 90 ngày`, để hệ thống tự gợi ý khách hàng cần tri ân. Hạng thành viên: 1 khóa = Thường, 2 = Thân thiết, ≥ 3 = VIP (cấu hình `NghiepVu`).

## Lưu ý khi đọc kết quả

- Mô hình được chọn (Logistic Regression, phạt L1 mạnh C = 0,01) cho điểm liên tục nhưng dồn quanh 50%: toàn bộ lead từ ~8% đến ~72%, lead đang xử lý từ ~26% đến ~70% (trung vị ~51%); với ngưỡng mức điểm của BC_03 (Cao ≥ 70%, Thấp < 40%) gần như không có lead "Cao", đa số ở mức Trung bình. SMOTE làm xác suất đầu ra cao hơn tỉ lệ thật nên điểm dùng để xếp hạng mức ưu tiên; có thể chỉnh ngưỡng trong `DuDoan:NguongCao` / `NguongThap`.
- Phạt L1 đưa hệ số của `KhachHangQuayLai` về 0 (trùng thông tin với `DaTungLaKhachHang`, r = 0,74), cùng với `MucTieuBandDiem` và `Tuoi`: các đặc trưng này vẫn được gửi và mã hóa nhưng không làm đổi điểm.
- Dữ liệu được mô phỏng đến lúc chạy `generate_seed.py`. Lúc sinh (`--den`), mọi lead đang xử lý đều được liên hệ trong vòng 3 ngày: khoảng 55–65% lead đã được liên hệ trong buổi sáng của ngày `--den`, mỗi tư vấn viên chỉ còn 1–4 lead chờ đủ 3 ngày và đó là các lead gọi không được (lịch sử có các cuộc gọi bị từ chối / không nghe máy gần nhất). Nếu mở ứng dụng nhiều ngày sau đó mà không làm mới, lead đang xử lý sẽ dần "quá 3 ngày chưa tương tác" (vì không ai ghi nhận thêm) và điểm giảm theo số ngày chưa liên lạc được. Chạy `.\scripts\lam-moi-du-lieu.ps1` để mô phỏng tiếp đến hôm nay.
