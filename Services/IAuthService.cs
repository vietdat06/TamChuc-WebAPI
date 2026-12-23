using TChuc.DTOs;

namespace TChuc.Services;

public interface IAuthService
{
    Task<ServiceResult<UserProfileDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AuthResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<UserProfileDto>> GetMeAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default);
}
