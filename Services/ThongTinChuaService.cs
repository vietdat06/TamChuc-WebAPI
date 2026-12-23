using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services;

public class ThongTinChuaService : IThongTinChuaService
{
    private const string MsgNotFoundByFilter = "Không tìm thấy thông tin chùa Tam Chúc phù hợp";
    private const string MsgInvalidData = "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh";
    private const string MsgCreateSuccess = "Thêm thông tin chùa Tam Chúc thành công";
    private const string MsgUpdateSuccess = "Cập nhật thông tin chùa Tam Chúc thành công";
    private const string MsgDeleteSuccess = "Xóa thông tin chùa Tam Chúc thành công";

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/jpg", "image/png", "image/webp"];
    private static readonly TimeZoneInfo VietnamZone = ResolveVietnamTimeZone();

    private readonly TamChucDbContext _db;
    private readonly ILogger<ThongTinChuaService> _logger;
    private readonly long _maxImageSizeBytes;
    private readonly string _uploadFolderRelative;
    private readonly string _uploadRootAbsolute;

    public ThongTinChuaService(
        TamChucDbContext db,
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<ThongTinChuaService> logger)
    {
        _db = db;
        _logger = logger;
        _maxImageSizeBytes = configuration.GetValue<long>("FileUpload:MaxImageSizeBytes", 5 * 1024 * 1024);

        var configuredFolder = configuration.GetValue<string>("FileUpload:UploadFolder") ?? "uploads/thong-tin-chua";
        _uploadFolderRelative = configuredFolder.Trim().Trim('/', '\\').Replace('\\', '/');

        var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : environment.WebRootPath;

        _uploadRootAbsolute = Path.GetFullPath(
            Path.Combine(webRoot, _uploadFolderRelative.Replace('/', Path.DirectorySeparatorChar)));
    }

    public async Task<ThongTinChuaServiceResult<ThongTinChuaListResponseDto>> GetListAsync(
        string? keyword,
        string? danhMuc,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Thongtinchuas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmedKeyword = keyword.Trim();
            query = query.Where(x => x.TieuDe.Contains(trimmedKeyword) || x.NoiDung.Contains(trimmedKeyword));
        }

        if (!string.IsNullOrWhiteSpace(danhMuc))
        {
            var trimmedDanhMuc = danhMuc.Trim();
            query = query.Where(x => x.DanhMuc == trimmedDanhMuc);
        }

        var items = await query
            .OrderByDescending(x => x.NgayCapNhat)
            .ThenByDescending(x => x.MaThongTin)
            .Select(x => new ThongTinChuaDto
            {
                MaThongTin = x.MaThongTin,
                MaNguoiTao = x.MaNguoiTao,
                TieuDe = x.TieuDe,
                DanhMuc = x.DanhMuc,
                NoiDung = x.NoiDung,
                HinhAnh = x.HinhAnh,
                NgayCapNhat = x.NgayCapNhat
            })
            .ToListAsync(cancellationToken);

