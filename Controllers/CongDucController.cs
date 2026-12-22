using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.Services;

namespace TChuc.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/cong-duc")]
    public class CongDucController : ControllerBase
    {
        private readonly ICongDucService _service;

        public CongDucController(ICongDucService service)
        {
            _service = service;
        }

        // 1. Lấy tổng điểm và cấp bậc công đức
        [HttpGet("thong-tin")]
        public async Task<IActionResult> GetThongTin()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int maNguoiDung))
                return Unauthorized(new { message = "Token không hợp lệ." });

            try
            {
                var (data, message) = await _service.GetThongTinCongDucAsync(maNguoiDung);
                if (message != null)
                    return Ok(new { data, message });

                return Ok(data);
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 2. Lấy và lọc lịch sử tích lũy điểm công đức
        [HttpGet("lich-su")]
        public async Task<IActionResult> GetLichSu(
            [FromQuery] DateTime? tuNgay,
            [FromQuery] DateTime? denNgay,
            [FromQuery] string? loaiHoatDong)
        {
            if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
                return BadRequest(new { message = "Khoảng thời gian tìm kiếm không hợp lệ, vui lòng kiểm tra lại" });

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int maNguoiDung))
                return Unauthorized(new { message = "Token không hợp lệ." });

            try
            {
                var (data, message) = await _service.GetLichSuCongDucAsync(maNguoiDung, tuNgay, denNgay, loaiHoatDong);
                if (message != null)
                    return Ok(new { data, message });

                return Ok(new { data });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }
    }
}