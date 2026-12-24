namespace NovogodniyRabochiyStol.Models;

public static class WidgetLayout
{
    public const string Clock = "clock";
    public const string Date = "date";
    public const string Greeting = "greeting";
    public const string Salad = "salad";
    public const string Weather = "weather";

    public const double CanvasWidth = 1280;
    public const double CanvasHeight = 720;

    public static IReadOnlyList<string> All { get; } = new[] { Clock, Date, Greeting, Salad, Weather };

    public static bool IsKnown(string? id) => All.Contains(id);

    public static (double X, double Y) GetDefault(bool widgetsOnRight, string id)
    {
        var template = TemplateCatalog.GetById(widgetsOnRight ? TemplateCatalog.ClassicId : TemplateCatalog.WinterId);
        var anchor = template.Anchors.TryGetValue(id, out var item) ? item : template.Anchors[Clock];
        return (anchor.X, anchor.Y);
    }
}
