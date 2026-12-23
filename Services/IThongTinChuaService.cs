using TChuc.DTOs;

namespace TChuc.Services;

public interface IThongTinChuaService
{
    Task<ServiceResult<ThongTinChuaListResponseDto>> GetListAsync(
        string? keyword,
        string? danhMuc,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ThongTinChuaDto>> GetByIdAsync(
        int maThongTin,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ThongTinChuaDto>> CreateAsync(
        int maNguoiTao,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ThongTinChuaDto>> UpdateAsync(
        int maThongTin,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<object>> DeleteAsync(
        int maThongTin,
        CancellationToken cancellationToken = default);
}
