using System.Globalization;

namespace NovogodniyRabochiyStol.Models;

public static class NewYear
{
    public static string Countdown(DateTimeOffset instant, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        if (local.Month == 1 && local.Day == 1 && local.Hour == 0 && local.Minute == 0)
            return $"С Новым {local.Year} годом!";
        var start = new DateTime(local.Year + 1, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        while (zone.IsInvalidTime(start)) start = start.AddMinutes(1);
        var offset = zone.IsAmbiguousTime(start) ? zone.GetAmbiguousTimeOffsets(start).Max() : zone.GetUtcOffset(start);
        var remaining = TimeSpan.FromSeconds(Math.Ceiling((new DateTimeOffset(start, offset) - instant).TotalSeconds));
        var days = remaining.Days;
        var word = days % 100 is >= 11 and <= 14 ? "дней" :
            (days % 10) switch { 1 => "день", 2 or 3 or 4 => "дня", _ => "дней" };
        var prefix = days == 0 ? "" : $"{days} {word}  ";
        return "До Нового года   " + prefix + remaining.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
    }
}
