using System.ComponentModel.DataAnnotations;

namespace TChuc.DTOs
{
    public class ThongTinChuaDTO
    {
        public int maThongTin { get; set; }
        public int? maNguoiTao { get; set; }
        public string tieuDe { get; set; } = string.Empty;
        public string danhMuc { get; set; } = string.Empty;
        public string noiDung { get; set; } = string.Empty;
        public string? hinhAnh { get; set; }
        public DateOnly? ngayCapNhat { get; set; }
    }

    public class ThongTinChuaCreateUpdateDTO
    {
        [Required(ErrorMessage = "Tiêu đề là bắt buộc.")]
        [MaxLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
        public string tieuDe { get; set; } = string.Empty;

        [Required(ErrorMessage = "Danh mục là bắt buộc.")]
        [MaxLength(255, ErrorMessage = "Danh mục không được vượt quá 255 ký tự.")]
        public string danhMuc { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nội dung là bắt buộc.")]
        public string noiDung { get; set; } = string.Empty;

        // Dùng cho trường hợp truyền đường dẫn ảnh qua JSON
        public string? hinhAnh { get; set; }

        // Dùng cho trường hợp upload file ảnh qua multipart/form-data
        public IFormFile? fileHinhAnh { get; set; }
    }
}