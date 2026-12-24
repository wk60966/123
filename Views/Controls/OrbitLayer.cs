using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class OrbitLayer : FrameworkElement
{
    public static readonly DependencyProperty ScoreProperty=DependencyProperty.Register(nameof(Score),typeof(OrbitScore),typeof(OrbitLayer),new PropertyMetadata(null,Changed));
    public static readonly DependencyProperty PausedProperty=DependencyProperty.Register(nameof(Paused),typeof(bool),typeof(OrbitLayer),new PropertyMetadata(false,Changed));
    public static readonly DependencyProperty StationaryProperty=DependencyProperty.Register(nameof(Stationary),typeof(bool),typeof(OrbitLayer),new PropertyMetadata(false,Changed));
    public static readonly DependencyProperty PosterProperty=DependencyProperty.Register(nameof(Poster),typeof(bool),typeof(OrbitLayer),new PropertyMetadata(false,Changed));
    public OrbitScore? Score { get => (OrbitScore?)GetValue(ScoreProperty); set => SetValue(ScoreProperty,value); }
    public bool Paused {get=>(bool)GetValue(PausedProperty); set=>SetValue(PausedProperty,value);}
    public bool Stationary {get=>(bool)GetValue(StationaryProperty); set=>SetValue(StationaryProperty,value);}
    public bool Poster {get=>(bool)GetValue(PosterProperty); set=>SetValue(PosterProperty,value);}
    private readonly DispatcherTimer _timer=new(DispatcherPriority.Background);
    private readonly Stopwatch _time=new();
    private readonly Dictionary<string,SolidColorBrush> _colors=new();
    private readonly Dictionary<(string,double,string),FormattedText> _text=new();
    private readonly Typeface _face=new("Segoe UI");
    private Pen? _line;
    private readonly SolidColorBrush _base=new(Color.FromArgb(155,6,19,37));
    private readonly RadialGradientBrush _flare=new(Colors.White,Colors.Transparent);

    public OrbitLayer()
    {
        IsHitTestVisible=false;
        ClipToBounds=true;
        Loaded+=(_,_)=>Sync();
        Unloaded+=(_,_)=>{_timer.Stop();_time.Stop();_text.Clear();};
        IsVisibleChanged+=(_,_)=>Sync();
        _timer.Tick+=(_,_)=>InvalidateVisual();
    }

    private static void Changed(DependencyObject d,DependencyPropertyChangedEventArgs e)
    {
        var layer=(OrbitLayer)d;
        if(e.Property==ScoreProperty)
        {
            layer._line=null;layer._colors.Clear();
            layer._text.Clear();
            layer._time.Reset();
        }
        layer.Sync();
    }
    private void Sync()
    {
        _timer.Stop();_time.Stop();InvalidateVisual();
        if (!IsLoaded || !IsVisible || Paused || Poster || Score is not { Enabled:true } score) return;
        bool motion=!Stationary && score.Paths.Length>0;
        if(motion) _time.Start();
        if(motion||score.Panels.Length>0)
        {
            _timer.Interval=TimeSpan.FromMilliseconds(motion ? 34 : 500);
            _timer.Start();
        }
    }
    private Brush Tint(string code)
    {
        if (!_colors.TryGetValue(code,out var brush))
        {
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(code)!);
            brush.Freeze();
            _colors[code]=brush;
        }
        return brush;
    }
    private void Caption(DrawingContext dc,string text,double size,string color,double x,double y)
    {
        if(text.Length==0)return;
        if(_text.Count>96)_text.Clear();
        var key=(text,size,color);
        if(!_text.TryGetValue(key,out var ft))
        {
            ft=new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,_face,size,Tint(color),VisualTreeHelper.GetDpi(this).PixelsPerDip)
                {MaxTextWidth=356,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
            _text[key]=ft;
        }
        dc.DrawText(ft,new Point(x-ft.Width/2,y-ft.Height/2));
    }

    private void Month(DrawingContext dc, OrbitPanel tile,DateTime today)
    {
        double x=Math.Clamp(tile.X,192,1088),y=Math.Clamp(tile.Y,145,575);
        var first=new DateTime(today.Year,today.Month,1);
        int start=((int)first.DayOfWeek+6)%7;
        dc.DrawRoundedRectangle(_base,null,new Rect(x-170,y-141,340,282),18,18);
        Caption(dc,first.ToString("MMMM yyyy",CultureInfo.GetCultureInfo("ru-RU")),22,tile.Color,x,y-112);
        string[] labels=["Пн","Вт","Ср","Чт","Пт","Сб","Вс"];
        for(int i=0;i<7;i++)Caption(dc,labels[i],14,tile.Color,x+(i-3)*43,y-77);
        for(int d=1;d<=DateTime.DaysInMonth(today.Year,today.Month);d++)
        {
            int idx=d-1+start;
            var center=new Point(x+(idx%7-3)*43,y-43+idx/7*31);
            if(today.Day==d)dc.DrawEllipse(Brushes.LightCyan,null,center,15,15);
            Caption(dc,d.ToString(CultureInfo.InvariantCulture),17,today.Day==d?"#061426":tile.Color,center.X,center.Y);
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        if(Score is not {Enabled:true} score || ActualWidth<=0 || ActualHeight<=0)return;
        double t=Stationary||Poster?0:_time.Elapsed.TotalSeconds/score.Period%1;
        var a=score.Sample(t);
        var tint=Tint(score.Color);
        dc.PushOpacity(a.Alpha);
        dc.PushTransform(new TranslateTransform(a.X,a.Y));
        dc.PushTransform(new RotateTransform(a.Angle,640,360));
        dc.PushTransform(new ScaleTransform(a.Scale,a.Scale,640,360));
        _line??=new Pen(tint,1.2);
        foreach(var path in score.Paths)
        {
            int n=path.Length/2;
            if(n<2)continue;
            double head=t*(n-1);
            for(int i=0;i<n;i++)
            {
                var point=new Point(path[2*i],path[2*i+1]);
                if(i>0)
                {
                    dc.PushOpacity(.62);
                    dc.DrawLine(_line,new Point(path[2*i-2],path[2*i-1]),point);
                    dc.Pop();
                }
                double light=Stationary||Poster ? 0 : Math.Max(0,1-Math.Abs(head-i)/2);
                var radius=2+light*3;
                dc.DrawEllipse(tint,null,point,radius,radius);
                dc.PushOpacity(.35+light*.45);
                dc.DrawEllipse(_flare,null,point,radius*4,radius*4);
                dc.Pop();
            }
            if(!Stationary&&!Poster)
            {
                int i=Math.Min(n-2,(int)head)*2;
                double f=head-i/2;
                var p=new Point(path[i]+(path[i+2]-path[i])*f,path[i+1]+(path[i+3]-path[i+1])*f);
                dc.DrawEllipse(_flare,null,p,17,17);
                dc.DrawEllipse(Brushes.White,null,p,3,3);
            }
        }
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        var now=DateTimeOffset.Now;
        foreach(var tile in score.Panels)
        {
            if(tile.Mode=="calendar" && !Poster)
            {
                Month(dc,tile,now.Date);
                continue;
            }
            if(Poster && tile.Mode is not ("note" or "tasks"))continue;
            var x=Math.Clamp(tile.X,192,1088);
            var y=Math.Clamp(tile.Y,60,660);
            dc.DrawRoundedRectangle(_base,null,new Rect(x-190,y-55,380,110),16,16);
            Caption(dc,tile.Title,15,tile.Color,x,y-27);
            Caption(dc,tile.Read(now),tile.Size,tile.Color,x,y+11);
        }
    }
}
