using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Views.Controls;

internal sealed class WinterSky : FrameworkElement
{
    private static readonly Lazy<DrawingGroup> FirArt = new(Fir);
    private static DrawingGroup Fir()
    {
        var fir = new DrawingGroup();
        using (var draw = fir.Open())
        {
            var stem = new Pen(new SolidColorBrush(Color.FromRgb(25, 45, 54)), 4);
            var pine = new Pen(new SolidColorBrush(Color.FromRgb(31, 66, 75)), 2);
            var ice = new Pen(new SolidColorBrush(Color.FromRgb(165, 201, 233)), 1.5);
            for (int b = 0; b < 5; b++)
            {
                var origin = new Point(-b * 34, b * 18);
                var tip = new Point(origin.X - 83, origin.Y + 49 + b * 3);
                draw.DrawLine(stem, origin, tip);
                for (int j = 0; j < 31; j++)
                {
                    var p = origin + (tip - origin) * (j / 31d);
                    var length = 9 + Math.Sin(j * .1) * 11;
                    draw.DrawLine(pine, p, p + new Vector(-.36 * length, length));
                    draw.DrawLine(j % 3 == 0 ? ice : pine, p, p + new Vector(-length, Math.Sin(j) * 4));
                }
            }
        }
        fir.Freeze();
        return fir;
    }
    private ScenePlan? _plan;
    private double _time;
    private readonly Brush _warm = new RadialGradientBrush(Color.FromArgb(155,255,190,75), Color.FromArgb(0,255,140,45));
    private readonly Brush _green = Ribbon(104,255,206);
    private readonly Brush _blue = Ribbon(122,156,255);
    private readonly Brush _night = new SolidColorBrush(Color.FromRgb(25,41,97));
    private readonly Brush _dawn = new SolidColorBrush(Color.FromRgb(255,186,109));

