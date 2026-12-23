using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers;

/// <summary>
/// Use Case 2: Gõ mõ và đếm tràng hạt.
/// </summary>
[ApiController]
[Produces("application/json")]
public class TuTapController(ITuTapService tuTapService, ILogger<TuTapController> logger) : ControllerBase
{
    private const string DbErrorMessage = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau";
    private const string UnauthorizedMessage = "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn, không hợp lệ";

    /// <summary>Lấy thống kê và lịch sử tu tập của người dùng (Bảng 3.2).</summary>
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
        if (!TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = UnauthorizedMessage });
        }

        try
        {
            var result = await tuTapService.GetThongKeAsync(maNguoiDung, loaiHinh, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lấy thống kê tu tập cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    /// <summary>Lấy số lượng người dùng đang cùng thực hành theo thời gian thực (Bảng 3.3).</summary>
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

    /// <summary>Cập nhật trạng thái tham gia, chuyển đổi hoặc rời phiên thực hành (Bảng 3.4).</summary>
    [HttpPost("/api/tu-tap/dang-thuc-hanh")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(CapNhatTrangThaiThucHanhResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult CapNhatTrangThai([FromBody] CapNhatTrangThaiThucHanhRequestDto? request)
    {
        if (!TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = UnauthorizedMessage });
        }

        var result = tuTapService.CapNhatTrangThaiThucHanh(maNguoiDung, request);
        return ToActionResult(result);
    }

    /// <summary>Lưu kết quả phiên tu tập và xét cộng điểm công đức (Bảng 3.5).</summary>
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
        if (!TryGetMaNguoiDung(out var maNguoiDung))
        {
            return Unauthorized(new { message = UnauthorizedMessage });
        }

        try
        {
            var result = await tuTapService.LuuPhienTuTapAsync(maNguoiDung, request, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi lưu phiên tu tập cho người dùng {MaNguoiDung}", maNguoiDung);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    private bool TryGetMaNguoiDung(out int maNguoiDung)
    {
        var rawId = User.FindFirstValue("maNguoiDung")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return int.TryParse(rawId, out maNguoiDung) && maNguoiDung > 0;
    }

    private IActionResult ToActionResult<T>(TuTapServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return StatusCode(result.StatusCode, result.Data);
        }

        return string.IsNullOrWhiteSpace(result.ChiTiet)
            ? StatusCode(result.StatusCode, new { message = result.Message })
            : StatusCode(result.StatusCode, new { message = result.Message, chiTiet = result.ChiTiet });
    }

    private static bool IsDatabaseError(Exception ex)
    {
        var current = ex;
        while (current is not null)
        {
            if (current is SqlException or TimeoutException)
            {
                return true;
            }
            current = current.InnerException;
        }
        return false;
    }
}
