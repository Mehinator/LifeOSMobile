using System.Globalization;

namespace LifeOS.Application.Services;

/// <summary>Formats a calendar day as a Persian (Solar Hijri) date, for example "سه‌شنبه ۱۴ مهر ۱۴۰۵".</summary>
public static class PersianDateFormatter
{
    private static readonly string[] Months =
    {
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    };

    public static string Format(DateOnly date, bool includeWeekday = true)
    {
        var calendar = new PersianCalendar();
        var value = date.ToDateTime(TimeOnly.MinValue);
        var text = $"{Digits(calendar.GetDayOfMonth(value))} {Months[calendar.GetMonth(value) - 1]} {Digits(calendar.GetYear(value))}";
        return includeWeekday ? $"{WeekdayName(date.DayOfWeek)} {text}" : text;
    }

    public static string WeekdayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => "شنبه",
        DayOfWeek.Sunday => "یکشنبه",
        DayOfWeek.Monday => "دوشنبه",
        DayOfWeek.Tuesday => "سه‌شنبه",
        DayOfWeek.Wednesday => "چهارشنبه",
        DayOfWeek.Thursday => "پنجشنبه",
        _ => "جمعه"
    };

    public static string Digits(int value) =>
        string.Concat(value.ToString(CultureInfo.InvariantCulture).Select(c => (char)('۰' + (c - '0'))));
}