        return ThongTinChuaServiceResult<ThongTinChuaListResponseDto>.Ok(new ThongTinChuaListResponseDto
        {
            Message = items.Count == 0 ? MsgNotFoundByFilter : null,
            TongSo = items.Count,
            Data = items
        });
    }

    public async Task<ThongTinChuaServiceResult<ThongTinChuaDto>> GetByIdAsync(
        int maThongTin,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Thongtinchuas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaThongTin == maThongTin, cancellationToken);

        if (entity is null)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status404NotFound,
                $"Không tìm thấy thông tin chùa Tam Chúc với mã {maThongTin}.");
        }

        return ThongTinChuaServiceResult<ThongTinChuaDto>.Ok(MapToDto(entity));
    }

    public async Task<ThongTinChuaServiceResult<ThongTinChuaDto>> CreateAsync(
        int maNguoiTao,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateTextFields(request, out var tieuDe, out var danhMuc, out var noiDung);
        if (validationError is not null)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status400BadRequest,
                MsgInvalidData,
                validationError);
        }

        var isDuplicate = await _db.Thongtinchuas
            .AsNoTracking()
            .AnyAsync(
                x => x.DanhMuc.ToLower() == danhMuc.ToLower()
                    && x.TieuDe.ToLower() == tieuDe.ToLower(),
                cancellationToken);

        if (isDuplicate)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status409Conflict,
                MsgInvalidData,
                "Tiêu đề đã tồn tại trong cùng danh mục.");
        }

        string? savedImagePath = null;
        if (request.HinhAnh is not null)
        {
            var imageError = await ValidateImageAsync(request.HinhAnh, cancellationToken);
            if (imageError is not null)
            {
                return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    MsgInvalidData,
                    imageError);
            }

            savedImagePath = await SaveImageAsync(request.HinhAnh, cancellationToken);
        }

        var entity = new Thongtinchua
        {
            MaNguoiTao = maNguoiTao,
            TieuDe = tieuDe,
            DanhMuc = danhMuc,
            NoiDung = noiDung,
            HinhAnh = savedImagePath,
            NgayCapNhat = GetVietnamToday()
        };

        _db.Thongtinchuas.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            DeleteImageSafe(savedImagePath);
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status409Conflict,
                MsgInvalidData,
                "Tiêu đề đã tồn tại trong cùng danh mục.");
        }
        catch
        {
            DeleteImageSafe(savedImagePath);
            throw;
        }

        return ThongTinChuaServiceResult<ThongTinChuaDto>.Created(MapToDto(entity), MsgCreateSuccess);
    }

    public async Task<ThongTinChuaServiceResult<ThongTinChuaDto>> UpdateAsync(
        int maThongTin,
        ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Thongtinchuas
            .FirstOrDefaultAsync(x => x.MaThongTin == maThongTin, cancellationToken);

        if (entity is null)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status404NotFound,
                $"Không tìm thấy thông tin chùa Tam Chúc với mã {maThongTin}.");
        }

        var validationError = ValidateTextFields(request, out var tieuDe, out var danhMuc, out var noiDung);
        if (validationError is not null)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status400BadRequest,
                MsgInvalidData,
                validationError);
        }

        var isDuplicate = await _db.Thongtinchuas
            .AsNoTracking()
            .AnyAsync(
                x => x.MaThongTin != maThongTin
                    && x.DanhMuc.ToLower() == danhMuc.ToLower()
                    && x.TieuDe.ToLower() == tieuDe.ToLower(),
                cancellationToken);

        if (isDuplicate)
        {
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status409Conflict,
                MsgInvalidData,
                "Tiêu đề mới bị trùng với bản ghi khác trong cùng danh mục.");
        }

        var oldImagePath = entity.HinhAnh;
        string? newImagePath = null;

        if (request.HinhAnh is not null)
        {
            var imageError = await ValidateImageAsync(request.HinhAnh, cancellationToken);
            if (imageError is not null)
            {
                return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    MsgInvalidData,
                    imageError);
            }

            newImagePath = await SaveImageAsync(request.HinhAnh, cancellationToken);
            entity.HinhAnh = newImagePath;
        }

        entity.TieuDe = tieuDe;
        entity.DanhMuc = danhMuc;
        entity.NoiDung = noiDung;
        entity.NgayCapNhat = GetVietnamToday();

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            DeleteImageSafe(newImagePath);
            return ThongTinChuaServiceResult<ThongTinChuaDto>.Fail(
                StatusCodes.Status409Conflict,
                MsgInvalidData,
                "Tiêu đề mới bị trùng với bản ghi khác trong cùng danh mục.");
        }
        catch
        {
            DeleteImageSafe(newImagePath);
            throw;
        }

        if (newImagePath is not null)
        {
            DeleteImageSafe(oldImagePath);
        }

        return ThongTinChuaServiceResult<ThongTinChuaDto>.Ok(MapToDto(entity), MsgUpdateSuccess);
    }

    public async Task<ThongTinChuaServiceResult<object>> DeleteAsync(
        int maThongTin,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Thongtinchuas
            .FirstOrDefaultAsync(x => x.MaThongTin == maThongTin, cancellationToken);

        if (entity is null)
        {
            return ThongTinChuaServiceResult<object>.Fail(
                StatusCodes.Status404NotFound,
                $"Không tìm thấy thông tin chùa Tam Chúc với mã {maThongTin}.");
        }

        var imagePath = entity.HinhAnh;
        _db.Thongtinchuas.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);

        DeleteImageSafe(imagePath);

        return ThongTinChuaServiceResult<object>.Ok(new { message = MsgDeleteSuccess }, MsgDeleteSuccess);
    }

    private static string? ValidateTextFields(
        ThongTinChuaFormRequestDto request,
        out string tieuDe,
        out string danhMuc,
        out string noiDung)
    {
        tieuDe = request.TieuDe?.Trim() ?? string.Empty;
        danhMuc = request.DanhMuc?.Trim() ?? string.Empty;
        noiDung = request.NoiDung?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(tieuDe) || string.IsNullOrEmpty(danhMuc) || string.IsNullOrEmpty(noiDung))
        {
            return "Các trường tieuDe, danhMuc và noiDung không được để trống.";
        }

        if (tieuDe.Length > 255 || danhMuc.Length > 255 || noiDung.Length > 255)
        {
            return "Các trường tieuDe, danhMuc và noiDung không được vượt quá 255 ký tự.";
        }

        return null;
    }

    private async Task<string?> ValidateImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
        {
            return "Tệp hình ảnh tải lên bị rỗng.";
        }

        if (file.Length > _maxImageSizeBytes)
        {
            var maxMb = Math.Round(_maxImageSizeBytes / (1024.0 * 1024.0), 2);
            return $"Dung lượng tệp hình ảnh vượt quá giới hạn tối đa ({maxMb} MB).";
        }

        var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? string.Empty;
        if (!AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            return "Định dạng hình ảnh không được hỗ trợ. Chỉ chấp nhận: .jpg, .jpeg, .png, .webp.";
        }

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !AllowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return "Loại nội dung (Content-Type) của tệp hình ảnh không hợp lệ.";
        }

        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        var isValidSignature = ext switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };

        return isValidSignature
            ? null
            : "Nội dung tệp hình ảnh không khớp với định dạng (.jpg, .jpeg, .png, .webp).";
    }

    private async Task<string> SaveImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_uploadRootAbsolute);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var destinationPath = Path.GetFullPath(Path.Combine(_uploadRootAbsolute, fileName));

        if (!destinationPath.StartsWith(_uploadRootAbsolute + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Đường dẫn lưu tệp không hợp lệ.");
        }

        await using var targetStream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(targetStream, cancellationToken);

        return $"/{_uploadFolderRelative}/{fileName}";
    }

    private void DeleteImageSafe(string? relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl))
        {
            return;
        }

        try
        {
            var normalizedPrefix = $"/{_uploadFolderRelative}/";
            if (!relativeUrl.StartsWith(normalizedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = relativeUrl[normalizedPrefix.Length..];
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains('/') || fileName.Contains('\\'))
            {
                return;
            }

            var fullPath = Path.GetFullPath(Path.Combine(_uploadRootAbsolute, fileName));
            if (fullPath.StartsWith(_uploadRootAbsolute + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không thể xóa tệp hình ảnh: {RelativeUrl}", relativeUrl);
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);

    private static TimeZoneInfo ResolveVietnamTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        }
    }

    private static DateOnly GetVietnamToday() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamZone));

    private static ThongTinChuaDto MapToDto(Thongtinchua entity) => new()
    {
        MaThongTin = entity.MaThongTin,
        MaNguoiTao = entity.MaNguoiTao,
        TieuDe = entity.TieuDe,
        DanhMuc = entity.DanhMuc,
        NoiDung = entity.NoiDung,
        HinhAnh = entity.HinhAnh,
        NgayCapNhat = entity.NgayCapNhat
    };
}
