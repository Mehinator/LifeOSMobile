using LifeOS.Application.Abstractions;

namespace LifeOS.Mobile.Infrastructure.Services;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public DateOnly LocalToday => DateOnly.FromDateTime(DateTime.Now);

    public DateTimeOffset ToUtcStartOfDay(DateOnly localDate)
    {
        var localStart = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(localStart, TimeZoneInfo.Local);
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }
}
