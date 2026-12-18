using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.Entities;

namespace TChuc.Controllers;

public class DangHuongRequest
{
    public int MaNguoiDung { get; set; }
    public string KhuVucTho { get; set; } = string.Empty;
    public string LoaiHuong { get; set; } = string.Empty;
    public string? LoiKhanNguyen { get; set; }
    public DateOnly? ThoiGianDang { get; set; }
}

[ApiController]
[Route("api/dang-huong")]
public class DangHuongController : ControllerBase
{
    private readonly TamChucDbContext _context;

    public DangHuongController(TamChucDbContext context)
    {
        _context = context;
    }

    // POST: api/dang-huong
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] DangHuongRequest request)
    {
        try
        {
            if (request == null
                || request.MaNguoiDung <= 0
                || string.IsNullOrWhiteSpace(request.KhuVucTho)
                || string.IsNullOrWhiteSpace(request.LoaiHuong))
            {
                return BadRequest(new { message = "Vui lòng chọn đủ thông tin" });
            }

            var nguoiDungExists = await _context.NguoiDungs
                .AnyAsync(x => x.MaNguoiDung == request.MaNguoiDung);

            if (!nguoiDungExists)
            {
                return NotFound(new { message = "Không tìm thấy người dùng tương ứng." });
            }

            var entity = new LichsuDanghuong
            {
                MaNguoiDung = request.MaNguoiDung,
                KhuVucTho = request.KhuVucTho.Trim(),
                LoaiHuong = request.LoaiHuong.Trim(),
                LoiKhanNguyen = request.LoiKhanNguyen?.Trim(),
                ThoiGianDang = request.ThoiGianDang ?? DateOnly.FromDateTime(DateTime.Now)
            };

            _context.LichsuDanghuongs.Add(entity);
            await _context.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                message = "Dâng hương thành công",
                data = new
                {
                    entity.MaDangHuong,
                    entity.MaNguoiDung,
                    entity.KhuVucTho,
                    entity.LoaiHuong,
                    entity.LoiKhanNguyen,
                    entity.ThoiGianDang
                }
            });
        }
        catch (Exception)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
        }
    }
}