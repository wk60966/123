namespace NovogodniyRabochiyStol.Models;

public sealed class WidgetPlacement
{
    public string Id { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }

    public void Normalize()
    {
        X = double.IsFinite(X) ? Math.Clamp(X, 0, WidgetLayout.CanvasWidth) : 0;
        Y = double.IsFinite(Y) ? Math.Clamp(Y, 0, WidgetLayout.CanvasHeight) : 0;
    }
}
