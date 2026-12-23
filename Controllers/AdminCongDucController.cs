using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "QuanTri,Admin")]
[Produces("application/json")]
public class AdminCongDucController(
    IAdminCongDucService service,
    ILogger<AdminCongDucController> logger) : ControllerBase
{
    // GET /api/admin/lich-su-cong-duc?keyword={keyword}&tuNgay=yyyy-MM-dd&denNgay=yyyy-MM-dd
    [HttpGet("lich-su-cong-duc")]
    public async Task<IActionResult> GetLichSuCongDuc(
        [FromQuery] string? keyword,
        [FromQuery] string? tuNgay,
        [FromQuery] string? denNgay,
        CancellationToken cancellationToken)
    {
        DateOnly? parsedTuNgay = null;
        DateOnly? parsedDenNgay = null;

        if (!string.IsNullOrWhiteSpace(tuNgay))
        {
            if (!DateOnly.TryParseExact(tuNgay.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d1))
            {
                return BadRequest(new { message = "Sai định dạng ngày truyền vào (tuNgay phải theo dạng yyyy-MM-dd)" });
            }
            parsedTuNgay = d1;
        }

        if (!string.IsNullOrWhiteSpace(denNgay))
        {
            if (!DateOnly.TryParseExact(denNgay.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d2))
            {
                return BadRequest(new { message = "Sai định dạng ngày truyền vào (denNgay phải theo dạng yyyy-MM-dd)" });
            }
            parsedDenNgay = d2;
        }

        try
        {
            var result = await service.GetLichSuCongDucAsync(keyword, parsedTuNgay, parsedDenNgay, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi truy vấn lịch sử công đức (Admin)");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/admin/quy-tac-cong-duc
    [HttpGet("quy-tac-cong-duc")]
    public async Task<IActionResult> GetDanhSachQuyTac(CancellationToken cancellationToken)
    {
        try
        {
            var data = await service.GetDanhSachQuyTacAsync(cancellationToken);
            return Ok(data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy danh sách quy tắc công đức");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // PUT /api/admin/quy-tac-cong-duc/{maQuyTac}
    [HttpPut("quy-tac-cong-duc/{maQuyTac:int}")]
    public async Task<IActionResult> CapNhatQuyTac(
        int maQuyTac,
        [FromBody] UpdateQuyTacCongDucRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.CapNhatQuyTacAsync(maQuyTac, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi cập nhật quy tắc công đức {MaQuyTac}", maQuyTac);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
