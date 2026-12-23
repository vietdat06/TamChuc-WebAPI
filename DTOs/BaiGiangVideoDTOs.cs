using System.ComponentModel.DataAnnotations;

namespace TChuc.DTOs;

// Danh sách rút gọn bài giảng / video (User)
public class BaiGiangVideoItemDto
{
    public int MaNoiDung { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? TenGiangSu { get; set; }
    public string LoaiNoiDung { get; set; } = string.Empty;
    public int? ThoiLuong { get; set; }
    public string? HinhAnh { get; set; }
    public int LuotXem { get; set; }
}

// Chi tiết đầy đủ bài giảng / video (User & Admin)
public class BaiGiangVideoDetailDto
{
    public int MaNoiDung { get; set; }
    public int MaNguoiDang { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? TenGiangSu { get; set; }
    public string LoaiNoiDung { get; set; } = string.Empty;
    public int? ThoiLuong { get; set; }
    public string? HinhAnh { get; set; }
    public string? DuongDanTep { get; set; }
    public string? NoiDungVanBan { get; set; }
    public int LuotXem { get; set; }
    public bool TrangThai { get; set; }
}

// Phản hồi danh sách cho Admin (cấu trúc JSON nhất quán)
public class BaiGiangVideoListResponseDto
{
    public string? Message { get; set; }
    public int TongSo { get; set; }
    public List<BaiGiangVideoDetailDto> Data { get; set; } = [];
}

// Dữ liệu đầu vào ghi nhận lịch sử xem
public class CreateLichSuXemRequest
{
    public int? MaNoiDung { get; set; }
    public string? ThoiGianXem { get; set; }
}

// Dữ liệu trả về sau khi lưu lịch sử xem
public class LichSuXemResponseDto
{
    public int MaLichSuXem { get; set; }
    public int? MaNguoiDung { get; set; }
    public int MaNoiDung { get; set; }
    public string ThoiGianXem { get; set; } = string.Empty;
}

// Dữ liệu đầu vào thêm / cập nhật bài giảng (Admin)
public class BaiGiangVideoCreateUpdateRequest
{
    [Required(ErrorMessage = "Tiêu đề là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Tiêu đề không được vượt quá 255 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên giảng sư là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Tên giảng sư không được vượt quá 255 ký tự.")]
    public string TenGiangSu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Loại nội dung là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Loại nội dung không được vượt quá 255 ký tự.")]
    public string LoaiNoiDung { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Thời lượng phải là số nguyên không âm.")]
    public int? ThoiLuong { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn hình ảnh không được vượt quá 255 ký tự.")]
    public string? HinhAnh { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn tệp không được vượt quá 255 ký tự.")]
    public string? DuongDanTep { get; set; }

    public string? NoiDungVanBan { get; set; }

    public bool TrangThai { get; set; } = true;
}
