using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace TChuc.Helpers;

public static class AppHelpers
{
    public const string DbErrorMessage = "Mất kết nối với cơ sở dữ liệu, vui lòng thử lại sau";

    private static readonly TimeZoneInfo VietnamZone = ResolveVietnamTimeZone();

    public static bool IsDatabaseError(Exception ex)
    {
        var current = ex;
        while (current is not null)
        {
            if (current is SqlException or TimeoutException or DbUpdateException)
            {
                return true;
            }
            current = current.InnerException;
        }
        return false;
    }

    public static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);

    public static DateOnly GetVietnamToday() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamZone));

    private static TimeZoneInfo ResolveVietnamTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        }
    }
}
