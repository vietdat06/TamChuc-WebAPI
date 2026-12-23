using System.ComponentModel.DataAnnotations;

namespace TChuc.DTOs;

public class RutQueRequestDto
{
    [MaxLength(255, ErrorMessage = "Lời cầu nguyện không được vượt quá 255 ký tự.")]
    public string? LoiCauNguyen { get; set; }
}

public class KetQuaRutQueDto
{
    public int MaRutQue { get; set; }
    public int MaQue { get; set; }
    public int SoQue { get; set; }
    public string TenQue { get; set; } = string.Empty;
    public string LoaiQue { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string LoiGiaiNghia { get; set; } = string.Empty;
    public DateOnly ThoiGianRut { get; set; }
    public bool DuocCongDiem { get; set; }
    public int DiemCongDucNhanDuoc { get; set; }
    public int TongDiemCongDucMoi { get; set; }
    public string? LyDoKhongCongDiem { get; set; }
}

public class QueCreateUpdateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Số quẻ phải là số nguyên dương.")]
    public int SoQue { get; set; }

    [Required(ErrorMessage = "Tên quẻ là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Tên quẻ không được vượt quá 255 ký tự.")]
    public string TenQue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Loại quẻ là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Loại quẻ không được vượt quá 255 ký tự.")]
    public string LoaiQue { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung quẻ là bắt buộc.")]
    public string NoiDung { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lời giải nghĩa là bắt buộc.")]
    public string LoiGiaiNghia { get; set; } = string.Empty;

    public bool TrangThai { get; set; } = true;
}

public class QueResponseDto
{
    public int MaQue { get; set; }
    public int SoQue { get; set; }
    public string TenQue { get; set; } = string.Empty;
    public string LoaiQue { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string LoiGiaiNghia { get; set; } = string.Empty;
    public bool TrangThai { get; set; }
}

public class LichSuRutQueDto
{
    public int MaRutQue { get; set; }
    public int SoQue { get; set; }
    public string TenQue { get; set; } = string.Empty;
    public string LoaiQue { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string LoiGiaiNghia { get; set; } = string.Empty;
    public string? LoiCauNguyen { get; set; }
    public DateOnly ThoiGianRut { get; set; }
}
