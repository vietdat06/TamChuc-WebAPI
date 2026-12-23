using TChuc.DTOs;

namespace TChuc.Services;

public interface IThongTinChuaService
{
    Task<ThongTinChuaServiceResult<ThongTinChuaListResponseDto>> GetListAsync(
        string? keyword,
        string? danhMuc,
        CancellationToken cancellationToken = default);

    Task<ThongTinChuaServiceResult<ThongTinChuaDto>> GetByIdAsync(
        int maThongTin,
        CancellationToken cancellationToken = default);

    Task<ThongTinChuaServiceResult<ThongTinChuaDto>> CreateAsync(
        int maNguoiTao,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ThongTinChuaServiceResult<ThongTinChuaDto>> UpdateAsync(
        int maThongTin,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ThongTinChuaServiceResult<object>> DeleteAsync(
        int maThongTin,
        CancellationToken cancellationToken = default);
}
