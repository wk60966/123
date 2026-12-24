using System.Windows;
using System.Windows.Media;

namespace NovogodniyRabochiyStol.Views.Controls;

internal sealed class CrystalFrame : FrameworkElement
{
    private static readonly Lazy<DrawingGroup> Corner = new(CreateCorner);
    public void SetLevel(double value)
    {
        Visibility = value > 0 ? Visibility.Visible : Visibility.Collapsed;
        Opacity = Math.Clamp(value, 0, 1);
    }

    private static DrawingGroup CreateCorner()
    {
        var result = new DrawingGroup();
        using (var dc = result.Open())
        {
            var mist = new RadialGradientBrush(Color.FromArgb(188, 180, 226, 255), Color.FromArgb(0, 190, 226, 255));
            dc.DrawEllipse(mist, null, new Point(-28, -24), 355, 196);
            var fine = new Pen(new SolidColorBrush(Color.FromArgb(155,215,244,255)), .74);
            var core = new Pen(new SolidColorBrush(Color.FromArgb(220,237,251,255)), 1.24);
            var random = new Random(4212);
            void Grow(Point start, double angle, double length, int depth)
            {
                var branch = new Vector(Math.Cos(angle), Math.Sin(angle)) * length;
                dc.DrawLine(depth > 1 ? core : fine, start, start + branch);
                if (depth == 0) return;
                for (int j = 1; j <= 5; j++)
                {
                    var p = start + branch * (j / 6d);
                    var scale = (.29 - j * .029) * (.8 + random.NextDouble() * .4);
                    Grow(p, angle + Math.PI / 3, length * scale, depth - 1);
                    Grow(p, angle - Math.PI / 3, length * scale, depth - 1);
                }
            }
            for (int i = 0; i < 7; i++)
                Grow(new Point(-6, -6), i * .24 + .035, 225 - i * 17 + random.Next(30), 2);
            for (int i = 0; i < 14; i++)
                Grow(new Point(42 + i * 23, -5), .7 + random.NextDouble(), 18 + random.Next(42), 1);
            for (int i = 0; i < 170; i++)
            {
                var x = random.NextDouble() * 335;
                var y = 172 * Math.Pow(random.NextDouble(), 2) * (1 - x / 340);
                double r = .3 + random.NextDouble() * 1.35;
                dc.DrawEllipse(fine.Brush, null, new Point(x, y), r, r);
            }
        }
        result.Freeze();
        return result;
    }

    private readonly Brush _fog = new RadialGradientBrush(Color.FromArgb(52,214,238,255),Color.FromArgb(172,218,237,251));
    private bool _mist;
    public bool Mist
    {
        get => _mist;
        set { if (_mist==value) return; _mist=value; Restore(); InvalidateVisual(); }
    }
    private readonly (Point Point,double Life)[] _traces = new (Point,double)[20];
    private int _next;
    private double _timer;
    private bool _cleared = true;
    public void Restore()
    {
        if (_cleared) return;
        Array.Clear(_traces);
        Clip = null;
        _cleared = true;
    }
    public void Thaw(Point? point,double seconds)
    {
        _timer += seconds;
        if (_timer < .065 || ActualWidth <= 0 || ActualHeight <= 0) return;
        var dt = _timer;
        _timer = 0;
        var scale = Math.Min(ActualWidth/1280,ActualHeight/720);
        if (point is Point p && (Mist || (Math.Min(p.X,ActualWidth-p.X) < 400*scale && Math.Min(p.Y,ActualHeight-p.Y) < 260*scale)))
        {
            _traces[_next] = (p,1);
            _next = (_next+1)%_traces.Length;
            _cleared = false;
        }
        if (_cleared) return;
        var holes = new GeometryGroup { FillRule = FillRule.Nonzero };
        for (int i=0;i<_traces.Length;i++)
        {
            var trace = _traces[i];
            if (trace.Life <= 0) continue;
            var r = scale*56*Math.Sin(trace.Life*Math.PI/2);
            holes.Children.Add(new EllipseGeometry(trace.Point,r,r));
            _traces[i] = (trace.Point,trace.Life-dt/1.3);
        }
        if (holes.Children.Count == 0) { Restore(); return; }
        var visible = new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(RenderSize)),holes);
        visible.Freeze();
        Clip = visible;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || Opacity == 0) return;
        if (Mist) dc.DrawRectangle(_fog,null,new Rect(RenderSize));
        var scale = Math.Min(ActualWidth / 1280, ActualHeight / 720);
        for (int i = 0; i < 4; i++)
        {
            var x = (i & 1) != 0;
            var y = (i & 2) != 0;
            dc.PushTransform(new TranslateTransform(x ? ActualWidth : 0, y ? ActualHeight : 0));
            dc.PushTransform(new ScaleTransform(x ? -scale : scale, y ? -scale : scale));
            dc.DrawDrawing(Corner.Value);
            dc.Pop();
            dc.Pop();
        }
    }
}
