using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TChuc.DTOs;
using TChuc.Services;

namespace TChuc.Controllers
{
    [ApiController]
    public class ThongTinChuaController : ControllerBase
    {
        private readonly IThongTinChuaService _service;

        public ThongTinChuaController(IThongTinChuaService service)
        {
            _service = service;
        }

        // 1. Lấy danh sách & tìm kiếm (Người dùng)
        [HttpGet("api/thong-tin-chua")]
        public async Task<IActionResult> GetList([FromQuery] string? keyword, [FromQuery] string? danhMuc)
        {
            try
            {
                var data = await _service.GetListAsync(keyword, danhMuc, isAdmin: false);
                if (!data.Any() && (!string.IsNullOrWhiteSpace(keyword) || !string.IsNullOrWhiteSpace(danhMuc)))
                {
                    return Ok(new { data, message = "Không tìm thấy thông tin phù hợp với từ khóa của bạn" });
                }
                return Ok(new { data });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 2. Xem chi tiết (Người dùng)
        [HttpGet("api/thong-tin-chua/{maThongTin}")]
        public async Task<IActionResult> GetDetail(string maThongTin)
        {
            if (!int.TryParse(maThongTin, out int id))
                return BadRequest(new { message = "Tham số maThongTin phải là số nguyên." });

            try
            {
                var item = await _service.GetByIdAsync(id, isAdmin: false);
                if (item == null)
                    return NotFound(new { message = "Thông tin này hiện không còn khả dụng" });

                return Ok(item);
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 3. Lấy danh sách (Admin)
        [Authorize(Roles = "Admin")]
        [HttpGet("api/admin/thong-tin-chua")]
        public async Task<IActionResult> AdminGetList([FromQuery] string? keyword, [FromQuery] string? danhMuc)
        {
            try
            {
                var data = await _service.GetListAsync(keyword, danhMuc, isAdmin: true);
                if (!data.Any() && (!string.IsNullOrWhiteSpace(keyword) || !string.IsNullOrWhiteSpace(danhMuc)))
                {
                    return Ok(new { data, message = "Không tìm thấy thông tin chùa Tam Chúc phù hợp" });
                }
                return Ok(new { data });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 4. Thêm mới (Admin)
        [Authorize(Roles = "Admin")]
        [HttpPost("api/admin/thong-tin-chua")]
        public async Task<IActionResult> Create([FromForm] ThongTinChuaCreateUpdateDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh" });

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int maNguoiTao = int.TryParse(userIdClaim, out int uid) ? uid : 0;

            try
            {
                var result = await _service.CreateAsync(dto, maNguoiTao);
                if (!result.Success)
                    return BadRequest(new { message = result.Message });

                return StatusCode(201, new { message = result.Message, data = result.Data });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 5. Cập nhật (Admin)
        [Authorize(Roles = "Admin")]
        [HttpPut("api/admin/thong-tin-chua/{maThongTin}")]
        public async Task<IActionResult> Update(string maThongTin, [FromForm] ThongTinChuaCreateUpdateDTO dto)
        {
            if (!int.TryParse(maThongTin, out int id))
                return BadRequest(new { message = "Tham số maThongTin phải là số nguyên." });

            if (!ModelState.IsValid)
                return BadRequest(new { message = "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh" });

            try
            {
                var result = await _service.UpdateAsync(id, dto);
                if (!result.Success)
                    return StatusCode(result.StatusCode, new { message = result.Message });

                return Ok(new { message = result.Message, data = result.Data });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }

        // 6. Xóa (Admin)
        [Authorize(Roles = "Admin")]
        [HttpDelete("api/admin/thong-tin-chua/{maThongTin}")]
        public async Task<IActionResult> Delete(string maThongTin)
        {
            if (!int.TryParse(maThongTin, out int id))
                return BadRequest(new { message = "Tham số maThongTin sai định dạng." });

            try
            {
                var result = await _service.DeleteAsync(id);
                if (!result.Success)
                    return StatusCode(result.StatusCode, new { message = result.Message });

                return Ok(new { message = result.Message });
            }
            catch
            {
                return StatusCode(500, new { message = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau" });
            }
        }
    }
}