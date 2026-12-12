namespace TChuc.DTOs
{
    // API 4: Lịch sử tích điểm công đức (khớp 8 trường trong bảng đặc tả)
    public class LichSuCongDucItemDto
    {
        public int MaLichSu { get; set; }
        public int MaNguoiDung { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public int MaQuyTac { get; set; }
        public string TenHoatDong { get; set; } = string.Empty;
        public int DiemCongDuc { get; set; }
        public string GhiChu { get; set; } = string.Empty;
        public DateOnly ThoiGianTichDiem { get; set; }
    }

    // API 5 & API 6: Cấu hình quy tắc tính điểm công đức
    public class QuyTacCongDucDto
    {
        public int MaQuyTac { get; set; }
        public string MaHoatDong { get; set; } = string.Empty;
        public string TenHoatDong { get; set; } = string.Empty;
        public int MucDiemThuong { get; set; }
        public int GioiHanLuotNgay { get; set; }
        public bool TrangThai { get; set; }
    }

    // API 6: Dữ liệu đầu vào cập nhật quy tắc
    public class UpdateQuyTacCongDucRequest
    {
        public string? TenHoatDong { get; set; }
        public int? MucDiemThuong { get; set; }
        public int? GioiHanLuotNgay { get; set; }
        public bool? TrangThai { get; set; }
    }
}