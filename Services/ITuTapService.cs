using TChuc.DTOs;

namespace TChuc.Services;

public interface ITuTapService
{
    Task<ServiceResult<ThongKeTuTapResponseDto>> GetThongKeAsync(
        int maNguoiDung,
        string? loaiHinh,
        CancellationToken cancellationToken = default);

    ServiceResult<DangThucHanhResponseDto> GetDangThucHanh(string? loaiHinh);

    ServiceResult<CapNhatTrangThaiThucHanhResponseDto> CapNhatTrangThaiThucHanh(
        int maNguoiDung,
        CapNhatTrangThaiThucHanhRequestDto? request);

    Task<ServiceResult<LuuLichSuTuTapResponseDto>> LuuPhienTuTapAsync(
        int maNguoiDung,
        LuuLichSuTuTapRequestDto? request,
        CancellationToken cancellationToken = default);
}
