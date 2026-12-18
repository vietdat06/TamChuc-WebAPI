using System;

namespace TChuc.DTOs
{
    public class RutQueRequestDTO
    {
        public int MaNguoiDung { get; set; }
        public string? LoiCauNguyen { get; set; }
    }

    public class KetQuaRutQueDTO
    {
        public int MaQue { get; set; }
        public int SoQue { get; set; }
        public string TenQue { get; set; } = string.Empty;
        public string LoaiQue { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string LoiGiaiNghia { get; set; } = string.Empty;
        public DateOnly ThoiGianRut { get; set; }
        public int DiemCongDucNhanDuoc { get; set; }
    }

    public class QueCreateUpdateDTO
    {
        public int SoQue { get; set; }
        public string TenQue { get; set; } = string.Empty;
        public string LoaiQue { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string LoiGiaiNghia { get; set; } = string.Empty;
        public bool TrangThai { get; set; } = true;
    }

    public class QueResponseDTO
    {
        public int MaQue { get; set; }
        public int SoQue { get; set; }
        public string TenQue { get; set; } = string.Empty;
        public string LoaiQue { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string LoiGiaiNghia { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
    }

    public class LichSuRutQueDTO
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
}