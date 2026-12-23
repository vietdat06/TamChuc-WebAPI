using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Produces("application/json")]
public class BaiGiangVideoController(
    IBaiGiangVideoService service,
    ILogger<BaiGiangVideoController> logger) : ControllerBase
{
    // GET /api/baigiang-video?keyword={keyword}&loaiNoiDung={loaiNoiDung}
    [HttpGet("api/baigiang-video")]
    [AllowAnonymous]
    public async Task<IActionResult> GetDanhSach(
        [FromQuery] string? keyword,
        [FromQuery] string? loaiNoiDung,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await service.GetDanhSachAsync(keyword, loaiNoiDung, cancellationToken);
            return Ok(data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy danh sách bài giảng/video");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/baigiang-video/{maNoiDung}
    [HttpGet("api/baigiang-video/{maNoiDung:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetChiTiet(int maNoiDung, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.GetChiTietAsync(maNoiDung, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy chi tiết bài giảng/video {MaNoiDung}", maNoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // POST /api/lich-su-xem
    [HttpPost("api/lich-su-xem")]
    [Authorize]
    public async Task<IActionResult> LuuLichSuXem(
        [FromBody] CreateLichSuXemRequest? request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        if (request is null)
        {
            return BadRequest(new { message = "Dữ liệu lịch sử xem không được để trống" });
        }

        try
        {
            var result = await service.LuuLichSuXemAsync(maNguoiDung, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return StatusCode(StatusCodes.Status201Created, result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lưu lịch sử xem cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
