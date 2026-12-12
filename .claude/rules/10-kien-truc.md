# Kiến trúc và yêu cầu phi chức năng
(Khóa luận mục 2.2.3, 2.2.6, 2.2.7, 3.1.3b, 3.4.7, 3.5.1)

## Mô hình 3 lớp (bắt buộc)
| Lớp | Project | Được làm | Không được làm |
|---|---|---|---|
| Trình bày (Presentation) | `src/TIW.Crm.Web` (ASP.NET Core MVC + Razor) | nhận request, kiểm tra quyền bằng `[Authorize(Roles=...)]`, gọi service, render view | truy vấn `DbContext` để xử lý nghiệp vụ; tự tính quy tắc nghiệp vụ |
| Xử lý nghiệp vụ (Business Logic) | `src/TIW.Crm.Business` | quy tắc nghiệp vụ, phạm vi dữ liệu theo vai trò (`UserScope`), tính đặc trưng, gọi dịch vụ dự đoán, báo cáo | phụ thuộc vào MVC/Razor |
| Dữ liệu (Data Access) | `src/TIW.Crm.Data` (EF Core + SQL Server) | entity, cấu hình ràng buộc, migration, seed | chứa logic nghiệp vụ |

- Các phụ thuộc đi theo một chiều Web → Business → Data, đăng ký bằng DI trong `DependencyInjection.cs`.
- Quy tắc không kiểm soát được bằng ràng buộc CSDL phải đặt ở lớp Business và có unit test, ví dụ:
  - khách hàng xác định theo tuổi;
  - chuyển trạng thái pipeline;
  - tổng hợp đặc trưng.
- Mọi thay đổi lược đồ đều qua **EF Core migration** (mục 3.5.1.2). Không sửa DB bằng tay.

## Dịch vụ dự đoán tách riêng
- Dịch vụ dự đoán là một tiến trình FastAPI độc lập (`ml-service/`), giao tiếp với CRM qua HTTP `POST /predict`. Xem `40-mo-hinh-du-doan.md`.
- CRM gọi dịch vụ với timeout **3 giây**.
- Khi dịch vụ lỗi, timeout hoặc không chạy, ứng dụng phải xử lý graceful (IT_03, UAT_14):
  - không treo giao diện;
  - danh sách lead vẫn hiển thị nhưng không kèm điểm;
  - có thông báo "điểm tạm thời chưa khả dụng";
  - các chức năng khác vẫn dùng được;
  - lỗi được ghi vào nhật ký ứng dụng.

## Yêu cầu phi chức năng (3.1.3b)
- **Hiệu năng:**
  - thao tác thông thường (tìm kiếm, cập nhật lead) phản hồi dưới 2 giây;
  - gọi API dự đoán và nhận kết quả dưới 3 giây;
  - danh sách "Lead của tôi" có kèm điểm hiển thị trung bình không quá 3 giây (UAT_35).
- **Bảo mật:**
  - mật khẩu băm trước khi lưu, không lưu dạng rõ;
  - phân quyền theo vai trò: tư vấn viên chỉ xem lead mình phụ trách, quản lý cơ sở xem toàn bộ dữ liệu cơ sở mình;
  - số điện thoại hiển thị dạng che, chỉ hiện đủ khi người có quyền bấm xem;
  - form POST có anti-forgery token.
- **Khả năng mở rộng:** mọi dữ liệu nghiệp vụ gắn `MaCoSo`; thêm cơ sở mới không phải đổi cấu trúc.
- **Tính khả dụng:** giao diện co giãn theo các độ phân giải màn hình văn phòng phổ biến.
- **Khả năng bảo trì:** giữ đúng 3 lớp như trên.
- **Khả năng truy vết:** lưu thời điểm tạo và cập nhật của bản ghi lead và khách hàng.
  - Các bảng nhật ký `LichSuChamSoc`, `LichSuXuLyYeuCau`, `LichSuTriAn` chỉ được thêm bản ghi mới.

## Môi trường triển khai (Bảng 3.43)
| Thành phần | Công nghệ | Địa chỉ local |
|---|---|---|
| Ứng dụng web CRM | ASP.NET Core 9 | http://localhost:5080 |
| Hệ quản trị CSDL | SQL Server (Windows auth), DB `TIW_CRM` | localhost |
| Dịch vụ dự đoán | FastAPI + scikit-learn (joblib) | http://127.0.0.1:8000 |
