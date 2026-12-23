using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Route("api")]
[Produces("application/json")]
public class QueController(
    IQueService queService,
    ILogger<QueController> logger) : ControllerBase
{
    // POST /api/que/rut-que
    [HttpPost("que/rut-que")]
    [Authorize]
    public async Task<IActionResult> RutQue(
        [FromBody] RutQueRequestDto? request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var result = await queService.RutQueAsync(maNguoiDung, request ?? new RutQueRequestDto(), cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi rút quẻ cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/que/lich-su
    [HttpGet("que/lich-su")]
    [Authorize]
    public async Task<IActionResult> LayLichSu(CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var data = await queService.LayLichSuRutQueAsync(maNguoiDung, cancellationToken);
            return Ok(new { total = data.Count, data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy lịch sử rút quẻ cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/admin/que
    [HttpGet("admin/que")]
    [Authorize(Roles = "QuanTri,Admin")]
    public async Task<IActionResult> LayDanhSachQue(
        [FromQuery] string? keyword,
        [FromQuery] string? loaiQue,
        [FromQuery] bool? trangThai,
        CancellationToken cancellationToken)
    {
        try
        {
            var data = await queService.LayDanhSachQueAsync(keyword, loaiQue, trangThai, cancellationToken);
            return Ok(new { total = data.Count, data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy danh sách quẻ (Admin)");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // POST /api/admin/que
    [HttpPost("admin/que")]
    [Authorize(Roles = "QuanTri,Admin")]
    public async Task<IActionResult> ThemQue(
        [FromBody] QueCreateUpdateDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await queService.ThemQueAsync(dto, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return StatusCode(StatusCodes.Status201Created, new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi thêm quẻ");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // PUT /api/admin/que/{maQue}
    [HttpPut("admin/que/{maQue:int}")]
    [Authorize(Roles = "QuanTri,Admin")]
    public async Task<IActionResult> SuaQue(
        int maQue,
        [FromBody] QueCreateUpdateDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await queService.SuaQueAsync(maQue, dto, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi cập nhật quẻ {MaQue}", maQue);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // DELETE /api/admin/que/{maQue}
    [HttpDelete("admin/que/{maQue:int}")]
    [Authorize(Roles = "QuanTri,Admin")]
    public async Task<IActionResult> XoaQue(int maQue, CancellationToken cancellationToken)
    {
        try
        {
            var result = await queService.XoaQueAsync(maQue, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi xóa quẻ {MaQue}", maQue);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
