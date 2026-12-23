using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;

namespace TChuc.Services;

public class CongDucService(TamChucDbContext context) : ICongDucService
{
    private static string TinhCapBac(int tongDiem)
    {
        if (tongDiem >= 500) return "Đại Thiện Tâm";
        if (tongDiem >= 200) return "Thiện Tâm";
        if (tongDiem >= 50) return "Phát Tâm";
        return "Sơ Tâm";
    }

    public async Task<ServiceResult<ThongTinCongDucDto>> GetThongTinCongDucAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default)
    {
        var nguoiDung = await context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNguoiDung == maNguoiDung, cancellationToken);

        if (nguoiDung is null)
        {
            return ServiceResult<ThongTinCongDucDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng tương ứng trong hệ thống");
        }

        var dto = new ThongTinCongDucDto
        {
            MaNguoiDung = maNguoiDung,
            TongDiemCongDuc = nguoiDung.TongDiemCongDuc,
            CapBacCongDuc = TinhCapBac(nguoiDung.TongDiemCongDuc)
        };

        var message = nguoiDung.TongDiemCongDuc == 0
            ? "Bạn chưa có lịch sử tích điểm công đức nào"
            : null;

        return ServiceResult<ThongTinCongDucDto>.Ok(dto, message);
    }

    public async Task<(List<LichSuCongDucDto> Data, string? Message)> GetLichSuCongDucAsync(
        int maNguoiDung,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        string? loaiHoatDong,
        CancellationToken cancellationToken = default)
    {
        var baseQuery = context.LichsuCongducs
            .AsNoTracking()
            .Include(x => x.MaQuyTacNavigation)
            .Where(x => x.MaNguoiDung == maNguoiDung);

        var hasAnyHistory = await baseQuery.AnyAsync(cancellationToken);
        if (!hasAnyHistory)
        {
            return ([], "Bạn chưa có lịch sử tích điểm công đức nào");
        }

        var filteredQuery = baseQuery;

        if (tuNgay.HasValue)
        {
            filteredQuery = filteredQuery.Where(x => x.ThoiGianTichDiem >= tuNgay.Value);
        }

        if (denNgay.HasValue)
        {
            filteredQuery = filteredQuery.Where(x => x.ThoiGianTichDiem <= denNgay.Value);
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
            .ThenByDescending(x => x.MaLichSu)
            .Select(x => new LichSuCongDucDto
            {
                MaLichSu = x.MaLichSu,
                MaNguoiDung = x.MaNguoiDung,
                LoaiHoatDong = x.MaQuyTacNavigation.TenHoatDong,
                DiemCongDuc = x.DiemCongDuc,
                ThoiGianTichDiem = x.ThoiGianTichDiem,
                GhiChu = x.GhiChu
            })
            .ToListAsync(cancellationToken);

        return list.Count == 0
            ? (list, "Không tìm thấy lịch sử công đức phù hợp với điều kiện lọc")
            : (list, null);
    }
}
