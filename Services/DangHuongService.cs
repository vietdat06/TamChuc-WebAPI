using System.Data;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;
using TChuc.Helpers;

namespace TChuc.Services;

public class DangHuongService(TamChucDbContext context) : IDangHuongService
{
    private const string MaHoatDongDangHuong = "DANG_HUONG";

    public async Task<ServiceResult<DangHuongResponseDto>> CreateAsync(
        int maNguoiDung,
        DangHuongRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var khuVucTho = request.KhuVucTho?.Trim() ?? string.Empty;
        var loaiHuong = request.LoaiHuong?.Trim() ?? string.Empty;
        var loiKhanNguyen = string.IsNullOrWhiteSpace(request.LoiKhanNguyen) ? null : request.LoiKhanNguyen.Trim();

        if (string.IsNullOrEmpty(khuVucTho) || string.IsNullOrEmpty(loaiHuong))
        {
            return ServiceResult<DangHuongResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Vui lòng chọn đủ thông tin");
        }

        if (khuVucTho.Length > 255 || loaiHuong.Length > 255 || (loiKhanNguyen?.Length ?? 0) > 255)
        {
            return ServiceResult<DangHuongResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Các trường khuVucTho, loaiHuong, loiKhanNguyen không được vượt quá 255 ký tự.");
        }

        var today = AppHelpers.GetVietnamToday();

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var nguoiDung = await context.NguoiDungs
            .FirstOrDefaultAsync(x => x.MaNguoiDung == maNguoiDung, cancellationToken);

        if (nguoiDung is null)
        {
            return ServiceResult<DangHuongResponseDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng tương ứng.");
        }

        var entity = new LichsuDanghuong
        {
            MaNguoiDung = maNguoiDung,
            KhuVucTho = khuVucTho,
            LoaiHuong = loaiHuong,
            LoiKhanNguyen = loiKhanNguyen,
            ThoiGianDang = today
        };

        context.LichsuDanghuongs.Add(entity);

        var merit = await MeritAwardHelper.TryAwardAsync(
            context,
            nguoiDung,
            MaHoatDongDangHuong,
            $"Dâng hương tại {khuVucTho} ({loaiHuong})",
            today,
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var message = merit.DuocCongDiem
            ? $"Dâng hương thành công. Bạn nhận được {merit.DiemCongDucNhanDuoc} điểm công đức."
            : "Dâng hương thành công";

        return ServiceResult<DangHuongResponseDto>.Created(new DangHuongResponseDto
        {
            MaDangHuong = entity.MaDangHuong,
            MaNguoiDung = entity.MaNguoiDung,
            KhuVucTho = entity.KhuVucTho,
            LoaiHuong = entity.LoaiHuong,
            LoiKhanNguyen = entity.LoiKhanNguyen,
            ThoiGianDang = entity.ThoiGianDang,
            DuocCongDiem = merit.DuocCongDiem,
            DiemCongDucNhanDuoc = merit.DiemCongDucNhanDuoc,
            TongDiemCongDucMoi = merit.TongDiemCongDucMoi,
            LyDoKhongCongDiem = merit.LyDoKhongCongDiem
        }, message);
    }
}
