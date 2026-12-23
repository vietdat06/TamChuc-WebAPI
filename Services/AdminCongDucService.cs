using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;

namespace TChuc.Services;

public class AdminCongDucService(TamChucDbContext context) : IAdminCongDucService
{
    public async Task<ServiceResult<List<LichSuCongDucItemDto>>> GetLichSuCongDucAsync(
        string? keyword,
        DateOnly? tuNgay,
        DateOnly? denNgay,
        CancellationToken cancellationToken = default)
    {
        if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
        {
            return ServiceResult<List<LichSuCongDucItemDto>>.Fail(
                StatusCodes.Status400BadRequest,
                "Khoảng thời gian lọc không hợp lệ (tuNgay phải nhỏ hơn hoặc bằng denNgay)");
        }

        var query = context.LichsuCongducs
            .AsNoTracking()
            .Include(x => x.MaNguoiDungNavigation)
            .Include(x => x.MaQuyTacNavigation)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(x => x.MaNguoiDungNavigation.HoTen.Contains(kw));
        }

        if (tuNgay.HasValue)
        {
            query = query.Where(x => x.ThoiGianTichDiem >= tuNgay.Value);
        }

        if (denNgay.HasValue)
        {
            query = query.Where(x => x.ThoiGianTichDiem <= denNgay.Value);
        }

        var data = await query
            .OrderByDescending(x => x.ThoiGianTichDiem)
            .ThenByDescending(x => x.MaLichSu)
            .Select(x => new LichSuCongDucItemDto
            {
                MaLichSu = x.MaLichSu,
                MaNguoiDung = x.MaNguoiDung,
                HoTen = x.MaNguoiDungNavigation.HoTen,
                MaQuyTac = x.MaQuyTac,
                TenHoatDong = x.MaQuyTacNavigation.TenHoatDong,
                DiemCongDuc = x.DiemCongDuc,
                GhiChu = x.GhiChu,
                ThoiGianTichDiem = x.ThoiGianTichDiem
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<List<LichSuCongDucItemDto>>.Ok(data, "Lấy lịch sử công đức thành công");
    }

    public async Task<List<QuyTacCongDucDto>> GetDanhSachQuyTacAsync(
        CancellationToken cancellationToken = default)
    {
        return await context.QuytacCongducs
            .AsNoTracking()
            .OrderBy(x => x.MaQuyTac)
            .Select(x => new QuyTacCongDucDto
            {
                MaQuyTac = x.MaQuyTac,
                MaHoatDong = x.MaHoatDong,
                TenHoatDong = x.TenHoatDong,
                MucDiemThuong = x.MucDiemThuong,
                GioiHanLuotNgay = x.GioiHanLuotNgay,
                TrangThai = x.TrangThai
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<QuyTacCongDucDto>> CapNhatQuyTacAsync(
        int maQuyTac,
        UpdateQuyTacCongDucRequest request,
        CancellationToken cancellationToken = default)
    {
        const string validationError = "Vui lòng nhập đầy đủ thông tin (tên hoạt động tối đa 255 ký tự) và giá trị điểm, số lượt phải là số nguyên không âm";

        var tenHoatDong = request.TenHoatDong?.Trim();
        if (string.IsNullOrEmpty(tenHoatDong) ||
            tenHoatDong.Length > 255 ||
            !request.MucDiemThuong.HasValue || request.MucDiemThuong.Value < 0 ||
            !request.GioiHanLuotNgay.HasValue || request.GioiHanLuotNgay.Value < 0)
        {
            return ServiceResult<QuyTacCongDucDto>.Fail(StatusCodes.Status400BadRequest, validationError);
        }

        var quyTac = await context.QuytacCongducs.FindAsync([maQuyTac], cancellationToken);
        if (quyTac is null)
        {
            return ServiceResult<QuyTacCongDucDto>.Fail(
                StatusCodes.Status404NotFound,
                $"Không tìm thấy quy tắc tính điểm với mã {maQuyTac}");
        }

        quyTac.TenHoatDong = tenHoatDong;
        quyTac.MucDiemThuong = request.MucDiemThuong.Value;
        quyTac.GioiHanLuotNgay = request.GioiHanLuotNgay.Value;
        if (request.TrangThai.HasValue)
        {
            quyTac.TrangThai = request.TrangThai.Value;
        }

        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<QuyTacCongDucDto>.Ok(new QuyTacCongDucDto
        {
            MaQuyTac = quyTac.MaQuyTac,
            MaHoatDong = quyTac.MaHoatDong,
            TenHoatDong = quyTac.TenHoatDong,
            MucDiemThuong = quyTac.MucDiemThuong,
            GioiHanLuotNgay = quyTac.GioiHanLuotNgay,
            TrangThai = quyTac.TrangThai
        }, "Cập nhật quy tắc tính điểm công đức thành công");
    }
}
