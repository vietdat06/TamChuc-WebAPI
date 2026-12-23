using System.Security.Claims;

namespace TChuc.Helpers;

public static class ClaimsPrincipalExtensions
{
    public const string UnauthorizedMessage = "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn, không hợp lệ";

    public static bool TryGetMaNguoiDung(this ClaimsPrincipal user, out int maNguoiDung)
    {
        var rawId = user.FindFirstValue("maNguoiDung")
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub");

        return int.TryParse(rawId, out maNguoiDung) && maNguoiDung > 0;
    }
}
