using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Route("api/dang-huong")]
[Authorize]
[Produces("application/json")]
public class DangHuongController(
    IDangHuongService service,
    ILogger<DangHuongController> logger) : ControllerBase
{
    // POST: api/dang-huong
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] DangHuongRequestDto? request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        if (request is null)
        {
            return BadRequest(new { message = "Vui lòng chọn đủ thông tin" });
        }

        try
        {
            var result = await service.CreateAsync(maNguoiDung, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return StatusCode(StatusCodes.Status201Created, new
            {
                message = result.Message,
                data = result.Data
            });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lưu lịch sử dâng hương cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
