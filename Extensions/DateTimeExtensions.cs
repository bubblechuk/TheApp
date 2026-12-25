namespace TheApp.Extensions;

public static class DateTimeExtensions
{
    public static string ToRelativeTime(this DateTime? dateTime) =>
        dateTime.HasValue ? dateTime.Value.ToRelativeTime() : "-";

    public static string ToRelativeTime(this DateTime dateTime)
    {
        var utcTime = dateTime.Kind == DateTimeKind.Utc
            ? dateTime
            : dateTime.ToUniversalTime();

        var diff = DateTime.UtcNow - utcTime;
        if (diff < TimeSpan.Zero)
            diff = TimeSpan.Zero;

        if (diff.TotalSeconds < 60)
            return $"{(int)diff.TotalSeconds} seconds ago";
        if (diff.TotalMinutes < 60)
            return $"{(int)diff.TotalMinutes} minutes ago";
        if (diff.TotalHours < 24)
            return $"{(int)diff.TotalHours} hours ago";

        return $"{(int)diff.TotalDays} days ago";
    }
}