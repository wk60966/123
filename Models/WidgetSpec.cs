using System.Text.Json.Serialization;

namespace NovogodniyRabochiyStol.Models;

public enum ClockFace { Digital, Dial, Minimal, Flip, Neon }
public enum Backdrop { None, Glass, Dark, Template, Light }
public enum WidgetKind { Clock, Date, Weather, Greeting, Salad, Decoration, Label, Countdown }

public sealed record WidgetSpec
{
    public int GlassRadius { get; set; } = 13;
    public bool AutoInk { get; set; }
    public string Alias { get; set; } = "";
    public string Group { get; set; } = "";
    public ClockFace Face { get; set; }
    public string Typeface { get; set; } = "Segoe UI";
    public bool Locked { get; set; }
    public int Stack { get; set; }
    public string Id { get; set; } = "";
    public WidgetKind Kind { get; set; }
    public string Text { get; set; } = "";
    public string Color { get; set; } = "#FFFFFF";
    public int Size { get; set; } = 36;
    public Backdrop Background { get; set; }
    public int Opacity { get; set; } = 65;
    public double X { get; set; }
    public double Y { get; set; }
    public bool Visible { get; set; } = true;
    public bool Removed { get; set; }
    [JsonIgnore] public double InkOpacity { get; set; } = 1;

    [JsonIgnore] public int MaxSize => Kind switch
    {
        WidgetKind.Salad => 650,
        WidgetKind.Decoration => 320,
        WidgetKind.Clock => 160,
        _ => 96
    };
    [JsonIgnore] public int MinSize => Kind == WidgetKind.Salad ? 80 : 16;
    [JsonIgnore] public double Alpha => Background == Backdrop.None ? 0 : Opacity / 100.0;
    [JsonIgnore] public double Width => Kind switch
    {
        WidgetKind.Salad => Size + 20,
        WidgetKind.Decoration => Math.Ceiling(Size * 1.4) + 10,
        WidgetKind.Clock when Face == ClockFace.Dial => Size * 2 + 20,
        WidgetKind.Clock => Math.Clamp(Size * 3.8, 120, 650),
        WidgetKind.Countdown => Math.Clamp(Size * 18, 360, 960),
        WidgetKind.Label => Math.Clamp(32 + Size * Math.Min(16, 0.75 * Text.Length), 120, 850),
        _ => Math.Clamp(Size * 14, 340, 800)
    };
    [JsonIgnore] public double Height => Kind switch
    {
        WidgetKind.Salad => Math.Ceiling(Size / 1.5) + 20,
        WidgetKind.Decoration => Width,
        WidgetKind.Clock when Face == ClockFace.Dial => Width,
        WidgetKind.Clock => Math.Ceiling(Size * 1.36) + 16,
        WidgetKind.Label or WidgetKind.Greeting => Math.Min(480, 20 + Size * 1.45 *
            Math.Clamp(Math.Ceiling(Text.Length * Size * 0.62 / (Width - 24)), 1, 5)),
        _ => Math.Ceiling(Size * 1.5) + 14
    };

    public static bool IsColor(string? color) =>
        color is { Length: 7 } && color[0] == '#' && color.Skip(1).All(Uri.IsHexDigit);

    public void Clamp()
    {
        if (!Enum.IsDefined(Face)) Face = ClockFace.Digital;
        static string Clean(string? value, int limit) => new string((value ?? "").Where(c => !char.IsControl(c)).Take(limit).ToArray());
        Alias = Clean(Alias, 40);
        Group = Clean(Group, 60);
        Stack = Math.Clamp(Stack, -128, 128);
        if (string.IsNullOrWhiteSpace(Typeface) || Typeface.Length > 90 ||
            Typeface.Any(c => !char.IsLetterOrDigit(c) && !" .-_()".Contains(c))) Typeface = "Segoe UI";
        Text ??= "";
        if (Text.Length > LabelItem.MaxTextLength) Text = Text[..LabelItem.MaxTextLength];
        if (!IsColor(Color)) Color = "#FFFFFF";
        if (!Enum.IsDefined(Background)) Background = Backdrop.None;
        Size = Math.Clamp(Size, MinSize, MaxSize);
        GlassRadius = Math.Clamp(GlassRadius,0,28);
        Opacity = Math.Clamp(Opacity, 0, 100);
        X = double.IsFinite(X) ? Math.Clamp(X, 0, WidgetLayout.CanvasWidth - Width) : 0;
        Y = double.IsFinite(Y) ? Math.Clamp(Y, 0, WidgetLayout.CanvasHeight - Height) : 0;
        if (Removed) Visible = false;
    }
}

