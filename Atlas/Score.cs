namespace Polaris.Atlas;

public readonly record struct Pose(double X, double Y, double Scale, double Angle, double Opacity)
{
    internal static double Limit(double n,double a,double b,double fallback) =>
        double.IsFinite(n) ? Math.Clamp(n,a,b) : fallback;
    public Pose Clean()=>new(Limit(X,0,1280,640),Limit(Y,0,720,360),Limit(Scale,.1,6,1),
        Limit(Angle,-720,720,0),Limit(Opacity,0,1,1));
    public Pose Mix(Pose end,double t)
    {
        double L(double a,double b)=>a+(b-a)*t;
        return new(L(X,end.X),L(Y,end.Y),L(Scale,end.Scale),L(Angle,end.Angle),L(Opacity,end.Opacity));
    }
}
public sealed record Key(double Time,Pose Value);
public sealed record Track
{
    public int Art {get;init;}=7;
    public bool Active {get;init;}=true;
    public bool Locked {get;init;}
    public string Name {get;init;}="";
    public string Caption {get;init;}="Загадай желание";
    public string Ink {get;init;}="#FFE4AD";
    public string Rim {get;init;}="#8CE8F2";
    public int Speed {get;init;}=12;
    public double Shift {get;init;}
    public int Ease {get;init;}=1;
    public int Depth {get;init;}
    public int Amount {get;init;}=12;
    public int Seed {get;init;}=7;
    public int From {get;init;}
    public int Until {get;init;}
    public Key[] Keys {get;init;}=[new(0,new(640,360,1,0,1))];

    public static bool ColorOk(string? s)=>s is { Length:7 } && s[0]=='#' && s.Skip(1).All(Uri.IsHexDigit);
    static string Safe(string? s,int size)=>new((s??"").Where(c=>!char.IsControl(c)&&!char.IsSurrogate(c)).Take(size).ToArray());
    public Track Clean()
    {
        var keys=(Keys??[]).OfType<Key>().Take(24)
            .Select(k=>new Key(Pose.Limit(k.Time,0,1,0),k.Value.Clean()))
            .GroupBy(k=>k.Time).Select(g=>g.Last()).OrderBy(k=>k.Time).ToArray();
        return this with {Keys=keys.Length==0?[new(0,new(640,360,1,0,1))]:keys,
            Name=Safe(Name,36),Caption=Safe(Caption,64), Ink=ColorOk(Ink)?Ink:"#FFE4AD",
            Rim=ColorOk(Rim)?Rim:"#8CE8F2",Speed=Math.Clamp(Speed,2,180),Shift=Pose.Limit(Shift,0,1,0),
            Ease=Math.Clamp(Ease,0,4),Depth=Math.Clamp(Depth,-90,90),Amount=Math.Clamp(Amount,2,28),
            Seed=Math.Clamp(Seed,0,9999),From=Math.Clamp(From,0,1439),Until=Math.Clamp(Until,0,1439)};
    }
    public bool VisibleAt(DateTime now)
    {
        var m=now.Hour*60+now.Minute;
        return Active && (From==Until || (From<Until ? m>=From&&m<Until : m>=From||m<Until));
    }
    public Pose Sample(double t)
    {
        if(t<=Keys[0].Time)return Keys[0].Value;
        for(int i=1;i<Keys.Length;i++)
        {
            var a=Keys[i-1];var b=Keys[i];
            if(t>b.Time)continue;
            var u=(t-a.Time)/(b.Time-a.Time);
            var f=Ease switch{1=>u*u*(3-2*u),2=>1-Math.Pow(1-u,3),3=>.5-.5*Math.Cos(Math.PI*u),
                4=>u<1?0:1,_=>u};
            return a.Value.Mix(b.Value,f);
        }
        return Keys[^1].Value;
    }
}
public sealed record Film
{
    public bool Enabled {get;init;}=true;
    public Track[] Tracks {get;init;}=[];
    public Film Clean()=>this with {Tracks=(Tracks??[]).OfType<Track>().Where(t=>Gallery.Lookup.ContainsKey(t.Art))
        .Take(16).Select(t=>t.Clean()).ToArray()};
}

