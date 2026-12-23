using TChuc.DTOs;

namespace TChuc.Services;

public interface IAdminCongDucService
{
    Task<ServiceResult<List<LichSuCongDucItemDto>>> GetLichSuCongDucAsync(
        string? keyword,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        CancellationToken cancellationToken = default);

    Task<List<QuyTacCongDucDto>> GetDanhSachQuyTacAsync(
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QuyTacCongDucDto>> CapNhatQuyTacAsync(
        int maQuyTac,
        UpdateQuyTacCongDucRequest request,
        CancellationToken cancellationToken = default);
}
