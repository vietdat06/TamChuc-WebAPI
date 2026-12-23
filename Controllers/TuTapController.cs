using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

/// <summary>
/// Use Case 2: Gõ mõ và đếm tràng hạt.
/// </summary>
[ApiController]
[Produces("application/json")]
public class TuTapController(
    ITuTapService tuTapService,
    ILogger<TuTapController> logger) : ControllerBase
{
    [HttpGet("/api/lich-su-tu-tap/thong-ke")]
    [Authorize]
    [ProducesResponseType(typeof(ThongKeTuTapResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetThongKe(
        [FromQuery] string? loaiHinh,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var result = await tuTapService.GetThongKeAsync(maNguoiDung, loaiHinh, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy thống kê tu tập cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    [HttpGet("/api/tu-tap/dang-thuc-hanh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(DangThucHanhResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult GetDangThucHanh([FromQuery] string? loaiHinh)
    {
        var result = tuTapService.GetDangThucHanh(loaiHinh);
        return ToActionResult(result);
    }

    [HttpPost("/api/tu-tap/dang-thuc-hanh")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(CapNhatTrangThaiThucHanhResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult CapNhatTrangThai([FromBody] CapNhatTrangThaiThucHanhRequestDto? request)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        var result = tuTapService.CapNhatTrangThaiThucHanh(maNguoiDung, request);
        return ToActionResult(result);
    }

    [HttpPost("/api/lich-su-tu-tap")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(LuuLichSuTuTapResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> LuuPhienTuTap(
        [FromBody] LuuLichSuTuTapRequestDto? request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var result = await tuTapService.LuuPhienTuTapAsync(maNguoiDung, request, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lưu phiên tu tập cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return StatusCode(result.StatusCode, result.Data);
        }

        return string.IsNullOrWhiteSpace(result.ChiTiet)
            ? StatusCode(result.StatusCode, new { message = result.Message })
            : StatusCode(result.StatusCode, new { message = result.Message, chiTiet = result.ChiTiet });
    }
}
