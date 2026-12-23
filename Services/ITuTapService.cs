using TChuc.DTOs;

namespace TChuc.Services;

public interface ITuTapService
{
    Task<TuTapServiceResult<ThongKeTuTapResponseDto>> GetThongKeAsync(
        int maNguoiDung,
        string? loaiHinh,
        CancellationToken cancellationToken = default);

    TuTapServiceResult<DangThucHanhResponseDto> GetDangThucHanh(string? loaiHinh);

    TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto> CapNhatTrangThaiThucHanh(
        int maNguoiDung,
        CapNhatTrangThaiThucHanhRequestDto? request);

    Task<TuTapServiceResult<LuuLichSuTuTapResponseDto>> LuuPhienTuTapAsync(
        int maNguoiDung,
        LuuLichSuTuTapRequestDto? request,
        CancellationToken cancellationToken = default);
}
