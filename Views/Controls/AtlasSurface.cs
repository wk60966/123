using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using global::Polaris.Atlas;
using Stroke = System.Windows.Media.Pen;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class AtlasSurface : FrameworkElement, ICanvas
{
    static DependencyProperty Property(string name,Type type,object? initial) =>
        DependencyProperty.Register(name,type,typeof(AtlasSurface),new PropertyMetadata(initial,(o,e)=>((AtlasSurface)o).Sync()));
    public static readonly DependencyProperty MovieProperty=Property(nameof(Movie),typeof(Film),null);
    public static readonly DependencyProperty PausedProperty=Property(nameof(Paused),typeof(bool),false);
    public static readonly DependencyProperty StillProperty=Property(nameof(Still),typeof(bool),false);
    public static readonly DependencyProperty PermanentProperty=Property(nameof(Permanent),typeof(bool),false);
    public Film? Movie {get=>(Film?)GetValue(MovieProperty);set=>SetValue(MovieProperty,value);}
    public bool Paused {get=>(bool)GetValue(PausedProperty);set=>SetValue(PausedProperty,value);}
    public bool Still {get=>(bool)GetValue(StillProperty);set=>SetValue(StillProperty,value);}
    public bool Permanent {get=>(bool)GetValue(PermanentProperty);set=>SetValue(PermanentProperty,value);}
    public double? Seek {get;set;}
    public double FrameSeconds=>Seek??(Still?0:_time.Elapsed.TotalSeconds);
    public bool Inspect {get;set;}
    private readonly DispatcherTimer _tick=new(DispatcherPriority.Background);
    private readonly Stopwatch _time=new();
    private readonly global::Polaris.Atlas.Pen _p;
    private readonly Dictionary<(string,int),SolidColorBrush> _brushes=[];
    private readonly Dictionary<(Brush,double),Stroke> _strokes=[];
    private readonly Dictionary<(string,double,Brush,double),FormattedText> _text=[];
    private readonly Typeface _font=new("Segoe UI Semibold");
    private readonly string[] _palette=["#FFFFFF","#FFFFFF","#FFFFFF","#08172C"];
    private DrawingContext _dc=null!;
    private double _dx,_dy;
    public AtlasSurface()
    {
        _p=new(this);
        IsHitTestVisible=false;
        ClipToBounds=true;
        Loaded+=(_,_)=>Sync();
        IsVisibleChanged+=(_,_)=>Sync();
        Unloaded+=(_,_)=>{_tick.Stop();_time.Stop();ResetCache();};
        _tick.Tick+=(_,_)=>InvalidateVisual();
    }
    private void ResetCache(){_brushes.Clear();_strokes.Clear();_text.Clear();}
    private void Sync()
    {
        _tick.Stop();_time.Stop();InvalidateVisual();
        if(!IsLoaded || !IsVisible || Paused || Permanent || Movie is not {Enabled:true, Tracks.Length:>0})return;
        if(!Still)_time.Start();
        _tick.Interval=TimeSpan.FromMilliseconds(Still?1000:34);
        _tick.Start();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(Movie is not {Enabled:true} film || Permanent || film.Tracks.Length==0)return;
        if(_brushes.Count>2048 || _strokes.Count>4096)ResetCache();
        if(_text.Count>200)_text.Clear();
        var now=DateTime.Now;
        if(!Still && !Paused && IsLoaded && film.Tracks.Any(t=>t.Depth!=0))
        {
            var mouse=System.Windows.Input.Mouse.GetPosition(this);
            _dx+=.12*(Math.Clamp(mouse.X/640-1,-1,1)-_dx);
            _dy+=.12*(Math.Clamp(mouse.Y/360-1,-1,1)-_dy);
        }
        _dc=dc;
        try
        {
            foreach(var t in film.Tracks)
            {
                _palette[0]=t.Ink;_palette[1]=t.Rim;
                _p.Render(t,now,Seek??(Still?0:_time.Elapsed.TotalSeconds),Still?0:_dx,Still?0:_dy,Inspect);
            }
        }
        finally {_dc=null!;}
    }
    private Brush Ink(int c,double a)
    {
        int alpha=(int)Math.Round(a*63);
        var key=(_palette[c],alpha);
        if(!_brushes.TryGetValue(key,out var brush))
        {
            var color=(Color)ColorConverter.ConvertFromString(key.Item1)!;
            color.A=(byte)(alpha*255/63);
            brush=new(color);brush.Freeze();_brushes[key]=brush;
        }
        return brush;
    }
    private Stroke Tip(double w,int c,double a)
    {
        var key=(Ink(c,a),Math.Max(.25,Math.Round(w*4)/4));
        if(!_strokes.TryGetValue(key,out var pen))
        {
            pen=new(key.Item1,key.Item2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            pen.Freeze();_strokes[key]=pen;
        }
        return pen;
    }
    void ICanvas.Start(Pose v)
    {
        var m=Matrix.Identity;m.Scale(v.Scale,v.Scale);m.Rotate(v.Angle);m.Translate(v.X,v.Y);
        _dc.PushTransform(new MatrixTransform(m));_dc.PushOpacity(v.Opacity);
    }
    void ICanvas.End(){_dc.Pop();_dc.Pop();}
    void ICanvas.Line(double x,double y,double u,double v,double w,int c,double a)=>_dc.DrawLine(Tip(w,c,a),new(x,y),new(u,v));
    void ICanvas.Oval(double x,double y,double rx,double ry,int c,double a,double w)=>
        _dc.DrawEllipse(w==0?Ink(c,a):null,w==0?null:Tip(w,c,a),new(x,y),rx,ry);
    void ICanvas.Label(string s,double x,double y,double size,int c,double a)
    {
        if(s.Length==0)return;
        var k=(s,size,Ink(c,a),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        if(!_text.TryGetValue(k,out var ft))
        {
            ft=new(s,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,_font,size,k.Item3,k.Item4);
            _text[k]=ft;
        }
        _dc.DrawText(ft,new(x-ft.Width/2,y-ft.Height/2));
    }
}
