using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Views.Controls;

internal sealed class Garland : FrameworkElement
{
    private static readonly Color[] Colors =
    [
        Color.FromRgb(255, 190, 94), Color.FromRgb(255, 231, 173), Color.FromRgb(255, 147, 75),
        Color.FromRgb(127, 245, 215), Color.FromRgb(139, 191, 255), Color.FromRgb(211, 170, 255)
    ];
    private readonly Brush[] _halos = Colors.Select(Halo).ToArray();
    private readonly Brush[] _bulbs = Colors.Select(c => new SolidColorBrush(c)).ToArray();
    private readonly Pen _wire = new(new SolidColorBrush(Color.FromArgb(190, 39, 43, 46)), 1.8);
    private readonly Pen _rim = new(new SolidColorBrush(Color.FromArgb(120, 241, 202, 149)), .7);
    private readonly Brush _socket = new SolidColorBrush(Color.FromRgb(151, 110, 63));
    private readonly DrawingGroup _drawing = new();
    private readonly List<(RotateTransform Swing, DrawingGroup Halo, DrawingGroup Bulb)> _lamps = new(33);
    private readonly ScaleTransform _scale = new();
    private double _phase;
    private SceneEffects _options = new();

    public void Configure(SceneEffects options)
    {
        var rebuild = options.Garland && (!_options.Garland || _lamps.Count == 0 || _options.Aurora != options.Aurora);
        _options = options;
        Visibility = options.Garland ? Visibility.Visible : Visibility.Collapsed;
        if (!options.Garland) return;
        if (rebuild) BuildDrawing();
        Advance(0);
    }

    public void Advance(double seconds, double warm = 0, double pulse = 0, Point? cursor = null)
    {
        _phase = (_phase + seconds * _options.Tempo * .01) % (Math.PI * 200);
        for (int id = 0; id < _lamps.Count; id++)
        {
            var lamp = _lamps[id];
            double glow = _options.Glow * .01 * (.69 + .21 * Math.Sin(2.4 * _phase + id * .81)
                + .10 * Math.Sin(1.7 * _phase - id * 1.19));
            lamp.Swing.Angle = 6 * Math.Sin(_phase + id * .7);
            glow = Math.Clamp(glow * (1 + .26 * warm) + .32 * pulse, 0, 1);
            if (cursor is Point p && ActualWidth > 0 && ActualHeight > 0)
            {
                var x = -30 + (id+.5)*1340/33;
                var t = (id%11+.5)/11;
                var y = 11 + 4*(id/11 == 1 ? 64 : 43)*t*(1-t);
                var d = new Point(p.X*1280/ActualWidth,p.Y*720/ActualHeight)-new Point(x,y);
                var energy = Rendering.SnowDrift.Force(d.Length,190);
                glow = Math.Min(1,glow+energy*.75);
                lamp.Swing.Angle += 9*energy;
            }
            lamp.Halo.Opacity = glow;
            lamp.Bulb.Opacity = .35 + .65 * glow;
        }
    }

    private static Brush Halo(Color c)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(c, 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(130, c.R, c.G, c.B), .24));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
        brush.Freeze();
        return brush;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0 || !_options.Garland) return;
        _scale.ScaleX = ActualWidth / 1280;
        _scale.ScaleY = ActualHeight / 720;
        dc.PushTransform(_scale);
        dc.DrawDrawing(_drawing);
        if (_options.Reflections)
        {
            dc.PushTransform(new TranslateTransform(0,727));
            dc.PushTransform(new ScaleTransform(1,-.56));
            dc.PushOpacity(.19);
            dc.DrawDrawing(_drawing);
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
    }

    internal void DrawFestival(DrawingContext dc) => dc.DrawDrawing(_drawing);

    private void BuildDrawing()
    {
        _lamps.Clear();
        using var dc = _drawing.Open();
        const int strands = 3;
        const double span = 1340.0 / strands;
        for (int i = 0; i < strands; i++)
        {
            double left = -30 + i * span, sag = i == 1 ? 64 : 43;
            Point At(double t) => new(left + t * span, -3 + 4 * sag * t * (1 - t));
            var curve = new StreamGeometry();
            using (var ctx = curve.Open())
            {
                ctx.BeginFigure(At(0), false, false);
                ctx.QuadraticBezierTo(new Point(left + span * .5, -3 + sag * 2), At(1), true, false);
            }
            dc.DrawGeometry(null, _wire, curve);
            dc.PushTransform(new TranslateTransform(0, 1));
            dc.DrawGeometry(null, _rim, curve);
            dc.Pop();
            for (int j = 0; j < 11; j++)
            {
                int id = i * 11 + j;
                var point = At((j + .5) / 11);
                int color = id % 3 + (_options.Aurora ? 3 : 0);
                var swing = new RotateTransform();
                var halo = new DrawingGroup();
                var bulb = new DrawingGroup();
                _lamps.Add((swing, halo, bulb));
                dc.PushTransform(new TranslateTransform(point.X, point.Y));
                dc.PushTransform(swing);
                dc.DrawLine(_wire, new Point(), new Point(0, 6));
                dc.DrawRoundedRectangle(_socket, null, new Rect(-3, 5, 6, 5), 1, 1);
                var center = new Point(0, 14);
                using (var glow = halo.Open()) glow.DrawEllipse(_halos[color], null, center, 32, 32);
                using (var glass = bulb.Open())
                {
                    glass.DrawEllipse(_bulbs[color], null, center, 4.2, 6.3);
                    glass.DrawEllipse(Brushes.FloralWhite, null, center, 2.4, 4.3);
                }
                dc.DrawDrawing(halo);
                dc.DrawDrawing(bulb);
                dc.Pop();
                dc.Pop();
            }
        }
    }
}
