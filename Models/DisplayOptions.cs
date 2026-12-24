using System.Globalization;

namespace NovogodniyRabochiyStol.Models;

public sealed record ChoiceOption(string Id, string Name);

public static class DisplayOptions
{
    public const string Time24 = "24h";
    public const string Time12 = "12h";

    public const string DateLong = "long";
    public const string DateShort = "short";
    public const string DateWeekday = "weekday";

    public const string DefaultTextColor = "#FFFFFF";

    public const int MinClockFontSize = 48;
    public const int MaxClockFontSize = 140;
    public const int DefaultClockFontSize = 120;

    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    public static IReadOnlyList<ChoiceOption> TimeFormats { get; } = new List<ChoiceOption>
    {
        new(Time24, "24 часа (18:30)"),
        new(Time12, "12 часов (6:30 PM)")
    };

    public static IReadOnlyList<ChoiceOption> DateFormats { get; } = new List<ChoiceOption>
    {
        new(DateLong, "Длинная (15 декабря 2026)"),
        new(DateShort, "Короткая (15.12.2026)"),
        new(DateWeekday, "С днём недели (вторник, 15 декабря)")
    };

    public static IReadOnlyList<ChoiceOption> TextColors { get; } = new List<ChoiceOption>
    {
        new("#FFFFFF", "Белый"),
        new("#F6D98B", "Золотой"),
        new("#BFE3F5", "Ледяной"),
        new("#FFB3B3", "Розовый"),
        new("#C8F0C8", "Мятный")
    };

    public static bool IsTimeFormat(string? id) => TimeFormats.Any(o => o.Id == id);

    public static bool IsDateFormat(string? id) => DateFormats.Any(o => o.Id == id);

    public static bool IsTextColor(string? id) => WidgetSpec.IsColor(id);

    public static string FormatTime(DateTime now, string? format, bool showSeconds)
    {
        if (format == Time12)
        {
            return now.ToString(showSeconds ? "h:mm:ss tt" : "h:mm tt", CultureInfo.InvariantCulture);
        }

        return now.ToString(showSeconds ? "HH:mm:ss" : "HH:mm", Russian);
    }

    public static string FormatDate(DateTime now, string? format)
    {
        return format switch
        {
            DateShort => now.ToString("dd.MM.yyyy", Russian),
            DateWeekday => now.ToString("dddd, d MMMM", Russian),
            _ => now.ToString("d MMMM yyyy", Russian)
        };
    }
}
