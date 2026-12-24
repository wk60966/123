namespace NovogodniyRabochiyStol.Models;

public sealed class LabelItem
{
    public const int MaxCount = 20;
    public const int MinFontSize = 16;
    public const int MaxFontSize = 96;
    public const int DefaultFontSize = 40;
    public const int MaxTextLength = 120;
    public const double MaxX = 1260;
    public const double MaxY = 700;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Text { get; set; } = "Новая надпись";
    public int FontSize { get; set; } = DefaultFontSize;
    public string Color { get; set; } = DisplayOptions.DefaultTextColor;
    public double X { get; set; } = 100;
    public double Y { get; set; } = 100;
    public bool IsVisible { get; set; } = true;

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            Id = Guid.NewGuid().ToString("N");
        }

        var text = Text ?? string.Empty;
        Text = text.Length > MaxTextLength ? text[..MaxTextLength] : text;

        FontSize = Math.Clamp(FontSize, MinFontSize, MaxFontSize);

        if (!DisplayOptions.IsTextColor(Color))
        {
            Color = DisplayOptions.DefaultTextColor;
        }

        X = double.IsFinite(X) ? Math.Clamp(X, 0, MaxX) : 0;
        Y = double.IsFinite(Y) ? Math.Clamp(Y, 0, MaxY) : 0;
    }

    public LabelItem Clone() => new()
    {
        Id = Id,
        Text = Text,
        FontSize = FontSize,
        Color = Color,
        X = X,
        Y = Y,
        IsVisible = IsVisible
    };
}
