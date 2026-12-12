using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers
{
    [Route("api/admin")]
    [ApiController]
    public class CongDucController : ControllerBase
    {
        private readonly ICongDucService _service;
        private const string DbErrorMessage = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau";

        public CongDucController(ICongDucService service)
        {
            _service = service;
        }

        // API 4: GET /api/admin/lich-su-cong-duc?keyword={keyword}&tuNgay={tuNgay}&denNgay={denNgay}
        [HttpGet("lich-su-cong-duc")]
        public async Task<IActionResult> GetLichSuCongDuc(
            [FromQuery] string? keyword,
            [FromQuery] string? tuNgay,
            [FromQuery] string? denNgay)
        {
            try
            {
                DateOnly? parsedTuNgay = null;
                DateOnly? parsedDenNgay = null;

                if (!string.IsNullOrWhiteSpace(tuNgay))
                {
                    if (!DateOnly.TryParse(tuNgay, out var d1))
                        return BadRequest(new { message = "Sai định dạng ngày truyền vào (tuNgay phải theo dạng yyyy-MM-dd)" });
                    parsedTuNgay = d1;
                }

                if (!string.IsNullOrWhiteSpace(denNgay))
                {
                    if (!DateOnly.TryParse(denNgay, out var d2))
                        return BadRequest(new { message = "Sai định dạng ngày truyền vào (denNgay phải theo dạng yyyy-MM-dd)" });
                    parsedDenNgay = d2;
                }

                var result = await _service.GetLichSuCongDucAsync(keyword, parsedTuNgay, parsedDenNgay);

                if (result.StatusCode == 400)
                    return BadRequest(new { message = result.Message });

                return Ok(result.Data);
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }

        // API 5: GET /api/admin/quy-tac-cong-duc
        [HttpGet("quy-tac-cong-duc")]
        public async Task<IActionResult> GetDanhSachQuyTac()
        {
            try
            {
                var data = await _service.GetDanhSachQuyTacAsync();
                return Ok(data);
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }

        // API 6: PUT /api/admin/quy-tac-cong-duc/{maQuyTac}
        [HttpPut("quy-tac-cong-duc/{maQuyTac:int}")]
        public async Task<IActionResult> CapNhatQuyTac(int maQuyTac, [FromBody] UpdateQuyTacCongDucRequest request)
        {
            try
            {
                var result = await _service.CapNhatQuyTacAsync(maQuyTac, request);

                if (result.StatusCode == 400)
                    return BadRequest(new { message = result.Message });

                if (result.StatusCode == 404)
                    return NotFound(new { message = result.Message });

                return Ok(new
                {
                    message = result.Message,
                    data = result.Data
                });
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }
    }
}