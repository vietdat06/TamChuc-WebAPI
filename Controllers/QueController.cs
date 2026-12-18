using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers
{
    [ApiController]
    [Route("api/v1")]
    public class QueController : ControllerBase
    {
        private readonly IQueService _queService;

        public QueController(IQueService queService)
        {
            _queService = queService;
        }

        // --- UC-04: Rút quẻ ngẫu nhiên ---
        [HttpPost("que/rut-que")]
        public async Task<IActionResult> RutQue([FromBody] RutQueRequestDTO request)
        {
            if (request == null || request.MaNguoiDung <= 0)
                return BadRequest(new { message = "Thiếu hoặc sai mã người dùng." });

            var result = await _queService.RutQueAsync(request);
            if (result == null)
                return NotFound(new { message = "Chức năng rút quẻ hiện đang bảo trì (không có quẻ khả dụng)." });

            return Ok(new { message = "Rút quẻ thành công", data = result });
        }

        // --- UC-04: Lấy lịch sử rút quẻ ---
        [HttpGet("que/lich-su")]
        public async Task<IActionResult> LayLichSu([FromQuery] int maNguoiDung)
        {
            if (maNguoiDung <= 0)
                return BadRequest(new { message = "Tham số maNguoiDung không hợp lệ." });

            var data = await _queService.LayLichSuRutQueAsync(maNguoiDung);
            return Ok(new { total = data.Count, data });
        }

        // --- UC-09: Lấy danh sách & Tìm kiếm quẻ ---
        [HttpGet("admin/que")]
        public async Task<IActionResult> LayDanhSachQue(
            [FromQuery] string? keyword,
            [FromQuery] string? loaiQue,
            [FromQuery] bool? trangThai)
        {
            var data = await _queService.LayDanhSachQueAsync(keyword, loaiQue, trangThai);
            return Ok(new { total = data.Count, data });
        }

        // --- UC-09: Thêm mới quẻ ---
        [HttpPost("admin/que")]
        public async Task<IActionResult> ThemQue([FromBody] QueCreateUpdateDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var (success, message, data) = await _queService.ThemQueAsync(dto);
            if (!success)
                return Conflict(new { message });

            return StatusCode(201, new { message, data });
        }

        // --- UC-09: Cập nhật quẻ ---
        [HttpPut("admin/que/{maQue}")]
        public async Task<IActionResult> SuaQue(int maQue, [FromBody] QueCreateUpdateDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var (success, statusCode, message, data) = await _queService.SuaQueAsync(maQue, dto);
            if (!success)
                return StatusCode(statusCode, new { message });

            return Ok(new { message, data });
        }

        // --- UC-09: Xóa quẻ ---
        [HttpDelete("admin/que/{maQue}")]
        public async Task<IActionResult> XoaQue(int maQue)
        {
            var (success, statusCode, message) = await _queService.XoaQueAsync(maQue);
            if (!success)
                return StatusCode(statusCode, new { message });

            return Ok(new { message });
        }
    }
}