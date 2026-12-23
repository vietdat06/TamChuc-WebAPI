using TChuc.DTOs;

namespace TChuc.Services;

public interface IBaiGiangVideoService
{
    // User endpoints
    Task<List<BaiGiangVideoItemDto>> GetDanhSachAsync(
        string? keyword,
        string? loaiNoiDung,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BaiGiangVideoDetailDto>> GetChiTietAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<LichSuXemResponseDto>> LuuLichSuXemAsync(
        int maNguoiDung,
        CreateLichSuXemRequest request,
        CancellationToken cancellationToken = default);

    // Admin endpoints
    Task<ServiceResult<BaiGiangVideoListResponseDto>> AdminGetAllAsync(
        string? keyword,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BaiGiangVideoDetailDto>> AdminGetByIdAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BaiGiangVideoDetailDto>> AdminCreateAsync(
        int maNguoiDang,
        BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BaiGiangVideoDetailDto>> AdminUpdateAsync(
        int maNoiDung,
        BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<object>> AdminSoftDeleteAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default);
}