public interface ICanvas
{
    void Start(Pose pose);
    void End();
    void Line(double x,double y,double x2,double y2,double width,int ink,double alpha);
    void Oval(double x,double y,double rx,double ry,int ink,double alpha,double stroke);
    void Label(string text,double x,double y,double size,int ink,double alpha);
}
public sealed record Motif(int Id,string Category,string Title,Action<Pen> Draw);

public sealed class Pen
{
    private readonly ICanvas _sink;
    public DateTime Now {get;private set;}
    public double T {get;private set;}
    public double A=>Math.Tau*T;
    public int N {get;private set;}
    public string Text {get;private set;}="";
    private int _seed;
    public Pen(ICanvas sink)=>_sink=sink;
    public void Render(Track item,DateTime now,double seconds,double mouseX=0,double mouseY=0,bool inspect=false)
    {
        if(!item.Active || (!inspect && !item.VisibleAt(now)) || !Gallery.Lookup.TryGetValue(item.Art,out var art))return;
        Now=now;N=item.Amount;Text=item.Caption;_seed=item.Seed;
        T=seconds/item.Speed+item.Shift;
        T-=Math.Floor(T);
        var p=item.Sample(T);
        if(p.Opacity<=0)return;
        _sink.Start(p with{X=p.X+mouseX*item.Depth,Y=p.Y+mouseY*item.Depth});
        try { art.Draw(this); } finally {_sink.End();}
    }
    public double R(int i)
    {
        uint a=unchecked((uint)(i*7919+_seed*15485863+1));
        a=unchecked((a^(a>>16))*0x7feb352d);a=unchecked((a^(a>>15))*0x846ca68b);
        return (a^(a>>16))/4294967296.0;
    }
    public void L(double x,double y,double u,double v,double w=2,int ink=0,double a=1)
        =>_sink.Line(x,y,u,v,w,ink,Math.Clamp(a,0,1));
    public void O(double x,double y,double r,int ink=0,double a=1)=>E(x,y,r,r,ink,a);
    public void E(double x,double y,double rx,double ry,int ink=0,double a=1,double w=0)
        =>_sink.Oval(x,y,Math.Abs(rx),Math.Abs(ry),ink,Math.Clamp(a,0,1),w);
    public void S(string s,double x,double y,double size=18,int ink=0,double a=1)
        =>_sink.Label(s,x,y,size,ink,Math.Clamp(a,0,1));
    public void Spark(double x,double y,double r,int c=0,double alpha=1)
    {
        O(x,y,r*1.6,c,.08*alpha);O(x,y,r*.68,c,.22*alpha);
        L(x-r,y,x+r,y,1,c,alpha);L(x,y-r*1.3,x,y+r*1.3,1,c,alpha);O(x,y,r*.24,2,alpha);
    }
    public void Ray(double x,double y,double t,double r1,double r2,double w=2,int c=0,double a=1)
        =>L(x+Math.Cos(t)*r1,y+Math.Sin(t)*r1,x+Math.Cos(t)*r2,y+Math.Sin(t)*r2,w,c,a);
    public void Arc(double x,double y,double radius,double start,double span,double width,int color=0,double a=1)
    {
        int n=Math.Max(1,(int)Math.Ceiling(Math.Abs(span)*10));
        for(int i=0;i<n;i++)
        {
            var t=start+span*i/n; var u=t+span/n;
            L(x+radius*Math.Cos(t),y+radius*Math.Sin(t),x+radius*Math.Cos(u),y+radius*Math.Sin(u),width,color,a);
        }
    }
    public void Tree(double x,double y,double h,int c)
    {
        L(x,y,x,y-h,h*.036,c);
        for(int i=1;i<=8;i++)
        {
            var u=y-h+h*i*.09;var r=h*i*.035;
            L(x-r,u+h*.14,x,u,h*.055,c);L(x,u,x+r,u+h*.14,h*.055,c);
        }
    }
}
