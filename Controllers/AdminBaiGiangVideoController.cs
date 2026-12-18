using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.Entities;

namespace TChuc.Controllers;

public class BaigiangVideoRequest
{
    public int MaNguoiDang { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string TenGiangSu { get; set; } = string.Empty;
    public string LoaiNoiDung { get; set; } = string.Empty;
    public int? ThoiLuong { get; set; }
    public string? HinhAnh { get; set; }
    public string? DuongDanTep { get; set; }
    public string? NoiDungVanBan { get; set; }
    public int LuotXem { get; set; } = 0;
    public bool TrangThai { get; set; } = true;
}

[ApiController]
[Route("api/admin/baigiang-video")]
public class AdminBaigiangVideoController : ControllerBase
{
    private readonly TamChucDbContext _context;
    private static readonly string[] AllowedFileExtensions = { ".mp3", ".mp4", ".pdf" };
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    public AdminBaigiangVideoController(TamChucDbContext context)
    {
        _context = context;
    }

    // GET: api/admin/baigiang-video?keyword={keyword}
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? keyword)
    {
        try
        {
            var query = _context.BaigiangVideos.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(x =>
                    x.TieuDe.Contains(kw) ||
                    (x.TenGiangSu != null && x.TenGiangSu.Contains(kw)));
            }

            var items = await query
                .OrderByDescending(x => x.MaNoiDung)
                .Select(x => new
                {
                    x.MaNoiDung,
                    x.MaNguoiDang,
                    x.TieuDe,
                    x.TenGiangSu,
                    x.LoaiNoiDung,
                    x.ThoiLuong,
                    x.HinhAnh,
                    x.DuongDanTep,
                    x.LuotXem,
                    x.TrangThai
                })
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(keyword) && items.Count == 0)
            {
                return Ok(new
                {
                    message = "Không tìm thấy bài giảng/kinh Phật phù hợp",
                    data = items
                });
            }

