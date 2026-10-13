using System.Globalization;

namespace SmtpMailShooter.Helpers;

public static class DateTimeExtensions
{
    private static readonly TimeZoneInfo Ist = ResolveIst();

    // Windows uses "India Standard Time", Linux uses "Asia/Kolkata".
    // Falls back to a fixed +05:30 offset (India has no daylight saving) if neither is available on the host.
    private static TimeZoneInfo ResolveIst()
    {
        foreach (var id in new[] { "India Standard Time", "Asia/Kolkata" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("IST", TimeSpan.FromHours(5.5), "India Standard Time", "IST");
    }

    public static DateTime ToIst(this DateTime utc)
    {
        // EF returns DateTime with Kind = Unspecified, so mark it as UTC first
        var value = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(value, Ist);
    }

    public static DateTime? ToIst(this DateTime? utc) => utc?.ToIst();

    public static string ToIstString(this DateTime utc, string format = "dd MMM yyyy, hh:mm tt")
        => utc.ToIst().ToString(format, CultureInfo.InvariantCulture);

    public static string ToIstString(this DateTime? utc, string format = "dd MMM yyyy, hh:mm tt")
        => utc.HasValue ? utc.Value.ToIstString(format) : "-";
}