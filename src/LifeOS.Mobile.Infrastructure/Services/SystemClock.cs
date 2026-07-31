using LifeOS.Application.Abstractions;

namespace LifeOS.Mobile.Infrastructure.Services;

public sealed class SystemClock(ITimeZoneSettings settings) : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTimeOffset LocalNow => TimeZoneInfo.ConvertTime(UtcNow, ResolveTimeZone());

    public DateOnly LocalToday => DateOnly.FromDateTime(LocalNow.DateTime);

    public string TimeZoneId => ResolveTimeZone().Id;

    public DateTimeOffset ToLocal(DateTimeOffset utcDateTime) =>
        TimeZoneInfo.ConvertTime(utcDateTime.ToUniversalTime(), ResolveTimeZone());

    public DateTimeOffset ToUtcStartOfDay(DateOnly localDate)
    {
        var localStart = DateTime.SpecifyKind(
            localDate.ToDateTime(TimeOnly.MinValue),
            DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(localStart, ResolveTimeZone());
        return new DateTimeOffset(utc, TimeSpan.Zero);
    }

    private TimeZoneInfo ResolveTimeZone()
    {
        if (settings.UseDeviceTimeZone || string.IsNullOrWhiteSpace(settings.TimeZoneId))
        {
            return TimeZoneInfo.Local;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Local;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Local;
        }
    }
}
