using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.Helpers;
using TChuc.Services;

namespace TChuc.Controllers;

[ApiController]
[Authorize]
[Route("api/cong-duc")]
[Produces("application/json")]
public class CongDucController(
    ICongDucService service,
    ILogger<CongDucController> logger) : ControllerBase
{
    // GET /api/cong-duc/thong-tin
    [HttpGet("thong-tin")]
    public async Task<IActionResult> GetThongTin(CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

        try
        {
            var result = await service.GetThongTinCongDucAsync(maNguoiDung, cancellationToken);
            if (!result.IsSuccess)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return result.Message is not null
                ? Ok(new { data = result.Data, message = result.Message })
                : Ok(result.Data);
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy thông tin công đức cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }

    // GET /api/cong-duc/lich-su?tuNgay=yyyy-MM-dd&denNgay=yyyy-MM-dd&loaiHoatDong=...
    [HttpGet("lich-su")]
    public async Task<IActionResult> GetLichSu(
        [FromQuery] string? tuNgay,
        [FromQuery] string? denNgay,
        [FromQuery] string? loaiHoatDong,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = ClaimsPrincipalExtensions.UnauthorizedMessage });
        }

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

        if (parsedTuNgay.HasValue && parsedDenNgay.HasValue && parsedTuNgay.Value > parsedDenNgay.Value)
        {
            return BadRequest(new { message = "Khoảng thời gian tìm kiếm không hợp lệ, vui lòng kiểm tra lại" });
        }

        try
        {
            var (data, message) = await service.GetLichSuCongDucAsync(
                maNguoiDung, parsedTuNgay, parsedDenNgay, loaiHoatDong, cancellationToken);

            return message is not null
                ? Ok(new { data, message })
                : Ok(new { data });
        }
        catch (Exception ex) when (AppHelpers.IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy lịch sử công đức cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = AppHelpers.DbErrorMessage });
        }
    }
}
