# Quy tắc làm việc chung — TIW CRM

Nguồn gốc duy nhất của yêu cầu là **khóa luận "Xây dựng ứng dụng web Quản lý quan hệ khách hàng cho Hệ thống Anh ngữ The IELTS Workshop, tích hợp mô hình dự đoán khách hàng tiềm năng"** (Chương 3: phân tích, thiết kế, mô hình, kiểm thử). Mọi thay đổi trong repo phải bám đúng các mục được dẫn trong thư mục `.claude/rules/`. Khi code và khóa luận khác nhau thì **khóa luận đúng**, trừ các điểm lệch đã ghi ở README mục "Ghi chú thiết kế CSDL".

## Phạm vi file
- Chỉ dùng các file và đường dẫn chủ dự án đưa ra: repo này, `D:\Du_lieu_mo_phong_lead_TIW (1).xlsx`, `D:\KLTN_mo_hinh_du_doan_chuyen_doi (5).ipynb` và file khóa luận. Không dò tìm file khác trên máy.
- Không đọc hay in thông tin đăng nhập đã lưu (ví dụ `git credential fill`).

## Chạy local trước
- Ứng dụng phải chạy được trên máy local trước khi đẩy lên.
  - Cách chạy: nháy đúp `Mo-TIW-CRM.cmd`, hoặc chạy `scripts/chay-local.ps1`.
  - Các thành phần: web `http://localhost:5080`, dịch vụ dự đoán `http://127.0.0.1:8000`, SQL Server `TIW_CRM` trên localhost.
- Tự cài môi trường còn thiếu và tự sửa lỗi phát sinh khi chạy, không cần hỏi.
- Chỉ dừng các tiến trình do chính mình khởi động.

## Git
- Cuối mỗi phiên: commit rồi push lên `origin main` (`https://github.com/4pril27th/KLTN-CRM-TIW.git`).
- Danh tính commit: `4pril27th <4pril27th@users.noreply.github.com>`. Không đưa email cá nhân của chủ dự án vào bất cứ đâu.
- Commit message viết tiếng Việt và kết thúc bằng dòng `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Không commit `bin/`, `obj/`, `.venv/`, log, `.claude/settings.local.json`.

## Ngôn ngữ và hiển thị
- Mọi nhãn, thông báo, comment nghiệp vụ và tài liệu đều viết tiếng Việt có dấu.
- Ngày hiển thị và nhập theo định dạng `dd/MM/yyyy`; số dùng dấu chấm phân cách hàng nghìn; phần trăm có 1 chữ số thập phân.
- Console Python phải `reconfigure(encoding="utf-8")`. File `.ps1` có tiếng Việt phải lưu UTF-8 **có BOM**.

## Trước khi báo "xong"
1. `dotnet build TIW.Crm.sln` không lỗi, không cảnh báo.
2. `dotnet test tests/TIW.Crm.Tests` đạt 100%.
3. Chạy `tests/e2e/kiem_thu_e2e.py` trên app đang chạy: toàn bộ ca UAT đạt (xem `60-kiem-thu.md`).
4. E2E có ghi dữ liệu, nên sau khi chạy phải drop DB rồi để app tự seed lại.
5. Nếu giao diện thay đổi: chụp lại ảnh trong `docs/anh-giao-dien/` và cập nhật README.
