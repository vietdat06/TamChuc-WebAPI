using System.ComponentModel.DataAnnotations;

namespace TChuc.DTOs;

public class RegisterRequestDto
{
    [Required(ErrorMessage = "Họ tên là bắt buộc.")]
    [MaxLength(255, ErrorMessage = "Họ tên không được vượt quá 255 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [MaxLength(255, ErrorMessage = "Email không được vượt quá 255 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu không được vượt quá 100 ký tự.")]
    public string MatKhau { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Số điện thoại không được vượt quá 15 ký tự.")]
    [RegularExpression(@"^\+?[0-9]{8,14}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string? SoDienThoai { get; set; }
}

public class LoginRequestDto
{
    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [MaxLength(255, ErrorMessage = "Email không được vượt quá 255 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string MatKhau { get; set; } = string.Empty;
}

public class UserProfileDto
{
    public int MaNguoiDung { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = "User";
    public int TongDiemCongDuc { get; set; }
    public bool TrangThai { get; set; }
    public DateOnly NgayTao { get; set; }
}

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTime ExpiresAtUtc { get; set; }
    public UserProfileDto User { get; set; } = new();
}
