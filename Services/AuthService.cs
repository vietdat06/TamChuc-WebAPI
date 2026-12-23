using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;
using TChuc.Helpers;

namespace TChuc.Services;

public class AuthService(
    TamChucDbContext context,
    IConfiguration configuration) : IAuthService
{
    private const string DefaultUserRole = "User";
    private const string InvalidCredentialsMessage = "Email hoặc mật khẩu không chính xác.";

    private readonly PasswordHasher<NguoiDung> _passwordHasher = new();

    public async Task<ServiceResult<UserProfileDto>> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var hoTen = request.HoTen?.Trim() ?? string.Empty;
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var matKhau = request.MatKhau ?? string.Empty;
        var soDienThoai = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim();

        if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(matKhau))
        {
            return ServiceResult<UserProfileDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Vui lòng nhập đầy đủ họ tên, email và mật khẩu.");
        }

        if (matKhau.Length is < 6 or > 100)
        {
            return ServiceResult<UserProfileDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Mật khẩu phải từ 6 đến 100 ký tự.");
        }

        var emailExists = await context.NguoiDungs
            .AsNoTracking()
            .AnyAsync(u => u.Email.ToLower() == email, cancellationToken);

        if (emailExists)
        {
            return ServiceResult<UserProfileDto>.Fail(
                StatusCodes.Status409Conflict,
                "Email này đã được đăng ký.");
        }

        var user = new NguoiDung
        {
            HoTen = hoTen,
            Email = email,
            SoDienThoai = soDienThoai,
            VaiTro = DefaultUserRole, // Luôn gán mặc định User, không cho client tự truyền vai trò
            TongDiemCongDuc = 0,
            TrangThai = true,
            NgayTao = AppHelpers.GetVietnamToday()
        };

        user.MatKhau = _passwordHasher.HashPassword(user, matKhau);

        context.NguoiDungs.Add(user);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (AppHelpers.IsUniqueConstraintViolation(ex))
        {
            return ServiceResult<UserProfileDto>.Fail(
                StatusCodes.Status409Conflict,
                "Email này đã được đăng ký.");
        }

        return ServiceResult<UserProfileDto>.Created(
            MapProfile(user),
            "Đăng ký tài khoản thành công.");
    }

    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            return ServiceResult<AuthResponseDto>.Fail(
                StatusCodes.Status503ServiceUnavailable,
                "Hệ thống chưa cấu hình Jwt:Key (tối thiểu 32 bytes).");
        }

        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var matKhau = request.MatKhau ?? string.Empty;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(matKhau))
        {
            return ServiceResult<AuthResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Vui lòng nhập đầy đủ email và mật khẩu.");
        }

        var user = await context.NguoiDungs
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, cancellationToken);

        if (user is null)
        {
            return ServiceResult<AuthResponseDto>.Fail(
                StatusCodes.Status401Unauthorized,
                InvalidCredentialsMessage);
        }

        PasswordVerificationResult verifyResult;
        try
        {
            verifyResult = _passwordHasher.VerifyHashedPassword(user, user.MatKhau, matKhau);
        }
        catch (FormatException)
        {
            // Không chấp nhận mật khẩu chữ thuần hoặc hash không hợp lệ
            verifyResult = PasswordVerificationResult.Failed;
        }

        if (verifyResult == PasswordVerificationResult.Failed)
        {
            return ServiceResult<AuthResponseDto>.Fail(
                StatusCodes.Status401Unauthorized,
                InvalidCredentialsMessage);
        }

        if (!user.TrangThai)
        {
            return ServiceResult<AuthResponseDto>.Fail(
                StatusCodes.Status403Forbidden,
                "Tài khoản đã bị khóa hoặc ngừng hoạt động.");
        }

        if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.MatKhau = _passwordHasher.HashPassword(user, matKhau);
            await context.SaveChangesAsync(cancellationToken);
        }

        var (token, expiresAtUtc) = GenerateJwtToken(user, jwtKey);

        return ServiceResult<AuthResponseDto>.Ok(new AuthResponseDto
        {
            AccessToken = token,
            TokenType = "Bearer",
            ExpiresAtUtc = expiresAtUtc,
            User = MapProfile(user)
        }, "Đăng nhập thành công.");
    }

    public async Task<ServiceResult<UserProfileDto>> GetMeAsync(
        int maNguoiDung,
        CancellationToken cancellationToken = default)
    {
        var user = await context.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.MaNguoiDung == maNguoiDung, cancellationToken);

        if (user is null)
        {
            return ServiceResult<UserProfileDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy thông tin tài khoản.");
        }

        return ServiceResult<UserProfileDto>.Ok(MapProfile(user));
    }

    private (string Token, DateTime ExpiresAtUtc) GenerateJwtToken(NguoiDung user, string jwtKey)
    {
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var expiresMinutes = Math.Clamp(configuration.GetValue<int>("Jwt:ExpiresMinutes", 120), 5, 1440);
        var nowUtc = DateTime.UtcNow;
        var expiresAtUtc = nowUtc.AddMinutes(expiresMinutes);

        var role = string.IsNullOrWhiteSpace(user.VaiTro) ? DefaultUserRole : user.VaiTro;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.MaNguoiDung.ToString()),
            new(ClaimTypes.NameIdentifier, user.MaNguoiDung.ToString()),
            new("maNguoiDung", user.MaNguoiDung.ToString()),
            new(ClaimTypes.Role, role),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.HoTen),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: string.IsNullOrWhiteSpace(issuer) ? null : issuer,
            audience: string.IsNullOrWhiteSpace(audience) ? null : audience,
            claims: claims,
            notBefore: nowUtc,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(jwt), expiresAtUtc);
    }

    private static UserProfileDto MapProfile(NguoiDung user) => new()
    {
        MaNguoiDung = user.MaNguoiDung,
        HoTen = user.HoTen,
        Email = user.Email,
        SoDienThoai = user.SoDienThoai,
        VaiTro = string.IsNullOrWhiteSpace(user.VaiTro) ? DefaultUserRole : user.VaiTro,
        TongDiemCongDuc = user.TongDiemCongDuc,
        TrangThai = user.TrangThai,
        NgayTao = user.NgayTao
    };
}
