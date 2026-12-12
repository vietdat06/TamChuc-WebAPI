using TChuc.DTOs;

namespace TChuc.Services
{
    public interface ICongDucService
    {
        Task<(int StatusCode, string Message, List<LichSuCongDucItemDto>? Data)> GetLichSuCongDucAsync(
            string? keyword, DateOnly? tuNgay, DateOnly? denNgay);

        Task<List<QuyTacCongDucDto>> GetDanhSachQuyTacAsync();

        Task<(int StatusCode, string Message, QuyTacCongDucDto? Data)> CapNhatQuyTacAsync(
            int maQuyTac, UpdateQuyTacCongDucRequest request);
    }
}