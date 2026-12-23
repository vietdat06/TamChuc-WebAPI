using TChuc.DTOs;

namespace TChuc.Services;

public interface IQueService
{
    Task<ServiceResult<KetQuaRutQueDto>> RutQueAsync(
        int maNguoiDung,
        RutQueRequestDto request,
        CancellationToken cancellationToken = default);

    Task<List<LichSuRutQueDto>> LayLichSuRutQueAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default);

    Task<List<QueResponseDto>> LayDanhSachQueAsync(
        string? keyword,
        string? loaiQue,
        bool? trangThai,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QueResponseDto>> ThemQueAsync(
        QueCreateUpdateDto dto,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<QueResponseDto>> SuaQueAsync(
        int maQue,
        QueCreateUpdateDto dto,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<object>> XoaQueAsync(
        int maQue,
        CancellationToken cancellationToken = default);
}
