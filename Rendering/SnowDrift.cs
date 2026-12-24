using System.Windows;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Rendering;

public sealed class SnowDrift : ISnowCollision
{
    private sealed class Ledge
    {
        public readonly double[] Depth = new double[128];
        public double Left, Top, Width;
        public string Id = "";
        public int Bins;
    }
    private readonly Ledge[] _ledges = Enumerable.Range(0,65).Select(_ => new Ledge()).ToArray();
    private double _unit;
    private int _count;
    private Point? _last;
    private Vector _velocity;
    public void Clear()
    {
        _count = 0;
        _last = null;
        _velocity = default;
        foreach (var ledge in _ledges) { ledge.Id = ""; Array.Clear(ledge.Depth); }
    }

    public void Prepare(double width,double height,SceneViewModel scene,double dt,Point? point)
    {
        _unit = Math.Min(width/1280,height/720);
        _velocity *= Math.Exp(-dt*7);
        if (point is Point p && _last is Point last)
        {
            var d = p-last;
            if (d.Length > 240 * _unit) d = default;
            _velocity += d*4;
            if (_velocity.Length > 440*_unit) _velocity *= 440*_unit/_velocity.Length;
        }
        _last = point;
        int previous = _count;
        _count = 0;
        if (scene.Plan?.Options.Banks != true) return;
        void Add(string id, double x, double y, double span)
        {
            var shelf = _ledges[_count++];
            if (shelf.Id != id || _count > previous) Array.Clear(shelf.Depth);
            shelf.Id = id;
            shelf.Left = x;
            shelf.Top = y;
            shelf.Width = span;
            shelf.Bins = Math.Clamp((int)(span/(10*_unit)),3,128);
            for (int i=0;i<shelf.Bins;i++) shelf.Depth[i] = Math.Max(0,shelf.Depth[i]-dt*.025);
        }
        Add("floor",0,height,width);
        foreach (var w in scene.Widgets)
        {
            if (_count == _ledges.Length) break;
            if (!w.Rendered || w.IsOrnament || w.IsImage) continue;
            Add(w.Id, width/2+(w.X+w.Motion.X-640+7)*_unit,height/2+(w.Y+w.Motion.Y-360+4)*_unit,(w.Width-14)*_unit);
        }
    }

    public static double Force(double distance,double radius) => Math.Pow(Math.Clamp(1-distance/radius,0,1),2);

    public bool Land(ref SnowEngine.Flake f,double previousY,double seconds)
    {
        if (_last is Point p)
        {
            var offset = new Point(f.X,f.Y)-p;
            double push = Force(offset.Length,165*_unit)*seconds;
            f.X += (_velocity.X*3 + offset.X*4)*push;
            f.Y += (_velocity.Y*1.6 - _velocity.Length*.6)*push;
        }
        for (int i=0;i<_count;i++)
        {
            var b = _ledges[i];
            if (f.X < b.Left || f.X >= b.Left + b.Width) continue;
            var col = Math.Min(b.Bins-1,(int)((f.X-b.Left)/b.Width*b.Bins));
            var top = b.Top - b.Depth[col]*_unit;
            if (previousY > top || f.Y < top) continue;
            for (int j=Math.Max(0,col-2);j<=Math.Min(b.Bins-1,col+2);j++)
                b.Depth[j] = Math.Min(i == 0 ? 20 : 8, b.Depth[j]+f.Radius*(.56-.17*Math.Abs(j-col)));
            return true;
        }
        return false;
    }

    public void Paint(System.Windows.Media.DrawingContext dc,System.Windows.Media.Brush snow)
    {
        for (int i=0;i<_count;i++)
        {
            var b = _ledges[i];
            var step = b.Width/b.Bins;
            for (int j=0;j<b.Bins;j++)
            {
                var h = b.Depth[j]*_unit;
                if (h < .2*_unit) continue;
                dc.DrawEllipse(snow,null,new Point(b.Left+(j+.5)*step,b.Top),step*1.25,h);
            }
        }
    }
}
