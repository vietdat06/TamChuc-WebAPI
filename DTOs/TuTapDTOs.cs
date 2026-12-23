namespace TChuc.DTOs;

public class TuTapServiceResult<T>
{
    public int StatusCode { get; init; }
    public string? Message { get; init; }
    public string? ChiTiet { get; init; }
    public T? Data { get; init; }

    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public static TuTapServiceResult<T> Ok(T data) => new()
    {
        StatusCode = StatusCodes.Status200OK,
        Data = data
    };

    public static TuTapServiceResult<T> Created(T data) => new()
    {
        StatusCode = StatusCodes.Status201Created,
        Data = data
    };

    public static TuTapServiceResult<T> Fail(int statusCode, string message, string? chiTiet = null) => new()
    {
        StatusCode = statusCode,
        Message = message,
        ChiTiet = chiTiet
    };
}

public class LichSuTuTapItemDto
{
    public int MaLichSuTuTap { get; set; }
    public int MaNguoiDung { get; set; }
    public string LoaiHinh { get; set; } = string.Empty;
    public int SoLanGoHoacTrangHat { get; set; }
    public int? ThoiLuongPhien { get; set; }
    public DateOnly ThoiGianThucHien { get; set; }
}

public class ThongKeTheoLoaiHinhDto
{
    public string LoaiHinh { get; set; } = string.Empty;
    public int SoPhien { get; set; }
    public long TongSoLanGoHoacTrangHat { get; set; }
    public long TongThoiLuongPhien { get; set; }
}

public class ThongKeTuTapResponseDto
{
    public int TongSoPhien { get; set; }
    public long TongSoLanGoHoacTrangHat { get; set; }
    public long TongThoiLuongPhien { get; set; }
    public List<ThongKeTheoLoaiHinhDto> ThongKeTheoLoaiHinh { get; set; } = [];
    public List<LichSuTuTapItemDto> LichSuGanDay { get; set; } = [];
}

public class DangThucHanhResponseDto
{
    public int TongDangThucHanh { get; set; }
    public Dictionary<string, int> ChiTiet { get; set; } = new();
    public DateTime ThoiDiemCapNhat { get; set; }
}

public class CapNhatTrangThaiThucHanhRequestDto
{
    public string? HanhDong { get; set; }
    public string? LoaiHinh { get; set; }
    public string? LoaiHinhCu { get; set; }
}

public class CapNhatTrangThaiThucHanhResponseDto : DangThucHanhResponseDto
{
    public string Message { get; set; } = string.Empty;
}

public class LuuLichSuTuTapRequestDto
{
    public string? LoaiHinh { get; set; }
    public int? SoLanGoHoacTrangHat { get; set; }
    public int? ThoiLuongPhien { get; set; }
}

public class LuuLichSuTuTapResponseDto
{
    public string Message { get; set; } = string.Empty;
    public LichSuTuTapItemDto LichSuTuTap { get; set; } = new();
    public bool DuocCongDiem { get; set; }
    public int DiemCongDucNhanDuoc { get; set; }
    public int TongDiemCongDucMoi { get; set; }
    public string? LyDoKhongCongDiem { get; set; }
    public DangThucHanhResponseDto SoNguoiDangThucHanh { get; set; } = new();
}
