using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers;

/// <summary>
/// Use Case 7: Quản lý thông tin chùa Tam Chúc (yêu cầu tài khoản có quyền Quản trị).
/// </summary>
[ApiController]
[Route("api/admin/thong-tin-chua")]
[Authorize(Roles = "QuanTri,Admin")]
[Produces("application/json")]
public class ThongTinChuaController(
    IThongTinChuaService thongTinChuaService,
    ILogger<ThongTinChuaController> logger) : ControllerBase
{
    private const string DbErrorMessage = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau";
    private const string UnauthorizedMessage = "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn, không hợp lệ";

    /// <summary>Lấy danh sách và tìm kiếm/lọc thông tin chùa Tam Chúc (Bảng 3.6).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ThongTinChuaListResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetList(
        [FromQuery] string? keyword,
        [FromQuery] string? danhMuc,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await thongTinChuaService.GetListAsync(keyword, danhMuc, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi truy vấn danh sách thông tin chùa");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    /// <summary>Lấy chi tiết thông tin chùa Tam Chúc theo mã (Bảng 3.7).</summary>
    [HttpGet("{maThongTin}")]
    [ProducesResponseType(typeof(ThongTinChuaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetById(string maThongTin, CancellationToken cancellationToken)
    {
        if (!int.TryParse(maThongTin, out var id) || id <= 0)
        {
            return BadRequest(new { message = "Tham số maThongTin sai định dạng (phải là số nguyên dương)." });
        }

        try
        {
            var result = await thongTinChuaService.GetByIdAsync(id, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi xem chi tiết thông tin chùa {MaThongTin}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    /// <summary>Thêm mới thông tin chùa Tam Chúc (Bảng 3.8).</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ThongTinChuaActionResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromForm] ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!TryGetMaNguoiDung(out var maNguoiTao))
        {
            return Unauthorized(new { message = UnauthorizedMessage });
        }

        try
        {
            var result = await thongTinChuaService.CreateAsync(maNguoiTao, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToErrorResult(result);
            }

            return CreatedAtAction(
                nameof(GetById),
                new { maThongTin = result.Data!.MaThongTin },
                new ThongTinChuaActionResponseDto
                {
                    Message = result.Message ?? string.Empty,
                    Data = result.Data
                });
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi thêm mới thông tin chùa");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    /// <summary>Cập nhật thông tin chùa Tam Chúc (Bảng 3.9).</summary>
    [HttpPut("{maThongTin}")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ThongTinChuaActionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        string maThongTin,
        [FromForm] ThongTinChuaFormRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(maThongTin, out var id) || id <= 0)
        {
            return BadRequest(new { message = "Tham số maThongTin sai định dạng (phải là số nguyên dương)." });
        }

        try
        {
            var result = await thongTinChuaService.UpdateAsync(id, request, cancellationToken);
            if (!result.IsSuccess)
            {
                return ToErrorResult(result);
            }

            return Ok(new ThongTinChuaActionResponseDto
            {
                Message = result.Message ?? string.Empty,
                Data = result.Data!
            });
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi cập nhật thông tin chùa {MaThongTin}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = DbErrorMessage });
        }
    }

    /// <summary>Xóa thông tin chùa Tam Chúc (Bảng 3.10).</summary>
    [HttpDelete("{maThongTin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(string maThongTin, CancellationToken cancellationToken)
    {
        if (!int.TryParse(maThongTin, out var id) || id <= 0)
        {
            return BadRequest(new { message = "Tham số maThongTin sai định dạng (phải là số nguyên dương)." });
        }

        try
        {
            var result = await thongTinChuaService.DeleteAsync(id, cancellationToken);
            return ToActionResult(result);
        }
        catch (Exception ex) when (IsDatabaseError(ex))
        {
            logger.LogError(ex, "Lỗi CSDL khi xóa thông tin chùa {MaThongTin}", id);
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

    private IActionResult ToActionResult<T>(ThongTinChuaServiceResult<T> result) =>
        result.IsSuccess ? StatusCode(result.StatusCode, result.Data) : ToErrorResult(result);

    private IActionResult ToErrorResult<T>(ThongTinChuaServiceResult<T> result) =>
        string.IsNullOrWhiteSpace(result.ChiTiet)
            ? StatusCode(result.StatusCode, new { message = result.Message })
            : StatusCode(result.StatusCode, new { message = result.Message, chiTiet = result.ChiTiet });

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
