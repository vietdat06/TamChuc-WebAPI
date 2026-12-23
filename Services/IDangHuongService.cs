using TChuc.DTOs;

namespace TChuc.Services;

public interface IDangHuongService
{
    Task<ServiceResult<DangHuongResponseDto>> CreateAsync(
        int maNguoiDung,
        DangHuongRequestDto request,
        CancellationToken cancellationToken = default);
}
