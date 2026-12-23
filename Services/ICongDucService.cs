using TChuc.DTOs;

namespace TChuc.Services;

public interface ICongDucService
{
    Task<ServiceResult<ThongTinCongDucDto>> GetThongTinCongDucAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default);

    Task<(List<LichSuCongDucDto> Data, string? Message)> GetLichSuCongDucAsync(
        int maNguoiDung,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        string? loaiHoatDong,
        CancellationToken cancellationToken = default);
}
