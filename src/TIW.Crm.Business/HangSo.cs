namespace TIW.Crm.Business;

public static class VaiTroMa
{
    public const string BanGiamDoc = "BGD";
    public const string QuanLyCoSo = "QLCS";
    public const string TuVanVien = "TVV";
    public const string Cskh = "CSKH";

    public const string QuanLy = BanGiamDoc + "," + QuanLyCoSo;
    public const string XemLead = TuVanVien + "," + QuanLy;
    public const string TatCa = BanGiamDoc + "," + QuanLyCoSo + "," + TuVanVien + "," + Cskh;
}

public static class TrangThaiLead
{
    public const string Moi = "Mới";
    public const string DangTuVan = "Đang tư vấn";
    public const string DaHenTest = "Đã hẹn test";
    public const string DaChuyenDoi = "Đã chuyển đổi";
    public const string RoiBo = "Rời bỏ";
    public static readonly string[] TatCa = [Moi, DangTuVan, DaHenTest, DaChuyenDoi, RoiBo];
    public static readonly string[] DangXuLy = [Moi, DangTuVan, DaHenTest];
    public static bool DaKetThuc(string s) => s is DaChuyenDoi or RoiBo;
}

public static class TrangThaiNguoiDung
{
    public const string HoatDong = "Đang hoạt động";
    public const string DaKhoa = "Đã khóa";
    public const string NgungHoatDong = "Ngừng hoạt động";
}

public static class DanhMuc
{
    public static readonly string[] GioiTinh = ["Nam", "Nữ"];
    public static readonly string[] KenhTiepCan = ["Trực tiếp", "Hotline", "Zalo", "Messenger", "Form website"];
    public static readonly string[] DoiTuong = ["Học sinh", "Sinh viên", "Người đi làm"];
    public static readonly string[] HinhThucTuongTac = ["Gọi điện", "Nhắn tin", "Gặp trực tiếp"];
    /// <summary>Kết quả gợi ý sẵn để thống nhất cách ghi giữa các tư vấn viên (mục 3.3.2, bảng LichSuChamSoc).</summary>
    public static readonly string[] KetQuaGoiY =
    [
        "Quan tâm, cần tư vấn thêm", "Hỏi học phí và lịch học", "Đã gửi thông tin khóa học", "Đã gửi bảng giá và lộ trình",
        "Cần gọi lại", "Không nghe máy", "Không liên lạc được", "Hỏi ý kiến phụ huynh", "Đang cân nhắc học phí",
        "Đã hẹn test", "Đã làm test đầu vào", "Đã đăng ký khóa học", "Lịch học không phù hợp", "Từ chối vì học phí",
        "Chọn trung tâm khác", "Chưa có nhu cầu",
    ];
    /// <summary>Kết quả cho thấy cần chủ động liên hệ lại (dùng cho nhắc lịch chăm sóc).</summary>
    public static readonly string[] KetQuaCanLienHeLai =
        ["Cần gọi lại", "Không nghe máy", "Hỏi ý kiến phụ huynh", "Đang cân nhắc học phí", "Quan tâm, cần tư vấn thêm", "Đã gửi bảng giá và lộ trình", "Đã gửi thông tin khóa học", "Hỏi học phí và lịch học"];
    /// <summary>Kết quả không liên lạc được với lead: tính vào "số lần không nghe máy liên tiếp", không làm mới "lần liên lạc được gần nhất".</summary>
    public static readonly string[] KetQuaKhongLienLac = ["Không nghe máy", "Không liên lạc được"];
    /// <summary>Kết quả chốt lead (đăng ký hoặc rời bỏ). Khi chốt, lần tương tác cuối mang kết quả này không tính vào đặc trưng liên lạc
    /// (cùng quy ước với dữ liệu huấn luyện, app/features.py::KET_QUA_CHOT).</summary>
    public static readonly string[] KetQuaChot =
        ["Đã đăng ký khóa học", "Chưa có nhu cầu", "Từ chối vì học phí", "Lịch học không phù hợp", "Chọn trung tâm khác", "Không liên lạc được"];
    public const string KetQuaHenTest = "Đã hẹn test";
    public const string KetQuaDaLamTest = "Đã làm test đầu vào";
    public static readonly decimal[] Band = [.. Enumerable.Range(0, 19).Select(i => i * 0.5m)];
    public static readonly string[] TrangThaiHocVien = ["Đang học", "Đã hoàn thành", "Bảo lưu"];
    public static readonly string[] HangThanhVien = ["Thường", "Thân thiết", "VIP"];
    public static readonly string[] QuanHeGiamHo = ["Cha", "Mẹ", "Người giám hộ"];
    public static readonly string[] TrangThaiYeuCau = ["Mới", "Đang xử lý", "Đã giải quyết"];
    public static readonly string[] TrangThaiHoatDongTriAn = ["Đang áp dụng", "Tạm dừng"];
    public static readonly string[] NgayTrongTuan = ["T2-T4-T6", "T3-T5-T7", "T2-T4", "T3-T5", "T7-CN"];
    public static readonly string[] CaHoc = ["08:30-11:30", "14:00-16:00", "14:00-17:00", "18:00-20:00", "19:30-21:30"];
}

/// <summary>Chỉ ghi danh khi học viên đã thanh toán toàn bộ học phí (không có thanh toán một phần, không ghi danh khi chưa thanh toán).</summary>
public static class TrangThaiThanhToan
{
    public const string DaThanhToan = "Đã thanh toán";
}

public static class TrangThaiYeuCau
{
    public const string Moi = "Mới";
    public const string DangXuLy = "Đang xử lý";
    public const string DaGiaiQuyet = "Đã giải quyết";
}
