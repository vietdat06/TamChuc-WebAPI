using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Route("api/admin/baigiang-video")]
[Authorize(Roles = "QuanTri,Admin")]
[Produces("application/json")]
public class AdminBaiGiangVideoController(
    IBaiGiangVideoService service,
    ILogger<AdminBaiGiangVideoController> logger) : ControllerBase
{
    // GET: api/admin/baigiang-video?keyword={keyword}
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? keyword, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.AdminGetAllAsync(keyword, cancellationToken);
            return Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi truy vấn danh sách bài giảng/video (Admin)");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET: api/admin/baigiang-video/{maNoiDung}
    [HttpGet("{maNoiDung:int}")]
    public async Task<IActionResult> GetById(int maNoiDung, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.AdminGetByIdAsync(maNoiDung, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi xem chi tiết bài giảng/video {MaNoiDung}", maNoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // POST: api/admin/baigiang-video
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDang))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var result = await service.AdminCreateAsync(maNguoiDang, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToErrorResult(result);
            }

            return CreatedAtAction(
                nameof(GetById),
                new { maNoiDung = result.Data!.MaNoiDung },
                new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi thêm bài giảng/video");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // PUT: api/admin/baigiang-video/{maNoiDung}
    [HttpPut("{maNoiDung:int}")]
    public async Task<IActionResult> Update(
        int maNoiDung,
        [FromBody] BaiGiangVideoCreateUpdateRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.AdminUpdateAsync(maNoiDung, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToErrorResult(result);
            }

            return Ok(new { message = result.Message, data = result.Data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi cập nhật bài giảng/video {MaNoiDung}", maNoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // DELETE: api/admin/baigiang-video/{maNoiDung} (xóa mềm để bảo toàn lịch sử xem)
    [HttpDelete("{maNoiDung:int}")]
    public async Task<IActionResult> Delete(int maNoiDung, CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.AdminSoftDeleteAsync(maNoiDung, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi ẩn bài giảng/video {MaNoiDung}", maNoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result) =>
        result.IsSuccess ? StatusCode(result.StatusCode, result.Data) : ToErrorResult(result);

    private IActionResult ToErrorResult<T>(ServiceResult<T> result) =>
        string.IsNullOrWhiteSpace(result.ChiTiet)
            ? StatusCode(result.StatusCode, new { message = result.Message })
            : StatusCode(result.StatusCode, new { message = result.Message, chiTiet = result.ChiTiet });
}
