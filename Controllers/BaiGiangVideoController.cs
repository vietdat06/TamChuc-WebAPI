using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers
{
    [ApiController]
    public class BaiGiangVideoController : ControllerBase
    {
        private readonly IBaiGiangVideoService _service;
        private const string DbErrorMessage = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau";

        public BaiGiangVideoController(IBaiGiangVideoService service)
        {
            _service = service;
        }

        // API 1: GET /api/baigiang-video?keyword={keyword}&loaiNoiDung={loaiNoiDung}
        [HttpGet("api/baigiang-video")]
        public async Task<IActionResult> GetDanhSach([FromQuery] string? keyword, [FromQuery] string? loaiNoiDung)
        {
            try
            {
                var data = await _service.GetDanhSachAsync(keyword, loaiNoiDung);
                return Ok(data);
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }

        // API 2: GET /api/baigiang-video/{maNoiDung}
        [HttpGet("api/baigiang-video/{maNoiDung:int}")]
        public async Task<IActionResult> GetChiTiet(int maNoiDung)
        {
            try
            {
                var result = await _service.GetChiTietAsync(maNoiDung);

                if (result.StatusCode == 404)
                    return NotFound(new { message = result.Message });

                if (result.StatusCode == 422)
                    return UnprocessableEntity(new { message = result.Message });

                return Ok(result.Data);
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }

        // API 3: POST /api/lich-su-xem
        [HttpPost("api/lich-su-xem")]
        public async Task<IActionResult> LuuLichSuXem([FromBody] CreateLichSuXemRequest request)
        {
            try
            {
                var result = await _service.LuuLichSuXemAsync(request);

                if (result.StatusCode == 400)
                    return BadRequest(new { message = result.Message });

                if (result.StatusCode == 404)
                    return NotFound(new { message = result.Message });

                return StatusCode(201, result.Data);
            }
            catch
            {
                return StatusCode(500, new { message = DbErrorMessage });
            }
        }
    }
}