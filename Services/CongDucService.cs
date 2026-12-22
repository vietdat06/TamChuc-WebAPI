using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;

namespace TChuc.Services
{
    public interface ICongDucService
    {
        Task<(ThongTinCongDucDTO Data, string? Message)> GetThongTinCongDucAsync(int maNguoiDung);
        Task<(List<LichSuCongDucDTO> Data, string? Message)> GetLichSuCongDucAsync(int maNguoiDung, DateTime? tuNgay, DateTime? denNgay, string? loaiHoatDong);
    }

    public class CongDucService : ICongDucService
    {
        private readonly TamChucDbContext _context;

        public CongDucService(TamChucDbContext context)
        {
            _context = context;
        }

        private string TinhCapBac(int tongDiem)
        {
            if (tongDiem >= 500) return "Đại Thiện Tâm";
            if (tongDiem >= 200) return "Thiện Tâm";
            if (tongDiem >= 50) return "Phát Tâm";
            return "Sơ Tâm";
        }

        public async Task<(ThongTinCongDucDTO Data, string? Message)> GetThongTinCongDucAsync(int maNguoiDung)
        {
            var nguoiDung = await _context.NguoiDungs
                .FirstOrDefaultAsync(x => x.MaNguoiDung == maNguoiDung);

            if (nguoiDung == null || nguoiDung.TongDiemCongDuc == 0)
            {
                return (new ThongTinCongDucDTO
                {
                    maNguoiDung = maNguoiDung,
                    tongDiemCongDuc = 0,
                    capBacCongDuc = "Sơ Tâm"
                }, "Bạn chưa có lịch sử tích điểm công đức nào");
            }

            return (new ThongTinCongDucDTO
            {
                maNguoiDung = maNguoiDung,
                tongDiemCongDuc = nguoiDung.TongDiemCongDuc,
                capBacCongDuc = TinhCapBac(nguoiDung.TongDiemCongDuc)
            }, null);
        }

        public async Task<(List<LichSuCongDucDTO> Data, string? Message)> GetLichSuCongDucAsync(
            int maNguoiDung, DateTime? tuNgay, DateTime? denNgay, string? loaiHoatDong)
        {
            var baseQuery = _context.LichsuCongducs
                .Include(x => x.MaQuyTacNavigation)
                .Where(x => x.MaNguoiDung == maNguoiDung);

            bool hasAnyHistory = await baseQuery.AnyAsync();
            if (!hasAnyHistory)
            {
                return (new List<LichSuCongDucDTO>(), "Bạn chưa có lịch sử tích điểm công đức nào");
            }

            var filteredQuery = baseQuery.AsQueryable();

            if (tuNgay.HasValue)
            {
                var fromDate = DateOnly.FromDateTime(tuNgay.Value);
                filteredQuery = filteredQuery.Where(x => x.ThoiGianTichDiem >= fromDate);
            }

            if (denNgay.HasValue)
            {
                var toDate = DateOnly.FromDateTime(denNgay.Value);
                filteredQuery = filteredQuery.Where(x => x.ThoiGianTichDiem <= toDate);
            }

            if (!string.IsNullOrWhiteSpace(loaiHoatDong))
            {
                var lhd = loaiHoatDong.Trim().ToLower();
                filteredQuery = filteredQuery.Where(x =>
                    x.MaQuyTacNavigation.MaHoatDong.ToLower() == lhd ||
                    x.MaQuyTacNavigation.TenHoatDong.ToLower().Contains(lhd));
            }

            var list = await filteredQuery
                .OrderByDescending(x => x.ThoiGianTichDiem)
                .Select(x => new LichSuCongDucDTO
                {
                    maLichSu = x.MaLichSu,
                    maNguoiDung = x.MaNguoiDung,
                    loaiHoatDong = x.MaQuyTacNavigation.TenHoatDong,
                    diemCongDuc = x.DiemCongDuc,
                    thoiGianTichDiem = x.ThoiGianTichDiem,
                    ghiChu = x.GhiChu
                }).ToListAsync();

            if (!list.Any())
                return (list, "Không tìm thấy lịch sử công đức phù hợp với điều kiện lọc");

            return (list, null);
        }
    }
}