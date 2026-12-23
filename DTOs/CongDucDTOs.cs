namespace TChuc.DTOs;

public class ThongTinCongDucDto
{
    public int MaNguoiDung { get; set; }
    public int TongDiemCongDuc { get; set; }
    public string CapBacCongDuc { get; set; } = string.Empty;
}

public class LichSuCongDucDto
{
    public int MaLichSu { get; set; }
    public int MaNguoiDung { get; set; }
    public string LoaiHoatDong { get; set; } = string.Empty;
    public int DiemCongDuc { get; set; }
    public DateOnly ThoiGianTichDiem { get; set; }
    public string? GhiChu { get; set; }
}
