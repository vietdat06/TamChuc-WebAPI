namespace TChuc.DTOs
{
    // API 1: Danh sách rút gọn bài giảng / video
    public class BaiGiangVideoItemDto
    {
        public int MaNoiDung { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string? TenGiangSu { get; set; }
        public string LoaiNoiDung { get; set; } = string.Empty;
        public int? ThoiLuong { get; set; }
        public string? HinhAnh { get; set; }
        public int LuotXem { get; set; }
    }

    // API 2: Chi tiết đầy đủ bài giảng / video (khớp 11 trường trong bảng đặc tả)
    public class BaiGiangVideoDetailDto
    {
        public int MaNoiDung { get; set; }
        public int MaNguoiDang { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string? TenGiangSu { get; set; }
        public string LoaiNoiDung { get; set; } = string.Empty;
        public int? ThoiLuong { get; set; }
        public string? HinhAnh { get; set; }
        public string? DuongDanTep { get; set; }
        public string? NoiDungVanBan { get; set; }
        public int LuotXem { get; set; }
        public bool TrangThai { get; set; }
    }

    // API 3: Dữ liệu đầu vào ghi nhận lịch sử xem
    public class CreateLichSuXemRequest
    {
        public int? MaNguoiDung { get; set; }
        public int? MaNoiDung { get; set; }
        public string? ThoiGianXem { get; set; }
    }

    // API 3: Dữ liệu trả về sau khi lưu lịch sử xem
    public class LichSuXemResponseDto
    {
        public int MaLichSuXem { get; set; }
        public int? MaNguoiDung { get; set; }
        public int MaNoiDung { get; set; }
        public string ThoiGianXem { get; set; } = string.Empty;
    }
}