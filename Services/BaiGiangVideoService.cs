using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services;

public class BaiGiangVideoService(TamChucDbContext context) : IBaiGiangVideoService
{
    private static readonly string[] AllowedFileExtensions = [".mp3", ".mp4", ".pdf"];
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public async Task<List<BaiGiangVideoItemDto>> GetDanhSachAsync(
        string? keyword,
        string? loaiNoiDung,
        CancellationToken cancellationToken = default)
    {
        var query = context.BaigiangVideos
            .AsNoTracking()
            .Where(x => x.TrangThai);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(x => x.TieuDe.Contains(kw) ||
                                    (x.TenGiangSu != null && x.TenGiangSu.Contains(kw)));
        }

        if (!string.IsNullOrWhiteSpace(loaiNoiDung))
        {
            var loai = loaiNoiDung.Trim().ToLower();
            query = query.Where(x => x.LoaiNoiDung.ToLower() == loai);
        }

        return await query
            .OrderByDescending(x => x.MaNoiDung)
            .Select(x => new BaiGiangVideoItemDto
            {
                MaNoiDung = x.MaNoiDung,
                TieuDe = x.TieuDe,
                TenGiangSu = x.TenGiangSu,
                LoaiNoiDung = x.LoaiNoiDung,
                ThoiLuong = x.ThoiLuong,
                HinhAnh = x.HinhAnh,
                LuotXem = x.LuotXem
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<BaiGiangVideoDetailDto>> GetChiTietAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default)
    {
        var baiGiang = await context.BaigiangVideos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNoiDung == maNoiDung, cancellationToken);

        if (baiGiang is null || !baiGiang.TrangThai)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Bài giảng hoặc video không còn khả dụng");
        }

