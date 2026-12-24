using System.Windows;
using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.Rendering;

internal sealed class FramePointer(Func<Point?> read)
{
    [ThreadStatic] private static FramePointer? _current;
    private TimeSpan? _time;
    private Point? _point;

    internal Point? Sample(TimeSpan time)
    {
        if (_time == time) return _point;
        _time = time;
        return _point = read();
    }

    private static Point? ScreenPoint()
    {
        RenderCounters.Cursor();
        return ShellNative.GetCursorPos(out var p) ? new Point(p.X, p.Y) : null;
    }

    internal static Point? Inside(FrameworkElement element, TimeSpan time)
    {
        if (element.ActualWidth <= 0 || element.ActualHeight <= 0 || PresentationSource.FromVisual(element) == null)
            return null;
        var reader = _current ??= new FramePointer(ScreenPoint);
        if (reader.Sample(time) is not Point screen) return null;
        var local = element.PointFromScreen(screen);
        return new Rect(element.RenderSize).Contains(local) ? local : null;
    }
}
