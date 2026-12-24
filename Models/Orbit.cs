using System.Globalization;

namespace NovogodniyRabochiyStol.Models;

public sealed record OrbitKey(double At, double X, double Y, double Scale, double Angle, double Alpha)
{
    internal static double Range(double v, double lo, double hi) => double.IsFinite(v) ? Math.Clamp(v,lo,hi) : lo;
    public OrbitKey Clean() => new(Range(At,0,1),Range(X,-640,640),Range(Y,-360,360),
        Range(Scale,.25,2),Range(Angle,-180,180),Range(Alpha,0,1));
    public static OrbitKey Neutral => new(0,0,0,1,0,1);
}

public sealed record OrbitPanel(string Mode, string Title, string Value, double X, double Y, double Size, string Color)
{
    internal static readonly string[] Modes = ["note","event","world","calendar","days","week","focus","wish","moon","agenda","tasks","year"];
    internal static string CleanString(string? value, int n) => new string((value ?? "").Where(c=>!char.IsControl(c) && !char.IsSurrogate(c)).Take(n).ToArray());
    public OrbitPanel Clean() => new(Modes.Contains(Mode) ? Mode : "note", CleanString(Title,40),CleanString(Value,96),
        OrbitKey.Range(X,0,1280),OrbitKey.Range(Y,0,720),OrbitKey.Range(Size,14,48),
        WidgetSpec.IsColor(Color) ? Color : "#FFFFFF");

    public string Read(DateTimeOffset now)
    {
        var local = now.DateTime;
        var ru = CultureInfo.GetCultureInfo("ru-RU");
        static string Timer(double seconds)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0,Math.Ceiling(seconds)));
            return (t.Days > 0 ? t.Days+" д  " : "") + t.ToString(@"hh\:mm\:ss",CultureInfo.InvariantCulture);
        }
        switch (Mode)
        {
            case "world":
                if (!int.TryParse(Value, NumberStyles.Integer,CultureInfo.InvariantCulture,out int minutes) || minutes is < -720 or > 840) return "UTC ?";
                return now.ToOffset(TimeSpan.FromMinutes(minutes)).ToString("HH:mm:ss",CultureInfo.InvariantCulture);
            case "event":
            case "days":
                if (!DateTimeOffset.TryParseExact(Value,"yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var target)) return "Укажите дату";
                if (Mode=="days") return (int)Math.Floor((now-target).TotalDays)+" д";
                return target<=now ? "Событие наступило" : Timer((target-now).TotalSeconds);
            case "calendar": return local.ToString("ddd, d MMMM yyyy",ru);
            case "week": return "Неделя "+ISOWeek.GetWeekOfYear(local)+"  ·  "+local.ToString("dddd",ru);
            case "year": return local.Year+"   ·   "+Math.Floor((local.DayOfYear-1+local.TimeOfDay.TotalDays)*100/(DateTime.IsLeapYear(local.Year)?366:365))+" %";
            case "wish":
                string[] wishes=["Замечай хорошее","Позвони близким","Загадай желание","Время для себя","Поделись теплом","Начни с малого","Сохрани этот миг"];
                return wishes[local.DayOfYear%wishes.Length];
            case "focus":
                var seconds=local.Minute%30*60+local.Second;
                return (seconds<1500?"Фокус   ":"Отдых   ")+TimeSpan.FromSeconds((seconds<1500?1500:1800)-seconds).ToString(@"mm\:ss");
            case "moon":
                var phase=(now-new DateTimeOffset(2000,1,6,18,14,0,TimeSpan.Zero)).TotalDays/29.53058867;
                return "Луна   ≈ "+Math.Round(50-50*Math.Cos(phase*2*Math.PI),MidpointRounding.AwayFromZero)+" %";
            case "agenda":
                return Value.Split('|').Select(s=>s.Trim()).Where(s=>s.Length>5 &&
                    TimeSpan.TryParseExact(s[..5],@"hh\:mm",CultureInfo.InvariantCulture,out var at) && at>=local.TimeOfDay)
                    .OrderBy(s=>s,StringComparer.Ordinal).FirstOrDefault() ?? "На сегодня всё";
            default: return Value;
        }
    }
}

public sealed record OrbitScore
{
    public bool Enabled {get;init;}
    public string Color {get;init;}="#FFE1A6";
    public int Period {get;init;}=12;
    public double[][] Paths {get;init;}=[];
    public OrbitKey[] Keys {get;init;}=[];
    public OrbitPanel[] Panels {get;init;}=[];
    public OrbitScore Clean() => this with
    {
        Color=WidgetSpec.IsColor(Color)?Color:"#FFE1A6", Period=Math.Clamp(Period,4,90),
        Paths=(Paths??[]).OfType<double[]>().Where(p=>p.Length>=4).Take(12)
            .Select(p=>p.Take(Math.Min(p.Length/2,80)*2).Select((v,i)=>OrbitKey.Range(v,0,i%2==0?1280:720)).ToArray()).ToArray(),
        Keys=(Keys??[]).OfType<OrbitKey>().Take(30).Select(k=>k.Clean()).GroupBy(k=>k.At).Select(g=>g.Last()).OrderBy(k=>k.At).ToArray(),
        Panels=(Panels??[]).OfType<OrbitPanel>().Take(16).Select(p=>p.Clean()).ToArray()
    };

    public OrbitKey Sample(double t)
    {
        if (Keys.Length==0) return OrbitKey.Neutral;
        if(t<=Keys[0].At) return Keys[0];
        for(int i=1;i<Keys.Length;i++)
        {
            var b=Keys[i];
            if(t>b.At) continue;
            var a=Keys[i-1];
            double d=(t-a.At)/(b.At-a.At);
            double f=d*d*(3-2*d);
            double L(double x,double y)=>x+(y-x)*f;
            return new(t,L(a.X,b.X),L(a.Y,b.Y),L(a.Scale,b.Scale),L(a.Angle,b.Angle),L(a.Alpha,b.Alpha));
        }
        return Keys[^1];
    }
}