    private static Brush Ribbon(byte r, byte g, byte b)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(.5,0), EndPoint = new Point(.5,1) };
        foreach (var (a,y) in new (byte,double)[] { (0,0), (12,.36), (77,.89), (0,1) })
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(a,r,g,b),y));
        brush.Freeze();
        return brush;
    }

    public void Configure(ScenePlan? plan)
    {
        _plan = plan;
        InvalidateVisual();
    }

    public void Advance(double seconds)
    {
        _time += seconds;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_plan is not { AnimatesSky: true } p || ActualWidth < 1 || ActualHeight < 1) return;
        var scale = Math.Max(ActualWidth / 1280, ActualHeight / 720);
        dc.PushTransform(new TranslateTransform((ActualWidth - scale * 1280) / 2, (ActualHeight - scale * 720) / 2));
        dc.PushTransform(new ScaleTransform(scale, scale));
        var t = _time * p.Options.Tempo / 100;
        if (p.Options.Daylight && !p.Options.SunDial)
        {
            var day = -Math.Cos(DateTime.Now.TimeOfDay.TotalHours * Math.PI / 12);
            dc.PushOpacity(day < 0 ? -.24 * day : .09 * day);
            dc.DrawRectangle(day < 0 ? _night : _dawn, null, new Rect(0, 0, 1280, 720));
            dc.Pop();
        }
        bool original = p.Artwork is "classic" or "winter";
        if (!original && p.Options.Cinema)
        {
            var (cx,cy) = p.Artwork switch
            {
                "royal" => (118,110), "alpine" => (1230,412), "moscow" => (1044,380),
                "retro" => (820,199), "polar" => (108,421), _ => (327,84)
            };
            var hot = p.Artwork is not ("pearl" or "polar");
            dc.PushOpacity(.28 + .11*Math.Sin(t*2.7) + .05*Math.Cos(t*6.4));
            dc.DrawEllipse(_warm,null,new Point(cx,cy),hot ? 99 : 52,hot ? 124 : 61);
            dc.Pop();
            for (int i=0;i<18;i++)
            {
                var x = (p.Classic ? 12 : 800) + (i*191)%454;
                var y = 16 + (i*103)%395;
                var glow = Math.Pow(.5 + .5*Math.Cos(t*(1.15+.09*(i%4))+i*3.4),5);
                dc.PushOpacity(glow*.9);
                dc.DrawEllipse(_warm,null,new Point(x,y),18,18);
                dc.DrawEllipse(Brushes.White,null,new Point(x,y),1.2,3.8);
                dc.DrawEllipse(Brushes.White,null,new Point(x,y),3.8,1.2);
                dc.Pop();
            }
        }
        if (original && p.Options.Cinema)
        {
            var x = p.Classic ? 363 : 1104;
            var pulse = .65 + .11 * Math.Sin(t * 3) + .09 * Math.Cos(t * 9.3) + .08 * Math.Sin(t * 14);
            dc.PushOpacity(pulse);
            dc.DrawEllipse(_warm, null, new Point(x, 383), 110, 125);
            dc.DrawEllipse(_warm, null, new Point(x - 9, 557), 42, 91);
            dc.DrawEllipse(Brushes.Cornsilk, null, new Point(x + 2 * Math.Sin(t * 5), 383), 3, 10 * pulse);
            if (p.Classic) dc.DrawEllipse(_warm, null, new Point(301, 289), 73, 82);
            dc.Pop();
        }
        if (original && !p.Classic && p.Options.Cinema)
        {
            dc.PushTransform(new TranslateTransform(1050, 5));
            dc.PushTransform(new RotateTransform(2.1 * Math.Sin(.77 * t) + .4 * Math.Sin(1.91 * t)));
            dc.PushOpacity(.78);
            dc.DrawDrawing(FirArt.Value);
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
        dc.PushClip(new RectangleGeometry(p.Classic ? new Rect(282, 20, 226, 346) : new Rect(0, 0, 955, 460)));
        if (p.ClearSky || original && p.Options.Cinema && !p.Classic)
        {
            for (var i = 0; i < 38; i++)
            {
                var x = p.Classic ? 285 + i * 73 % 215 : 20 + i * 181 % 785;
                var y = 16 + i * 47 % 190;
                dc.PushOpacity(.42 + .36 * Math.Sin(t * 1.15 + i));
                dc.DrawEllipse(Brushes.AliceBlue, null, new Point(x, y), 1.6, 1.6);
                dc.Pop();
            }
        }
        if (p.Options.Aurora)
        {
            var span = p.Classic ? 226 : 960;
            for (int band = 0; band < 2; band++)
            {
                var path = new StreamGeometry();
                using (var ctx = path.Open())
                {
                    ctx.BeginFigure(new Point(p.Classic ? 282 : 0, -80), true, true);
                    ctx.LineTo(new Point(p.Classic ? 508 : span, -80), true, true);
                    for (int i = 64; i >= 0; i--)
                    {
                        var u = i / 64d;
                        var y = 140 + 38 * band + 38 * Math.Sin(7 * u + .36 * t + band) + 22 * Math.Sin(16 * u - .7 * t);
                        ctx.LineTo(new Point((p.Classic ? 282 : 0) + u * span, y), true, true);
                    }
                }
                path.Freeze();
                dc.DrawGeometry(band == 0 ? _green : _blue, null, path);
            }
        }
        if (original && p.Options.Cinema && p.Classic)
        {
            dc.PushOpacity(.55);
            for (var i = 0; i < 42; i++)
            {
                var x = 285 + i * 137 % 220 + 6 * Math.Sin(t + i);
                var y = 15 + (i * 41 + t * (13 + i % 23)) % 349;
                if (Math.Abs(x - 314) < 14 || Math.Abs(x - 448) < 9 || Math.Abs(y - 253) < 9) continue;
                dc.DrawEllipse(Brushes.White, null, new Point(x, y), 1.55, 1.55);
            }
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
