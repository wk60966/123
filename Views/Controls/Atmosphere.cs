using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views.Controls;

internal sealed class Atmosphere : FrameworkElement
{
    private readonly Brush _day = new LinearGradientBrush(Color.FromRgb(196,235,255), Color.FromRgb(255,244,201), 68);
    private readonly Brush _dusk = new LinearGradientBrush(Color.FromRgb(86,43,106), Color.FromRgb(255,143,69), 82);
    private readonly Brush _night = new LinearGradientBrush(Color.FromRgb(3,10,40), Color.FromRgb(37,61,113), 84);
    private readonly Brush _halo = new RadialGradientBrush(Color.FromArgb(148,255,194,81), Color.FromArgb(0,255,169,66));
    private readonly Brush _cyan = new RadialGradientBrush(Color.FromArgb(156,85,255,194),Color.FromArgb(0,35,221,255));
    private readonly Brush _violet = new RadialGradientBrush(Color.FromArgb(126,171,126,255),Color.FromArgb(0,82,87,255));
    private readonly Pen _snow = new(Brushes.AliceBlue,1.05);
    private readonly Brush _spark = new SolidColorBrush(Color.FromRgb(255,226,155));
    private readonly Pen _ray = new(new SolidColorBrush(Color.FromArgb(212,255,240,214)), .95);
    private readonly Random _random = new();
    private struct Ember { public Point Point; public double Life, Drift, Radius; }
    private readonly Ember[] _embers = new Ember[64];
    private int _next;
    private double _dial, _pulse;
    private Point? _last;
    private ScenePlan? _plan;

    public double Warmth => _plan?.Options.SunDial == true ? _dial / 100 :
        _plan?.Options.Daylight == true ? .5+.5*Math.Cos(DateTime.Now.TimeOfDay.TotalHours*Math.PI/12) : 0;
    public bool Transitioning => _plan is { CanMove: true, Options.SunDial: true } p && _dial != p.Options.SunPosition;
    public void Configure(ScenePlan? plan)
    {
        if (plan == null || !plan.CanMove || _plan?.Options.SunDial != true || !plan.Options.SunDial)
            _dial = plan?.Options.SunPosition ?? 0;
        _plan = plan;
        if (plan?.PointerTrail != true) ClearTrail();
        InvalidateVisual();
    }

    public void ClearTrail()
    {
        _last = null;
        Array.Clear(_embers);
        InvalidateVisual();
    }

    public void Advance(double seconds, double pulse, Point? pointer = null)
    {
        if (_plan == null) return;
        var redraw = Transitioning || _pulse != pulse;
        if (Transitioning) _dial = Lighting.Ease(_dial, _plan.Options.SunPosition, seconds);
        _pulse = pulse;
        if (seconds > 0 && _plan.PointerTrail && ActualWidth > 0 && ActualHeight > 0)
        {
            for (var i = 0; i < _embers.Length; i++)
            {
                ref var ember = ref _embers[i];
                if (ember.Life <= 0) continue;
                ember.Life -= seconds / .68;
                ember.Point += new Vector(ember.Drift, 50 * (1 - ember.Life)) * seconds;
                redraw = true;
            }
            if (pointer is not Point pt) _last = null;
            else
            {
                var delta = pt - (_last ?? pt);
                var size = Math.Min(ActualWidth / 1280, ActualHeight / 720);
                if (delta.Length > 2 * size)
                {
                    int n = Math.Clamp((int)(delta.Length / (8 * size)), 1, 5);
                    for (var i = 0; i < n; i++)
                    {
                        _embers[_next] = new Ember
                        {
                            Point = pt - delta * (i / (double)n), Life = 1,
                            Drift = (_random.NextDouble() - .5) * 55 * size,
                            Radius = (1 + 1.8 * _random.NextDouble()) * size
                        };
                        _next = (_next + 1) % _embers.Length;
                    }
                    redraw = true;
                }
                _last = pt;
            }
        }
        if (redraw) InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_plan == null || ActualWidth <= 0 || ActualHeight <= 0) return;
        void Wash(Brush brush, double value)
        {
            if (value <= 0) return;
            dc.PushOpacity(value);
            dc.DrawRectangle(brush, null, new Rect(RenderSize));
            dc.Pop();
        }
        if (_plan.Options.SunDial)
        {
            var (day, dusk, night) = Lighting.Blend(_dial);
            Wash(_day, day * .19);
            Wash(_dusk, dusk * .34);
            Wash(_night, night * .46);
            if (dusk > 0)
            {
                dc.PushOpacity(.70 * dusk);
                dc.DrawEllipse(_halo, null, new Point(ActualWidth * (_plan.Classic ? .29 : .65), ActualHeight * .42),
                    ActualWidth * .6, ActualHeight * .7);
                dc.Pop();
            }
        }
        if (_pulse > .01 && DataContext is SceneViewModel scene &&
            scene.Widgets.FirstOrDefault(w => w.IsClock && w.Rendered) is { } clock)
        {
            var scale = Math.Min(ActualWidth / 1280, ActualHeight / 720);
            var center = new Point(ActualWidth / 2 + (clock.X + clock.Width / 2 - 640) * scale,
                ActualHeight / 2 + (clock.Y + clock.Height / 2 - 360) * scale);
            dc.PushOpacity(_pulse * .78);
            dc.DrawEllipse(_halo, null, center, (clock.Width * .78 + 45 * _pulse) * scale,
                (clock.Height * .85 + 18 * _pulse) * scale);
            dc.Pop();
        }
        if (!_plan.PointerTrail) return;
        foreach (var ember in _embers)
        {
            if (ember.Life <= 0) continue;
            var p = ember.Point;
            var radius = ember.Radius * ember.Life * (1 + .48*_pulse);
            dc.PushOpacity(ember.Life * ember.Life);
            if (_plan.Options.TrailStyle == TrailMode.Aurora)
            {
                var h = radius * 10;
                var wave = Math.Sin(ember.Life*5 + p.X*.012) * h * .6;
                dc.DrawEllipse(_cyan,null,new Point(p.X,p.Y+wave),h*.62,h*1.6);
                dc.DrawEllipse(_violet,null,new Point(p.X,p.Y+wave+h),h*.76,h*1.3);
                dc.Pop();
                continue;
            }
            if (_plan.Options.TrailStyle == TrailMode.Snow)
            {
                dc.DrawEllipse(_cyan,null,p,radius*4,radius*4);
                for (int j=0;j<6;j++)
                {
                    var a = j*Math.PI/3+ember.Life;
                    var arm = new Vector(Math.Cos(a),Math.Sin(a)) * (radius*3);
                    dc.DrawLine(_snow,p,p+arm);
                    var side = new Vector(-arm.Y,arm.X)*.16;
                    dc.DrawLine(_snow,p+arm*.71,p+arm*.52+side);
                    dc.DrawLine(_snow,p+arm*.71,p+arm*.52-side);
                }
                dc.Pop();
                continue;
            }
            dc.DrawEllipse(_halo, null, p, radius * 5, radius * 5);
            dc.DrawEllipse(_spark, null, p, radius, radius);
            if (ember.Radius > 2)
            {
                dc.DrawLine(_ray, new Point(p.X - radius * 3, p.Y), new Point(p.X + radius * 3, p.Y));
                dc.DrawLine(_ray, new Point(p.X, p.Y - radius * 3), new Point(p.X, p.Y + radius * 3));
            }
            dc.Pop();
        }
    }
}
