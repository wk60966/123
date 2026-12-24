using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Views.Controls;

internal sealed class ForestLight : FrameworkElement
{
    private static readonly Lazy<DrawingGroup> Fir = new(BuildTree);
    private static readonly Lazy<DrawingGroup> Shafts = new(BuildRays);
    private readonly Brush _gold = new RadialGradientBrush(Color.FromArgb(207,255,225,161),Colors.Transparent);
    private readonly Brush _mint = new RadialGradientBrush(Color.FromArgb(95,124,251,242),Color.FromArgb(0,49,221,255));
    private double _clock, _pulse, _warmth;
    private ScenePlan? _plan;
    public void Configure(ScenePlan? plan)
    {
        _plan = plan;
        if (plan?.CanMove != true) _clock = _pulse = 0;
        InvalidateVisual();
    }

    public void Tick(double step, double pulse, double warmth)
    {
        _clock += step;
        _pulse = pulse;
        _warmth = warmth;
        InvalidateVisual();
    }

    private static DrawingGroup BuildTree()
    {
        var result = new DrawingGroup();
        var rng = new Random(2312);
        var pens = new[] { new Pen(new SolidColorBrush(Color.FromRgb(11,43,47)),2.9),
            new Pen(new SolidColorBrush(Color.FromRgb(20,77,73)),2.2),
            new Pen(new SolidColorBrush(Color.FromRgb(58,113,102)),1.6),
            new Pen(new SolidColorBrush(Color.FromRgb(161,208,210)),1.1) };
        using (var d = result.Open())
        {
            d.DrawLine(new Pen(Brushes.SaddleBrown,8),new Point(0,20),new Point(0,330));
            for (int level=14;level>=0;level--)
            for (int b=0;b<11;b++)
            {
                double y = 12+level*19+rng.NextDouble()*12;
                double sign = b%2==0 ? 1 : -1;
                double width = (16+level*6.6)*(.32+rng.NextDouble()*.68);
                var a = new Point(0,y);
                var end = new Point(sign*width,y+22+width*.29);
                d.DrawLine(pens[0],a,end);
                for (int j=0;j<21;j++)
                {
                    var p = a+(end-a)*(j/21d);
                    var length = (8+rng.NextDouble()*13)*(1-j*.023);
                    var delta = new Vector(sign*length, (rng.NextDouble()-.45)*length*1.35);
                    d.DrawLine(pens[rng.Next(3)],p,p+delta);
                    if (j%3==0) d.DrawLine(pens[3],p+delta*.7,p+delta);
                }
            }
        }
        result.Freeze();
        return result;
    }

    private static DrawingGroup BuildRays()
    {
        var group = new DrawingGroup();
        using (var d = group.Open())
        {
            for (int i=0;i<8;i++)
            {
                var gradient = new LinearGradientBrush { StartPoint=new Point(.5,0), EndPoint=new Point(.5,1) };
                gradient.GradientStops.Add(new GradientStop(Color.FromArgb(47,255,251,215),0));
                gradient.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,239,195),1));
                var beam = new StreamGeometry();
                using (var c = beam.Open())
                {
                    double x = i*62;
                    c.BeginFigure(new Point(120+i*14,-15),true,true);
                    c.LineTo(new Point(128+i*14,-15),true,false);
                    c.LineTo(new Point(x+65,470),true,false);
                    c.LineTo(new Point(x,470),true,false);
                }
                d.DrawGeometry(gradient,null,beam);
            }
        }
        group.Freeze();
        return group;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_plan is not { Forest: true } p || ActualWidth < 1 || ActualHeight < 1) return;
        var unit = Math.Min(ActualWidth/1280,ActualHeight/720);
        dc.PushTransform(new TranslateTransform(p.Classic ? 0 : ActualWidth,0));
        dc.PushTransform(new ScaleTransform(p.Classic ? unit : -unit,unit));
        if (p.Options.Rays)
        {
            dc.PushTransform(new RotateTransform(2.4*Math.Sin(_clock*.28),160,0));
            dc.PushOpacity(.62-.35*_warmth);
            dc.DrawDrawing(Shafts.Value);
            dc.Pop();
            dc.Pop();
        }
        if (p.Options.Lens)
        {
            for (int i=0;i<14;i++)
            {
                double radius = 14+(i*79)%35;
                var center = new Point((i*177)%1280+11*Math.Sin(_clock*.23+i),(i*83)%720+15*Math.Cos(_clock*.35+i));
                dc.PushOpacity(.085+.055*Math.Cos(i+_clock*.67)+.10*_pulse);
                dc.DrawEllipse(i%2==0 ? _gold : _mint,null,center,radius,radius);
                dc.Pop();
            }
        }
        if (p.Options.Tree)
        {
            dc.PushTransform(new TranslateTransform(92,ActualHeight/unit-303));
            dc.PushTransform(new RotateTransform(.46*Math.Sin(.69*_clock),0,306));
            dc.DrawDrawing(Fir.Value);
            for (int i=0;i<37;i++)
            {
                double y = 12 + i*7.9;
                var at = new Point(Math.Sin(i*2.39)*(y*.29),y);
                var light = .55+.17*Math.Sin(i+_clock*1.7)+.22*_warmth+.18*_pulse;
                dc.PushOpacity(Math.Clamp(light,0,1));
                dc.DrawEllipse(i%4==0 ? _mint : _gold,null,at,12,12);
                dc.DrawEllipse(Brushes.Cornsilk,null,at,1.8,1.8);
                dc.Pop();
            }
            dc.DrawEllipse(_gold,null,new Point(0,9),28,28);
            dc.DrawEllipse(Brushes.AntiqueWhite,null,new Point(0,9),2,8);
            dc.DrawEllipse(Brushes.AntiqueWhite,null,new Point(0,9),8,2);
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
}
