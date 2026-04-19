namespace TimeFlow.Core;

public static class VietnamTime
{
    private static readonly TimeZoneInfo Tz = TryGet();

    private static TimeZoneInfo TryGet()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch { }
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
        catch { }
        return TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "Vietnam", "Vietnam");
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Tz);
    public static DateTime Today => Now.Date;

    public static DateTime ToVn(DateTime utc) =>
        utc.Kind == DateTimeKind.Utc
            ? TimeZoneInfo.ConvertTimeFromUtc(utc, Tz)
            : TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Tz);

    public static DateTime ToUtc(DateTime vn) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(vn, DateTimeKind.Unspecified), Tz);
}
