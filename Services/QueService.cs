using System.Data;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;
using TChuc.Helpers;

namespace TChuc.Services;

public class QueService(TamChucDbContext context) : IQueService
{
    private const string MaHoatDongRutQue = "RUT_QUE";

    public async Task<ServiceResult<KetQuaRutQueDto>> RutQueAsync(
        int maNguoiDung,
        RutQueRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var loiCauNguyen = string.IsNullOrWhiteSpace(request.LoiCauNguyen) ? null : request.LoiCauNguyen.Trim();
        if ((loiCauNguyen?.Length ?? 0) > 255)
        {
            return ServiceResult<KetQuaRutQueDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Lời cầu nguyện không được vượt quá 255 ký tự.");
        }

        var today = AppHelpers.GetVietnamToday();

        await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var nguoiDung = await context.NguoiDungs
            .FirstOrDefaultAsync(u => u.MaNguoiDung == maNguoiDung, cancellationToken);

        if (nguoiDung is null)
        {
            return ServiceResult<KetQuaRutQueDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng tương ứng trong hệ thống.");
        }

        var danhSachQue = await context.Ques
            .AsNoTracking()
            .Where(q => q.TrangThai)
            .ToListAsync(cancellationToken);

        if (danhSachQue.Count == 0)
        {
            return ServiceResult<KetQuaRutQueDto>.Fail(
                StatusCodes.Status404NotFound,
                "Chức năng rút quẻ hiện đang bảo trì (không có quẻ khả dụng).");
        }

        var queChon = danhSachQue[Random.Shared.Next(danhSachQue.Count)];

        var lichSu = new LichsuRutque
        {
            MaNguoiDung = maNguoiDung,
            MaQue = queChon.MaQue,
            LoiCauNguyen = loiCauNguyen,
            ThoiGianRut = today
        };

        context.LichsuRutques.Add(lichSu);

        var merit = await MeritAwardHelper.TryAwardAsync(
            context,
            nguoiDung,
            MaHoatDongRutQue,
            $"Rút quẻ số {queChon.SoQue} ({queChon.TenQue})",
            today,
            cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var message = merit.DuocCongDiem
            ? $"Rút quẻ thành công. Bạn nhận được {merit.DiemCongDucNhanDuoc} điểm công đức."
            : "Rút quẻ thành công";

        return ServiceResult<KetQuaRutQueDto>.Ok(new KetQuaRutQueDto
        {
            MaRutQue = lichSu.MaRutQue,
            MaQue = queChon.MaQue,
            SoQue = queChon.SoQue,
            TenQue = queChon.TenQue,
            LoaiQue = queChon.LoaiQue,
            NoiDung = queChon.NoiDung,
            LoiGiaiNghia = queChon.LoiGiaiNghia,
            ThoiGianRut = lichSu.ThoiGianRut,
            DuocCongDiem = merit.DuocCongDiem,
            DiemCongDucNhanDuoc = merit.DiemCongDucNhanDuoc,
            TongDiemCongDucMoi = merit.TongDiemCongDucMoi,
            LyDoKhongCongDiem = merit.LyDoKhongCongDiem
        }, message);
    }

    public async Task<List<LichSuRutQueDto>> LayLichSuRutQueAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default)
    {
        return await context.LichsuRutques
            .AsNoTracking()
            .Where(ls => ls.MaNguoiDung == maNguoiDung)
            .Join(context.Ques.AsNoTracking(),
                ls => ls.MaQue,
                q => q.MaQue,
                (ls, q) => new LichSuRutQueDto
                {
                    MaRutQue = ls.MaRutQue,
                    SoQue = q.SoQue,
                    TenQue = q.TenQue,
                    LoaiQue = q.LoaiQue,
                    NoiDung = q.NoiDung,
                    LoiGiaiNghia = q.LoiGiaiNghia,
                    LoiCauNguyen = ls.LoiCauNguyen,
                    ThoiGianRut = ls.ThoiGianRut
                })
            .OrderByDescending(x => x.ThoiGianRut)
            .ThenByDescending(x => x.MaRutQue)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<QueResponseDto>> LayDanhSachQueAsync(
        string? keyword,
        string? loaiQue,
        bool? trangThai,
        CancellationToken cancellationToken = default)
    {
        var query = context.Ques.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(q =>
                q.SoQue.ToString().Contains(kw) ||
                q.TenQue.ToLower().Contains(kw) ||
                q.NoiDung.ToLower().Contains(kw) ||
                q.LoiGiaiNghia.ToLower().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(loaiQue))
        {
            var lq = loaiQue.Trim().ToLower();
            query = query.Where(q => q.LoaiQue.ToLower() == lq);
        }

        if (trangThai.HasValue)
        {
            query = query.Where(q => q.TrangThai == trangThai.Value);
        }

        return await query
            .OrderBy(q => q.SoQue)
            .Select(q => new QueResponseDto
            {
                MaQue = q.MaQue,
                SoQue = q.SoQue,
                TenQue = q.TenQue,
                LoaiQue = q.LoaiQue,
                NoiDung = q.NoiDung,
                LoiGiaiNghia = q.LoiGiaiNghia,
                TrangThai = q.TrangThai
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<QueResponseDto>> ThemQueAsync(
        QueCreateUpdateDto dto,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateQueDto(dto, out var tenQue, out var loaiQue, out var noiDung, out var loiGiaiNghia);
        if (validationError is not null)
        {
            return ServiceResult<QueResponseDto>.Fail(StatusCodes.Status400BadRequest, validationError);
        }

        var exists = await context.Ques
            .AsNoTracking()
            .AnyAsync(q => q.SoQue == dto.SoQue || q.TenQue.ToLower() == tenQue.ToLower(), cancellationToken);

        if (exists)
        {
            return ServiceResult<QueResponseDto>.Fail(
                StatusCodes.Status409Conflict,
                "Số quẻ hoặc tên quẻ đã tồn tại trong hệ thống.");
        }

        var entity = new Que
        {
            SoQue = dto.SoQue,
            TenQue = tenQue,
            LoaiQue = loaiQue,
            NoiDung = noiDung,
            LoiGiaiNghia = loiGiaiNghia,
            TrangThai = dto.TrangThai
        };

        context.Ques.Add(entity);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppHelpers.IsUniqueConstraintViolation(ex))
        {
            return ServiceResult<QueResponseDto>.Fail(
                StatusCodes.Status409Conflict,
                "Số quẻ hoặc tên quẻ đã tồn tại trong hệ thống.");
        }

        return ServiceResult<QueResponseDto>.Created(MapToDto(entity), "Thêm quẻ thành công.");
    }

    public async Task<ServiceResult<QueResponseDto>> SuaQueAsync(
        int maQue,
        QueCreateUpdateDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.Ques.FindAsync([maQue], cancellationToken);
        if (entity is null)
        {
            return ServiceResult<QueResponseDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy quẻ.");
        }

        var validationError = ValidateQueDto(dto, out var tenQue, out var loaiQue, out var noiDung, out var loiGiaiNghia);
        if (validationError is not null)
        {
            return ServiceResult<QueResponseDto>.Fail(StatusCodes.Status400BadRequest, validationError);
        }

        var duplicate = await context.Ques
            .AsNoTracking()
            .AnyAsync(
                q => q.MaQue != maQue &&
                     (q.SoQue == dto.SoQue || q.TenQue.ToLower() == tenQue.ToLower()),
                cancellationToken);

        if (duplicate)
        {
            return ServiceResult<QueResponseDto>.Fail(
                StatusCodes.Status409Conflict,
                "Số quẻ hoặc tên quẻ bị trùng với quẻ khác.");
        }

        entity.SoQue = dto.SoQue;
        entity.TenQue = tenQue;
        entity.LoaiQue = loaiQue;
        entity.NoiDung = noiDung;
        entity.LoiGiaiNghia = loiGiaiNghia;
        entity.TrangThai = dto.TrangThai;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppHelpers.IsUniqueConstraintViolation(ex))
        {
            return ServiceResult<QueResponseDto>.Fail(
                StatusCodes.Status409Conflict,
                "Số quẻ hoặc tên quẻ bị trùng với quẻ khác.");
        }

        return ServiceResult<QueResponseDto>.Ok(MapToDto(entity), "Cập nhật quẻ thành công.");
    }

    public async Task<ServiceResult<object>> XoaQueAsync(
        int maQue,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.Ques.FindAsync([maQue], cancellationToken);
        if (entity is null)
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy quẻ.");
        }

        var daCoLichSu = await context.LichsuRutques
            .AsNoTracking()
            .AnyAsync(ls => ls.MaQue == maQue, cancellationToken);

        if (daCoLichSu)
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status409Conflict,
                "Không thể xóa quẻ đã có dữ liệu lịch sử rút quẻ. Vui lòng chuyển sang trạng thái ẩn.");
        }

