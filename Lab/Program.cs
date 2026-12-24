using Polaris.Atlas;
using System.Text.Json;
using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var level=Gallery.List.Last().Id;
if (args.Length>0 && int.Parse(args[0])!=level)throw new Exception("Stale assembly");
if(!Gallery.List.Select(x=>x.Id).SequenceEqual(Enumerable.Range(7,level-6)))throw new Exception("Sequence");
var canvas=new Probe();
var pen=new Pen(canvas);
var seen=new HashSet<string>();
var stamp=new DateTime(2026,12,24,16,30,20,123);
foreach(var art in Gallery.List)
{
    var model=new Track{Art=art.Id,From=1260,Until=360,Keys=[new(0,new(30,40,.5,20,1)),new(1,new(350,150,1,0,.8))]};
    if(model.VisibleAt(stamp)||!model.VisibleAt(stamp.Date)||model.VisibleAt(stamp.Date.AddHours(6)))throw new Exception("Midnight");
    if(model.Sample(.5).X!=190)throw new Exception("Interpolation");
    var data=JsonSerializer.Serialize(new Film{Tracks=[model]});
    var clean=JsonSerializer.Deserialize<Film>(data)!.Clean();
    if(data!=JsonSerializer.Serialize(clean))throw new Exception("Import "+art.Title);
    var variant=new HashSet<ulong>();
    foreach(double at in new[]{0.0,1.763,4.528,8.48,11.99})
    {
        canvas.Reset();
        pen.Render(model,stamp.AddSeconds(at),at,inspect:true);
        if(canvas.Draws==0 || canvas.Open)throw new Exception("Empty "+art.Title);
        variant.Add(canvas.Hash);
    }
    if(!seen.Add(string.Join(",",variant)))throw new Exception("Duplicate "+art.Title);
    foreach(var k in new[]{2,28})
    {
        pen.Render(model with{Amount=k},new DateTime(2028,2,29),0,inspect:true);
        pen.Render(model with{Amount=k},new DateTime(2026,12,31,23,59,59),6,inspect:true);
    }
}
if(level==100)
{
    HashSet<string> recipes=[];
    for(int i=0;i<1000;i++)
    {
        var scene=Arrangement.Build(i);
        var film=new Film{Tracks=scene.Set};
        if(film.Clean().Tracks.Length!=3||!recipes.Add(JsonSerializer.Serialize(scene.Set.Select(x=>new{x.Art,x.Ink,x.Rim,x.Keys}))))throw new Exception(scene.Name);
        foreach(var track in scene.Set)pen.Render(track,stamp,2);
    }
    Console.WriteLine("1000 unique arrangements checked");
}
Console.WriteLine($"PASS level {level} | {seen.Count} motifs | {canvas.Total} primitives");
if(level==100 && args.Length==2)
{
    Directory.CreateDirectory(args[1]);
    var demo=new Film {Tracks=[
        new Track {Art=100,Name="Полярис",Speed=28,Amount=18,Depth=18,Keys=[
            new(0,new(803,421,1.36,0,1)),new(.5,new(803,409,1.36,0,1)),new(1,new(803,421,1.36,0,1))]},
        new Track {Art=58,Name="Комета",Speed=14,Keys=[new(0,new(728,134,1.25,0,1))]},
        new Track {Art=24,Name="Фонарики",Depth=9,Amount=8,Speed=24,Keys=[new(0,new(1130,360,1.1,0,.7))]}]};
    File.WriteAllText(Path.Combine(args[1],"ExampleMovie.json"),JsonSerializer.Serialize(demo));
    File.WriteAllText(Path.Combine(args[1],"ExampleMovie.svg"),VectorFrame.Render(demo,stamp,4.2));
    var listing=new System.Text.StringBuilder("№\tКомпозиция\tСлой 1\tСлой 2\tСлой 3\tЦвет\tАкцент\n");
    for(int i=0;i<1000;i++)
    {
        var entry=Arrangement.Build(i);
        listing.AppendLine($"{i+1}\t{entry.Name}\t{entry.Set[0].Name}\t{entry.Set[1].Name}\t{entry.Set[2].Name}\t{entry.Set[0].Ink}\t{entry.Set[0].Rim}");
    }
    File.WriteAllText(Path.Combine(args[1],"Compositions.tsv"),listing.ToString(),new System.Text.UTF8Encoding(true));
}
sealed class Probe:ICanvas
{
    internal int Draws,Total;
    internal bool Open;
    internal ulong Hash;
    internal void Reset(){Draws=0;Hash=0;}
    void Add(params ReadOnlySpan<double> args)
    {
        if(!Open)throw new Exception("Missing transform");
        foreach(double v in args)
        {
            if(!double.IsFinite(v)||Math.Abs(v)>100000)throw new Exception("Nonfinite");
            Hash=unchecked((Hash^(ulong)BitConverter.DoubleToInt64Bits(v))*1099511628211);
        }
        Draws++;Total++;
    }
    public void Start(Pose p){if(Open||p.Opacity<0||p.Opacity>1)throw new Exception();Open=true;}
    public void End(){if(!Open)throw new Exception();Open=false;}
    public void Line(double x,double y,double u,double v,double w,int c,double a){if(w<=0||c is <0 or >3)throw new Exception();Add(x,y,u,v,w,c,a);}
    public void Oval(double x,double y,double rx,double ry,int c,double a,double w){if(c is <0 or >3||w<0)throw new Exception();Add(x,y,rx,ry,c,a,w);}
    public void Label(string s,double x,double y,double size,int c,double a){Add(x,y,size,c,a);foreach(char ch in s)Add(ch);}
}