            return Ok(items);
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }

    // GET: api/admin/baigiang-video/{maNoiDung}
    [HttpGet("{maNoiDung:int}")]
    public async Task<IActionResult> GetById(int maNoiDung)
    {
        try
        {
            var item = await _context.BaigiangVideos
                .AsNoTracking()
                .Where(x => x.MaNoiDung == maNoiDung)
                .Select(x => new
                {
                    x.MaNoiDung,
                    x.MaNguoiDang,
                    x.TieuDe,
                    x.TenGiangSu,
                    x.LoaiNoiDung,
                    x.ThoiLuong,
                    x.HinhAnh,
                    x.DuongDanTep,
                    x.NoiDungVanBan,
                    x.LuotXem,
                    x.TrangThai
                })
                .FirstOrDefaultAsync();

            if (item == null)
            {
                return NotFound(new { message = "Không tìm thấy bài giảng/kinh Phật" });
            }

            return Ok(item);
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }

    // POST: api/admin/baigiang-video
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BaigiangVideoRequest request)
    {
        try
        {
            if (!IsValidRequest(request))
            {
                return BadRequest(new
                {
                    message = "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp tải lên"
                });
            }

            var isDuplicate = await _context.BaigiangVideos.AnyAsync(x =>
                x.LoaiNoiDung == request.LoaiNoiDung.Trim() &&
                x.TieuDe == request.TieuDe.Trim());

            if (isDuplicate)
            {
                return BadRequest(new
                {
                    message = "Tiêu đề bài giảng/kinh Phật đã tồn tại trong cùng loại nội dung"
                });
            }

            var nguoiDangExists = await _context.NguoiDungs
                .AnyAsync(x => x.MaNguoiDung == request.MaNguoiDang);

            if (!nguoiDangExists)
            {
                return NotFound(new { message = "Không tìm thấy tài khoản người đăng" });
            }

            var entity = new BaigiangVideo
            {
                MaNguoiDang = request.MaNguoiDang,
                TieuDe = request.TieuDe.Trim(),
                TenGiangSu = request.TenGiangSu.Trim(),
                LoaiNoiDung = request.LoaiNoiDung.Trim(),
                ThoiLuong = request.ThoiLuong,
                HinhAnh = request.HinhAnh?.Trim(),
                DuongDanTep = request.DuongDanTep?.Trim(),
                NoiDungVanBan = request.NoiDungVanBan,
                LuotXem = request.LuotXem,
                TrangThai = request.TrangThai
            };

            _context.BaigiangVideos.Add(entity);
            await _context.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                message = "Thêm bài giảng/kinh Phật thành công",
                data = new
                {
                    entity.MaNoiDung,
                    entity.MaNguoiDang,
                    entity.TieuDe,
                    entity.TenGiangSu,
                    entity.LoaiNoiDung,
                    entity.ThoiLuong,
                    entity.HinhAnh,
                    entity.DuongDanTep,
                    entity.NoiDungVanBan,
                    entity.LuotXem,
                    entity.TrangThai
                }
            });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }

    // PUT: api/admin/baigiang-video/{maNoiDung}
    [HttpPut("{maNoiDung:int}")]
    public async Task<IActionResult> Update(int maNoiDung, [FromBody] BaigiangVideoRequest request)
    {
        try
        {
            var entity = await _context.BaigiangVideos.FindAsync(maNoiDung);
            if (entity == null)
            {
                return NotFound(new { message = "Không tìm thấy bài giảng/kinh Phật" });
            }

            if (!IsValidRequest(request))
            {
                return BadRequest(new
                {
                    message = "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp tải lên"
                });
            }

            var isDuplicate = await _context.BaigiangVideos.AnyAsync(x =>
                x.MaNoiDung != maNoiDung &&
                x.LoaiNoiDung == request.LoaiNoiDung.Trim() &&
                x.TieuDe == request.TieuDe.Trim());

            if (isDuplicate)
            {
                return BadRequest(new
                {
                    message = "Tiêu đề bài giảng/kinh Phật đã tồn tại trong cùng loại nội dung"
                });
            }

            entity.TieuDe = request.TieuDe.Trim();
            entity.TenGiangSu = request.TenGiangSu.Trim();
            entity.LoaiNoiDung = request.LoaiNoiDung.Trim();
            entity.ThoiLuong = request.ThoiLuong;
            entity.HinhAnh = request.HinhAnh?.Trim();
            entity.DuongDanTep = request.DuongDanTep?.Trim();
            entity.NoiDungVanBan = request.NoiDungVanBan;
            entity.LuotXem = request.LuotXem;
            entity.TrangThai = request.TrangThai;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Cập nhật bài giảng/kinh Phật thành công",
                data = new
                {
                    entity.MaNoiDung,
                    entity.MaNguoiDang,
                    entity.TieuDe,
                    entity.TenGiangSu,
                    entity.LoaiNoiDung,
                    entity.ThoiLuong,
                    entity.HinhAnh,
                    entity.DuongDanTep,
                    entity.NoiDungVanBan,
                    entity.LuotXem,
                    entity.TrangThai
                }
            });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }

    // DELETE: api/admin/baigiang-video/{maNoiDung}
    [HttpDelete("{maNoiDung:int}")]
    public async Task<IActionResult> Delete(int maNoiDung)
    {
        try
        {
            var entity = await _context.BaigiangVideos
                .Include(x => x.Lichsuxems)
                .FirstOrDefaultAsync(x => x.MaNoiDung == maNoiDung);

            if (entity == null)
            {
                return NotFound(new { message = "Không tìm thấy bài giảng/kinh Phật" });
            }

            if (entity.Lichsuxems.Count > 0)
            {
                _context.Lichsuxems.RemoveRange(entity.Lichsuxems);
            }

            _context.BaigiangVideos.Remove(entity);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Xóa bài giảng/kinh Phật thành công" });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }

    private static bool IsValidRequest(BaigiangVideoRequest? request)
    {
        if (request == null) return false;
        if (string.IsNullOrWhiteSpace(request.TieuDe)
            || string.IsNullOrWhiteSpace(request.TenGiangSu)
            || string.IsNullOrWhiteSpace(request.LoaiNoiDung))
        {
            return false;
        }

        if (request.ThoiLuong.HasValue && request.ThoiLuong.Value < 0) return false;
        if (request.LuotXem < 0) return false;

        if (!string.IsNullOrWhiteSpace(request.DuongDanTep))
        {
            var ext = Path.GetExtension(request.DuongDanTep).ToLowerInvariant();
            if (!AllowedFileExtensions.Contains(ext)) return false;
        }

        if (!string.IsNullOrWhiteSpace(request.HinhAnh))
        {
            var imgExt = Path.GetExtension(request.HinhAnh).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(imgExt)) return false;
        }

        return true;
    }
}