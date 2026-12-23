using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

/// <summary>
/// API công khai tra cứu thông tin chùa Tam Chúc (chỉ trả về các bản ghi đang hiển thị).
/// </summary>
[ApiController]
[Route("api/thong-tin-chua")]
[AllowAnonymous]
[Produces("application/json")]
public class ThongTinChuaController(
    IThongTinChuaService service,
    ILogger<ThongTinChuaController> logger) : ControllerBase
{
    // GET /api/thong-tin-chua?keyword={keyword}&danhMuc={danhMuc}
    [HttpGet]
    [ProducesResponseType(typeof(ThongTinChuaListResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? keyword,
        [FromQuery] string? danhMuc,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.GetListAsync(keyword, danhMuc, isAdmin: false, cancellationToken);
            return Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy danh sách thông tin chùa (User)");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/thong-tin-chua/{maThongTin}
    [HttpGet("{maThongTin}")]
    [ProducesResponseType(typeof(ThongTinChuaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDetail(string maThongTin, CancellationToken cancellationToken)
    {
        if (!int.TryParse(maThongTin, out var id) || id <= 0)
        {
            return BadRequest(new { message = "Tham số maThongTin phải là số nguyên dương." });
        }

        try
        {
            var result = await service.GetByIdAsync(id, isAdmin: false, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi xem chi tiết thông tin chùa {MaThongTin} (User)", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