        if (string.IsNullOrWhiteSpace(baiGiang.DuongDanTep))
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status422UnprocessableEntity,
                "Không thể phát nội dung vào thời điểm này, vui lòng thử lại sau");
        }

        // Tăng lượt xem atomic trên DB để tránh mất lượt khi truy cập đồng thời
        await context.BaigiangVideos
            .Where(x => x.MaNoiDung == maNoiDung && x.TrangThai)
            .ExecuteUpdateAsync(
                s => s.SetProperty(b => b.LuotXem, b => b.LuotXem + 1),
                cancellationToken);

        var updatedLuotXem = await context.BaigiangVideos
            .AsNoTracking()
            .Where(x => x.MaNoiDung == maNoiDung)
            .Select(x => x.LuotXem)
            .FirstOrDefaultAsync(cancellationToken);

        baiGiang.LuotXem = updatedLuotXem;

        return ServiceResult<BaiGiangVideoDetailDto>.Ok(MapDetail(baiGiang));
    }

    public async Task<ServiceResult<LichSuXemResponseDto>> LuuLichSuXemAsync(
        int maNguoiDung,
        CreateLichSuXemRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!request.MaNoiDung.HasValue || request.MaNoiDung.Value <= 0)
        {
            return ServiceResult<LichSuXemResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Thiếu maNoiDung hoặc mã nội dung không hợp lệ");
        }

        if (string.IsNullOrWhiteSpace(request.ThoiGianXem) ||
            !TimeOnly.TryParseExact(
                request.ThoiGianXem.Trim(),
                "HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var thoiGian))
        {
            return ServiceResult<LichSuXemResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Sai định dạng thoiGianXem (định dạng chuẩn: HH:mm:ss)");
        }

        var noiDungTonTai = await context.BaigiangVideos
            .AsNoTracking()
            .AnyAsync(x => x.MaNoiDung == request.MaNoiDung.Value && x.TrangThai, cancellationToken);

        if (!noiDungTonTai)
        {
            return ServiceResult<LichSuXemResponseDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy maNoiDung tương ứng trong CSDL");
        }

        var nguoiDungTonTai = await context.NguoiDungs
            .AsNoTracking()
            .AnyAsync(x => x.MaNguoiDung == maNguoiDung, cancellationToken);

        if (!nguoiDungTonTai)
        {
            return ServiceResult<LichSuXemResponseDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy maNguoiDung tương ứng trong CSDL");
        }

        var entity = new Lichsuxem
        {
            MaNguoiDung = maNguoiDung,
            MaNoiDung = request.MaNoiDung.Value,
            ThoiGianXem = thoiGian
        };

        context.Lichsuxems.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<LichSuXemResponseDto>.Created(new LichSuXemResponseDto
        {
            MaLichSuXem = entity.MaLichSuXem,
            MaNguoiDung = entity.MaNguoiDung,
            MaNoiDung = entity.MaNoiDung,
            ThoiGianXem = entity.ThoiGianXem.ToString("HH:mm:ss", CultureInfo.InvariantCulture)
        }, "Ghi nhận lịch sử xem thành công");
    }

    public async Task<ServiceResult<BaiGiangVideoListResponseDto>> AdminGetAllAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var query = context.BaigiangVideos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(x =>
                x.TieuDe.Contains(kw) ||
                (x.TenGiangSu != null && x.TenGiangSu.Contains(kw)));
        }

        var items = await query
            .OrderByDescending(x => x.MaNoiDung)
            .Select(x => new BaiGiangVideoDetailDto
            {
                MaNoiDung = x.MaNoiDung,
                MaNguoiDang = x.MaNguoiDang,
                TieuDe = x.TieuDe,
                TenGiangSu = x.TenGiangSu,
                LoaiNoiDung = x.LoaiNoiDung,
                ThoiLuong = x.ThoiLuong,
                HinhAnh = x.HinhAnh,
                DuongDanTep = x.DuongDanTep,
                NoiDungVanBan = x.NoiDungVanBan,
                LuotXem = x.LuotXem,
                TrangThai = x.TrangThai
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<BaiGiangVideoListResponseDto>.Ok(new BaiGiangVideoListResponseDto
        {
            Message = !string.IsNullOrWhiteSpace(keyword) && items.Count == 0
                ? "Không tìm thấy bài giảng/kinh Phật phù hợp"
                : null,
            TongSo = items.Count,
            Data = items
        });
    }

    public async Task<ServiceResult<BaiGiangVideoDetailDto>> AdminGetByIdAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default)
    {
        var item = await context.BaigiangVideos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNoiDung == maNoiDung, cancellationToken);

        if (item is null)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bài giảng/kinh Phật");
        }

        return ServiceResult<BaiGiangVideoDetailDto>.Ok(MapDetail(item));
    }

    public async Task<ServiceResult<BaiGiangVideoDetailDto>> AdminCreateAsync(
        int maNguoiDang,
        BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateAdminRequest(request, out var tieuDe, out var tenGiangSu, out var loaiNoiDung, out var hinhAnh, out var duongDanTep);
        if (validationError is not null)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp tải lên",
                validationError);
        }

        var isDuplicate = await context.BaigiangVideos
            .AsNoTracking()
            .AnyAsync(
                x => x.LoaiNoiDung.ToLower() == loaiNoiDung.ToLower()
                    && x.TieuDe.ToLower() == tieuDe.ToLower(),
                cancellationToken);

        if (isDuplicate)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status409Conflict,
                "Tiêu đề bài giảng/kinh Phật đã tồn tại trong cùng loại nội dung");
        }

        var nguoiDangExists = await context.NguoiDungs
            .AsNoTracking()
            .AnyAsync(x => x.MaNguoiDung == maNguoiDang, cancellationToken);

        if (!nguoiDangExists)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy tài khoản người đăng");
        }

        var entity = new BaigiangVideo
        {
            MaNguoiDang = maNguoiDang,
            TieuDe = tieuDe,
            TenGiangSu = tenGiangSu,
            LoaiNoiDung = loaiNoiDung,
            ThoiLuong = request.ThoiLuong,
            HinhAnh = hinhAnh,
            DuongDanTep = duongDanTep,
            NoiDungVanBan = request.NoiDungVanBan,
            LuotXem = 0,
            TrangThai = request.TrangThai
        };

        context.BaigiangVideos.Add(entity);
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<BaiGiangVideoDetailDto>.Created(
            MapDetail(entity),
            "Thêm bài giảng/kinh Phật thành công");
    }

    public async Task<ServiceResult<BaiGiangVideoDetailDto>> AdminUpdateAsync(
        int maNoiDung,
        BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.BaigiangVideos.FindAsync([maNoiDung], cancellationToken);
        if (entity is null)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bài giảng/kinh Phật");
        }

        var validationError = ValidateAdminRequest(request, out var tieuDe, out var tenGiangSu, out var loaiNoiDung, out var hinhAnh, out var duongDanTep);
        if (validationError is not null)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp tải lên",
                validationError);
        }

        var isDuplicate = await context.BaigiangVideos
            .AsNoTracking()
            .AnyAsync(
                x => x.MaNoiDung != maNoiDung
                    && x.LoaiNoiDung.ToLower() == loaiNoiDung.ToLower()
                    && x.TieuDe.ToLower() == tieuDe.ToLower(),
                cancellationToken);

        if (isDuplicate)
        {
            return ServiceResult<BaiGiangVideoDetailDto>.Fail(
                StatusCodes.Status409Conflict,
                "Tiêu đề bài giảng/kinh Phật đã tồn tại trong cùng loại nội dung");
        }

        entity.TieuDe = tieuDe;
        entity.TenGiangSu = tenGiangSu;
        entity.LoaiNoiDung = loaiNoiDung;
        entity.ThoiLuong = request.ThoiLuong;
        entity.HinhAnh = hinhAnh;
        entity.DuongDanTep = duongDanTep;
        entity.NoiDungVanBan = request.NoiDungVanBan;
        entity.TrangThai = request.TrangThai;

        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<BaiGiangVideoDetailDto>.Ok(
            MapDetail(entity),
            "Cập nhật bài giảng/kinh Phật thành công");
    }

    public async Task<ServiceResult<object>> AdminSoftDeleteAsync(
        int maNoiDung,
        CancellationToken cancellationToken = default)
    {
        var entity = await context.BaigiangVideos.FindAsync([maNoiDung], cancellationToken);
        if (entity is null)
        {
            return ServiceResult<object>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bài giảng/kinh Phật");
        }

        // Xóa mềm (ẩn) để giữ toàn vẹn lịch sử xem của người dùng
        entity.TrangThai = false;
        await context.SaveChangesAsync(cancellationToken);

        return ServiceResult<object>.Ok(
            new { message = "Đã ẩn bài giảng/kinh Phật thành công (lịch sử xem vẫn được bảo toàn)" },
            "Đã ẩn bài giảng/kinh Phật thành công (lịch sử xem vẫn được bảo toàn)");
    }

    private static string? ValidateAdminRequest(
        BaiGiangVideoCreateUpdateRequest request,
        out string tieuDe,
        out string tenGiangSu,
        out string loaiNoiDung,
        out string? hinhAnh,
        out string? duongDanTep)
    {
        tieuDe = request.TieuDe?.Trim() ?? string.Empty;
        tenGiangSu = request.TenGiangSu?.Trim() ?? string.Empty;
        loaiNoiDung = request.LoaiNoiDung?.Trim() ?? string.Empty;
        hinhAnh = string.IsNullOrWhiteSpace(request.HinhAnh) ? null : request.HinhAnh.Trim();
        duongDanTep = string.IsNullOrWhiteSpace(request.DuongDanTep) ? null : request.DuongDanTep.Trim();

        if (string.IsNullOrEmpty(tieuDe) || string.IsNullOrEmpty(tenGiangSu) || string.IsNullOrEmpty(loaiNoiDung))
        {
            return "Các trường tieuDe, tenGiangSu, loaiNoiDung không được để trống.";
        }

        if (tieuDe.Length > 255 || tenGiangSu.Length > 255 || loaiNoiDung.Length > 255)
        {
            return "Các trường tieuDe, tenGiangSu, loaiNoiDung không được vượt quá 255 ký tự.";
        }

        if (request.ThoiLuong.HasValue && request.ThoiLuong.Value < 0)
        {
            return "Thời lượng phải là số nguyên không âm.";
        }

        if (duongDanTep is not null && !IsSafeMediaReference(duongDanTep, AllowedFileExtensions))
        {
            return "duongDanTep phải là URL http/https hoặc đường dẫn nội bộ hợp lệ với phần mở rộng .mp3, .mp4 hoặc .pdf.";
        }

        if (hinhAnh is not null && !IsSafeMediaReference(hinhAnh, AllowedImageExtensions))
        {
            return "hinhAnh phải là URL http/https hoặc đường dẫn nội bộ hợp lệ với phần mở rộng .jpg, .jpeg, .png hoặc .webp.";
        }

        return null;
    }

    private static bool IsSafeMediaReference(string value, string[] allowedExtensions)
    {
        if (value.Length > 255)
        {
            return false;
        }

        string pathToInspect;
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            if (uri.Scheme is not ("http" or "https"))
            {
                return false;
            }
            pathToInspect = uri.AbsolutePath;
        }
        else
        {
            // Chấp nhận đường dẫn tương đối nội bộ an toàn (bắt đầu bằng '/' đơn, không có '..' hoặc '\')
            if (!value.StartsWith('/') || value.StartsWith("//") || value.Contains('\\') || value.Contains(".."))
            {
                return false;
            }
            var cutIdx = value.IndexOfAny(['?', '#']);
            pathToInspect = cutIdx >= 0 ? value[..cutIdx] : value;
        }

        var ext = Path.GetExtension(pathToInspect).ToLowerInvariant();
        return allowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase);
    }

    private static BaiGiangVideoDetailDto MapDetail(BaigiangVideo entity) => new()
    {
        MaNoiDung = entity.MaNoiDung,
        MaNguoiDang = entity.MaNguoiDang,
        TieuDe = entity.TieuDe,
        TenGiangSu = entity.TenGiangSu,
        LoaiNoiDung = entity.LoaiNoiDung,
        ThoiLuong = entity.ThoiLuong,
        HinhAnh = entity.HinhAnh,
        DuongDanTep = entity.DuongDanTep,
        NoiDungVanBan = entity.NoiDungVanBan,
        LuotXem = entity.LuotXem,
        TrangThai = entity.TrangThai
    };
}