        context.Ques.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<object>.Ok(
            new { message = "Xóa quẻ thành công." },
            "Xóa quẻ thành công.");
    }

    private static string? ValidateQueDto(
        QueCreateUpdateDto dto,
        out string tenQue,
        out string loaiQue,
        out string noiDung,
        out string loiGiaiNghia)
    {
        tenQue = dto.TenQue?.Trim() ?? string.Empty;
        loaiQue = dto.LoaiQue?.Trim() ?? string.Empty;
        noiDung = dto.NoiDung?.Trim() ?? string.Empty;
        loiGiaiNghia = dto.LoiGiaiNghia?.Trim() ?? string.Empty;

        if (dto.SoQue <= 0)
        {
            return "Số quẻ phải là số nguyên dương.";
        }

        if (string.IsNullOrEmpty(tenQue) || string.IsNullOrEmpty(loaiQue) ||
            string.IsNullOrEmpty(noiDung) || string.IsNullOrEmpty(loiGiaiNghia))
        {
            return "Các trường tenQue, loaiQue, noiDung, loiGiaiNghia không được để trống.";
        }

        if (tenQue.Length > 255 || loaiQue.Length > 255)
        {
            return "Các trường tenQue, loaiQue không được vượt quá 255 ký tự.";
        }

        return null;
    }

    private static QueResponseDto MapToDto(Que entity) => new()
    {
        MaQue = entity.MaQue,
        SoQue = entity.SoQue,
        TenQue = entity.TenQue,
        LoaiQue = entity.LoaiQue,
        NoiDung = entity.NoiDung,
        LoiGiaiNghia = entity.LoiGiaiNghia,
        TrangThai = entity.TrangThai
    };
}
