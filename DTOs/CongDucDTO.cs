namespace TChuc.DTOs
{
    public class ThongTinCongDucDTO
    {
        public int maNguoiDung { get; set; }
        public int tongDiemCongDuc { get; set; }
        public string capBacCongDuc { get; set; } = string.Empty;
    }

    public class LichSuCongDucDTO
    {
        public int maLichSu { get; set; }
        public int maNguoiDung { get; set; }
        public string loaiHoatDong { get; set; } = string.Empty;
        public int diemCongDuc { get; set; }
        public DateOnly thoiGianTichDiem { get; set; }
        public string? ghiChu { get; set; }
    }
}