public static class WidgetCatalog
{
    public static List<WidgetSpec> Build(UserSettings settings)
    {
        var template = TemplateCatalog.GetById(settings.Template);
        var list = new List<WidgetSpec>();
        var saved = settings.Widgets.ToLookup(w => w.Id);
        void Add(WidgetSpec seed)
        {
            var previous = saved[seed.Id].LastOrDefault();
            var spec = previous == null ? seed : previous with
            {
                Kind = seed.Kind, Text = seed.Text, InkOpacity = seed.InkOpacity
            };
            spec.Clamp();
            list.Add(spec);
        }

        for (var i = 0; i < template.Decorations.Count; i++)
        {
            var d = template.Decorations[i];
            Add(new() { Id = $"decor:{i}", Kind = WidgetKind.Decoration, Text = d.Glyph,
                X = d.X, Y = d.Y, Size = (int)d.Size, InkOpacity = d.Opacity, Color = template.AccentColor });
        }

        void BuiltIn(string id, WidgetKind kind, int size, bool visible, string text = "")
        {
            var (x, y) = template.Anchors[id];
            var position = settings.Placements.FirstOrDefault(p => p.Id == id);
            Add(new() { Id = id, Kind = kind, X = position?.X ?? x, Y = position?.Y ?? y,
                Text = text, Visible = visible, Size = size,
                Color = kind == WidgetKind.Greeting ? template.AccentColor : template.Id == "pearl" && settings.TextColor == "#FFFFFF" ? "#202E46" : settings.TextColor });
        }
        BuiltIn(WidgetLayout.Clock, WidgetKind.Clock, settings.ClockFontSize, settings.Clock);
        BuiltIn(WidgetLayout.Date, WidgetKind.Date, 29, settings.Date);
        BuiltIn(WidgetLayout.Greeting, WidgetKind.Greeting, 32, true, settings.Greeting);
        BuiltIn(WidgetLayout.Salad, WidgetKind.Salad, 360, true);
        BuiltIn(WidgetLayout.Weather, WidgetKind.Weather, 27, settings.Weather);
        Add(new() { Id = "countdown", Kind = WidgetKind.Countdown, Visible = false, Size = 20,
            X = template.Id is "classic" or "winter" ? (template.WidgetsOnRight ? 778 : 150) :
                (template.WidgetsOnRight ? 115 : 770), Y = 658,
            Color = template.Id == "pearl" && settings.TextColor == "#FFFFFF" ? "#202E46" : settings.TextColor });
        var ids = new HashSet<string>();
        foreach (var label in settings.Labels)
        {
            var id = "label:" + label.Id;
            if (!ids.Add(id)) id = "label:" + Guid.NewGuid().ToString("N");
            Add(new() { Id = id, Kind = WidgetKind.Label, X = label.X, Y = label.Y,
                Text = label.Text, Size = label.FontSize, Color = label.Color,
                Visible = settings.ShowLabels && label.IsVisible });
        }
        if (list.All(w => w.Stack == 0))
        {
            for (var index = 0; index < list.Count; index++) list[index].Stack = index;
        }
        return list;
    }

    public static void Store(UserSettings settings, IEnumerable<WidgetSpec> items)
    {
        settings.Widgets = items.Select(w => w with { }).ToList();
        settings.Placements.Clear();
        settings.Labels.Clear();
        settings.ShowLabels = true;
        foreach (var w in settings.Widgets)
        {
            w.Clamp();
            if (WidgetLayout.IsKnown(w.Id))
                settings.Placements.Add(new() { Id = w.Id, X = w.X, Y = w.Y });
            switch (w.Kind)
            {
                case WidgetKind.Clock:
                    settings.Clock = w.Visible;
                    settings.ClockFontSize = w.Size;
                    settings.TextColor = w.Color;
                    break;
                case WidgetKind.Date: settings.Date = w.Visible; break;
                case WidgetKind.Weather: settings.Weather = w.Visible; break;
                case WidgetKind.Greeting: settings.Greeting = w.Text; break;
                case WidgetKind.Label:
                    settings.Labels.Add(new() { Id = w.Id[6..], IsVisible = w.Visible, X = w.X,
                        Y = w.Y, Text = w.Text, Color = w.Color, FontSize = w.Size });
                    break;
            }
        }
    }
}
