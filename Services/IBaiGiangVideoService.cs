using TChuc.DTOs;

namespace TChuc.Services
{
    public interface IBaiGiangVideoService
    {
        Task<List<BaiGiangVideoItemDto>> GetDanhSachAsync(string? keyword, string? loaiNoiDung);
        Task<(int StatusCode, string Message, BaiGiangVideoDetailDto? Data)> GetChiTietAsync(int maNoiDung);
        Task<(int StatusCode, string Message, LichSuXemResponseDto? Data)> LuuLichSuXemAsync(CreateLichSuXemRequest request);
    }
}