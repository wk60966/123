using System.Windows;
using System.Windows.Media;

namespace NovogodniyRabochiyStol.Rendering;

internal sealed class DialArtwork
{
    private readonly DrawingGroup _rim = new();
    private readonly Point _center;
    private readonly double _radius;
    private readonly Pen _hour, _minute, _second;
    private readonly Brush _ink;
    internal Size Size { get; }

    internal DialArtwork(Size size, Brush ink)
    {
        Size = size;
        _radius = Math.Min(size.Width, size.Height) * .45;
        _center = new Point(size.Width / 2, size.Height / 2);
        _ink = ink.IsFrozen ? ink : ink.CloneCurrentValue();
        if (!_ink.IsFrozen) _ink.Freeze();
        _hour = Needle(_ink, .073);
        _minute = Needle(_ink, .045);
        _second = Needle(Brushes.Gold, .018);
        using (var context = _rim.Open())
        {
            context.DrawEllipse(null, new Pen(_ink, _radius * .014), _center, _radius, _radius);
            var major = new Pen(_ink, _radius * .032);
            var minor = new Pen(_ink, _radius * .009);
            for (var i = 0; i < 60; i++)
                context.DrawLine(i % 5 == 0 ? major : minor,
                    At(i / 60d, i % 5 == 0 ? .80 : .90), At(i / 60d, .95));
        }
        _rim.Freeze();
    }

    private Pen Needle(Brush brush, double width)
    {
        var pen = new Pen(brush, _radius * width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    private Point At(double part, double length) => new(_center.X + Math.Sin(part * Math.Tau) * length * _radius,
        _center.Y - Math.Cos(part * Math.Tau) * length * _radius);

    internal void Draw(DrawingContext dc, DateTime time, bool withSeconds)
    {
        dc.DrawDrawing(_rim);
        var seconds = time.Second + time.Millisecond / 1000d;
        var hour = (time.Hour + time.Minute / 60d + seconds / 3600d) / 12;
        var minute = (time.Minute + seconds / 60d) / 60;
        dc.DrawLine(_hour, At(hour, -.12), At(hour, .52));
        dc.DrawLine(_minute, At(minute, -.12), At(minute, .75));
        if (withSeconds) dc.DrawLine(_second, At(seconds / 60d, -.12), At(seconds / 60d, .85));
        dc.DrawEllipse(_ink, null, _center, _radius * .06, _radius * .06);
    }
}
