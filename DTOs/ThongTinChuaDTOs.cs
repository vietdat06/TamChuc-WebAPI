using Microsoft.AspNetCore.Http;

namespace TChuc.DTOs;

public class ThongTinChuaServiceResult<T>
{
    public int StatusCode { get; init; }
    public string? Message { get; init; }
    public string? ChiTiet { get; init; }
    public T? Data { get; init; }

    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public static ThongTinChuaServiceResult<T> Ok(T data, string? message = null) => new()
    {
        StatusCode = StatusCodes.Status200OK,
        Message = message,
        Data = data
    };

    public static ThongTinChuaServiceResult<T> Created(T data, string message) => new()
    {
        StatusCode = StatusCodes.Status201Created,
        Message = message,
        Data = data
    };

    public static ThongTinChuaServiceResult<T> Fail(int statusCode, string message, string? chiTiet = null) => new()
    {
        StatusCode = statusCode,
        Message = message,
        ChiTiet = chiTiet
    };
}

public class ThongTinChuaDto
{
    public int MaThongTin { get; set; }
    public int MaNguoiTao { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string DanhMuc { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? HinhAnh { get; set; }
    public DateOnly NgayCapNhat { get; set; }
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
}
