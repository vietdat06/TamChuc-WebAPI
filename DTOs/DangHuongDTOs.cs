using System.ComponentModel.DataAnnotations;

namespace TChuc.DTOs;

public class DangHuongRequestDto
{
    [Required(ErrorMessage = "Vui lòng chọn khu vực thờ.")]
    [MaxLength(255, ErrorMessage = "Khu vực thờ không được vượt quá 255 ký tự.")]
    public string KhuVucTho { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại hương.")]
    [MaxLength(255, ErrorMessage = "Loại hương không được vượt quá 255 ký tự.")]
    public string LoaiHuong { get; set; } = string.Empty;

    [MaxLength(255, ErrorMessage = "Lời khấn nguyện không được vượt quá 255 ký tự.")]
    public string? LoiKhanNguyen { get; set; }
}

public class DangHuongResponseDto
{
    public int MaDangHuong { get; set; }
    public int MaNguoiDung { get; set; }
    public string KhuVucTho { get; set; } = string.Empty;
    public string LoaiHuong { get; set; } = string.Empty;
    public string? LoiKhanNguyen { get; set; }
    public DateOnly ThoiGianDang { get; set; }
    public bool DuocCongDiem { get; set; }
    public int DiemCongDucNhanDuoc { get; set; }
    public int TongDiemCongDucMoi { get; set; }
    public string? LyDoKhongCongDiem { get; set; }
}
