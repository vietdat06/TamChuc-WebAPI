using Microsoft.AspNetCore.Http;

namespace TChuc.DTOs;

public class ThongTinChuaDto
{
    public int MaThongTin { get; set; }
    public int? MaNguoiTao { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string DanhMuc { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public DateOnly NgayCapNhat { get; set; }
    public bool TrangThai { get; set; }
}

public class ThongTinChuaListResponseDto
{
    public string? Message { get; set; }
    public int TongSo { get; set; }
    public List<ThongTinChuaDto> Data { get; set; } = [];
}

public class ThongTinChuaActionResponseDto
{
    public string Message { get; set; } = string.Empty;
    public ThongTinChuaDto Data { get; set; } = new();
}

public class ThongTinChuaFormRequestDto
{
    public string? TieuDe { get; set; }
    public string? DanhMuc { get; set; }
    public string? NoiDung { get; set; }
    public IFormFile? HinhAnh { get; set; }
    public bool? TrangThai { get; set; }
}
