using System.IO;
using System.IO.Compression;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class Studio51Tests
{
    [Theory]
    [InlineData(LayoutTool.Left,0,85)]
    [InlineData(LayoutTool.MiddleX,590,85)]
    [InlineData(LayoutTool.Right,1180,85)]
    [InlineData(LayoutTool.Top,36,0)]
    [InlineData(LayoutTool.MiddleY,36,330)]
    [InlineData(LayoutTool.Bottom,36,660)]
    [InlineData(LayoutTool.Center,590,330)]
    public void SingleUsesCanvas(LayoutTool tool,int x,int y)
    {
        var input = new LayerBox(36,85,100,60);
        var target = Assert.Single(SelectionLayout.Plan([input],tool));
        Assert.Equal(new LayerBox(x,y,100,60),target);
    }

    [Fact]
    public void StepAndCenterKeepRelativePositions()
    {
        LayerBox[] input = [new(4,2,20,20),new(100,50,100,80)];
        var moved = SelectionLayout.Plan(input,LayoutTool.West,10);
        Assert.Equal(0d,moved[0].X);
        Assert.Equal(96d,moved[1].X);
        var center = SelectionLayout.Plan(input,LayoutTool.Center);
        Assert.Equal(640d,(center[0].X + center[1].X + 100)/2);
        Assert.Equal(360d,(center[0].Y + center[1].Y + 80)/2);
        Assert.Equal(4d,input[0].X);
    }

    [Fact]
    public void VariableWidthsKeepOuterEdgesAndOriginalOrder()
    {
        LayerBox[] input = [new(200,20,60,10),new(0,0,20,10),new(110,35,40,10)];
        var next = SelectionLayout.Plan(input,LayoutTool.SpaceX);
        Assert.Equal(input[0],next[0]);
        Assert.Equal(input[1],next[1]);
        Assert.Equal(90d,next[2].X);
        Assert.Equal(35d,next[2].Y);
        var right = SelectionLayout.Plan(input,LayoutTool.Right);
        Assert.All(right,r => Assert.Equal(260d,r.X+r.Width));
    }

    [Fact]
    public void VerticalGapsHandleUnsortedInput()
    {
        var next = SelectionLayout.Plan([new(5,120,5,20),new(12,10,5,30),new(7,70,6,40)],LayoutTool.SpaceY);
        Assert.Equal(60d,next[2].Y);
        Assert.Equal(7d,next[2].X);
    }

    [Fact]
    public void RejectsOverlapAndMissingSelection()
    {
        Assert.Throws<InvalidOperationException>(() => SelectionLayout.Plan([],LayoutTool.North));
        var b = new LayerBox(0,0,10,20);
        Assert.Throws<InvalidOperationException>(() => SelectionLayout.Plan([b,b,b],LayoutTool.SpaceX));
        Assert.Throws<InvalidOperationException>(() => SelectionLayout.Plan([b,b],LayoutTool.SpaceY));
        Assert.Throws<ArgumentException>(() => SelectionLayout.Plan([b with { X = double.NaN }],LayoutTool.Top));
    }

    [Fact]
    public Task GroupUndoRestoresEveryPosition() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var scope = Composition.Create(temp.Path);
        var e = scope.GetRequiredService<EditorViewModel>();
        e.BeginPreview();
        var clock = e.Preview.Widgets.Single(w => w.IsClock);
        var date = e.Preview.Widgets.Single(w => w.Kind == WidgetKind.Date);
        var previous = (clock.X,date.X);
        e.Preview.Mark(clock,false);
        e.Preview.Mark(date,true);
        e.ArrangeSelection(LayoutTool.West,true);
        Assert.Equal((previous.Item1-10,previous.Item2-10),(clock.X,date.X));
        e.UndoCommand.Execute(null);
        Assert.Equal(previous,(e.Preview.Widgets.Single(w => w.IsClock).X,e.Preview.Widgets.Single(w => w.Kind == WidgetKind.Date).X));
        e.Revert();
    });

    [Theory]
    [InlineData("settings.json")]
    [InlineData("settings.json.bak")]
    [InlineData("settings.before-signature.json")]
    public void CleanupHonorsEachRetainedProfile(string name)
    {
        using var root = new TempDirectory();
        var directory = Directory.CreateDirectory(Path.Combine(root.Path,"Wallpapers")).FullName;
        var keep = Path.Combine(directory,Guid.NewGuid().ToString("N")+".png");
        var old = Path.Combine(directory,Guid.NewGuid().ToString("N")+".png");
        File.WriteAllText(keep,"referenced");
        File.WriteAllText(old,"obsolete");
        File.WriteAllText(Path.Combine(root.Path,name),System.Text.Json.JsonSerializer.Serialize(new UserSettings { CustomWallpaper=keep }));
        new WallpaperService(directory).CleanupUnused(null);
        Assert.True(File.Exists(keep));
        Assert.False(File.Exists(old));
    }

    [Fact]
    public void MissingProfileOffersBackupWithoutCreatingFiles()
    {
        using var d = new TempDirectory();
        var s = new SettingsService(d.Path);
        s.Save(new UserSettings { City = "Тула" });
        s.Save(new UserSettings { City = "Сочи" });
        File.Delete(s.SettingsPath);
        var recovery = s.Load();
        Assert.True(recovery.HasError);
        Assert.Equal("Тула",recovery.BackupSettings?.City);
        Assert.False(File.Exists(s.SettingsPath));
    }

    [Fact]
    public void DamagedBackupFallsBackToFirstCheckpoint()
    {
        using var d = new TempDirectory();
        var s = new SettingsService(d.Path);
        s.Save(new UserSettings { City = "Рязань" });
        s.Save(new UserSettings { City = "Иркутск" });
        s.Save(new UserSettings { City = "Томск" });
        File.WriteAllText(s.SettingsPath,"{");
        File.WriteAllText(s.BackupPath,"{");
        var recovery = s.Load();
        Assert.Equal("Рязань",recovery.BackupSettings?.City);
        Assert.Equal("{",File.ReadAllText(s.SettingsPath));
        Assert.Equal("{",File.ReadAllText(s.BackupPath));
    }

    private sealed class Source : IWeatherService
    {
        public int Calls { get; private set; }
        public Task<WeatherResult> GetAsync(string city,CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(WeatherResult.Success(city+" −3 °C"));
        }
    }

    [Fact]
    public async Task CachedCityOnlyAndNoTraffic()
    {
        using var d = new TempDirectory();
        var source = new Source();
        var weather = new CachedWeatherService(source,d.Path);
        await weather.GetAsync("Москва");
        weather.Offline = true;
        var local = await weather.GetAsync(" МОСКВА ");
        Assert.Equal(WeatherStatus.NoNetwork,local.Status);
        Assert.Contains("кэш",local.Text);
        Assert.Empty((await weather.GetAsync("Тула")).Text);
        Assert.Equal(1,source.Calls);
        weather.Offline = false;
        Assert.True((await weather.GetAsync("Тула")).IsSuccess);
        Assert.Equal(2,source.Calls);
    }

    private sealed class Waiting : IWeatherService
    {
        public async Task<WeatherResult> GetAsync(string city,CancellationToken cancellationToken = default)
        {
            await Task.Delay(TimeSpan.FromSeconds(4),cancellationToken);
            return WeatherResult.Success("Запоздалый ответ");
        }
    }

    [Fact]
    public async Task OfflineStopsInFlightRequestAndHonorsCallerCancellation()
    {
        using var d = new TempDirectory();
        var cache = new CachedWeatherService(new Waiting(),d.Path);
        var pending = cache.GetAsync("Омск");
        cache.Offline = true;
        var result = await pending;
        Assert.Equal(WeatherStatus.NoNetwork,result.Status);
        Assert.False(File.Exists(Path.Combine(d.Path,"weather-cache.json")));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cache.GetAsync("Омск",new CancellationToken(true)));
    }

    [Fact]
    public async Task DamagedCacheDoesNotIssueRequest()
    {
        using var d = new TempDirectory();
        var source = new Source();
        var cache = new CachedWeatherService(source,d.Path) { Offline=true };
        File.WriteAllText(Path.Combine(d.Path,"weather-cache.json"),"{");
        Assert.Empty((await cache.GetAsync("Псков")).Text);
        Assert.Equal(0,source.Calls);
    }

    [Theory]
    [InlineData(1920,1080)]
    [InlineData(390,720)]
    [InlineData(2560,1200)]
    [InlineData(1280,1280)]
    public void PicturesFitWithoutCropping(int w,int h)
    {
        var (x,y) = ReportAlbum.Fit(w,h);
        Assert.InRange(x,1L,5_562_000L);
        Assert.InRange(y,1L,2_952_000L);
        Assert.InRange(Math.Abs(x/(double)y-w/(double)h),0,0.00001);
    }

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static string Template(string folder, int count = 9)
    {
        var path = Path.Combine(folder,"Исходный.docx");
        using var zip = ZipFile.Open(path,ZipArchiveMode.Create);
        void Add(string name,XElement element)
        {
            using var stream = zip.CreateEntry(name).Open();
            element.Save(stream);
        }
        XNamespace p = "http://schemas.openxmlformats.org/package/2006/relationships";
        XNamespace c = "http://schemas.openxmlformats.org/package/2006/content-types";
        Add("[Content_Types].xml",new XElement(c+"Types",new XElement(c+"Default",
            new XAttribute("Extension","png"),new XAttribute("ContentType","image/png"))));
        Add("word/_rels/document.xml.rels",new XElement(p+"Relationships"));
        var body = new XElement(W+"body");
        foreach (var item in ReportAlbum.Figures.Take(count))
        {
            body.Add(new XElement(W+"tbl",new XElement(W+"tblPr",new XElement(W+"tblCaption",new XAttribute(W+"val",item.Title))),
                new XElement(W+"tr",new XElement(W+"tc",new XElement(W+"p",new XElement(W+"r",new XElement(W+"t","Кадр")))))));
            body.Add(new XElement(W+"p",new XElement(W+"r",new XElement(W+"t",item.Title))));
        }
        Add("word/document.xml",new XElement(W+"document",body));
        return path;
    }

    [Fact]
    public void ExistingDestinationIsNeverChanged()
    {
        using var d = new TempDirectory();
        var src = Template(d.Path);
        var bytes = File.ReadAllBytes(src);
        Assert.Throws<IOException>(() => ReportAlbum.Build(src,d.Path,src));
        Assert.Equal(bytes,File.ReadAllBytes(src));
    }

    [Fact]
    public void MissingFrameRejectedBeforeOutput()
    {
        using var d = new TempDirectory();
        var src = Template(d.Path,0);
        string dest = Path.Combine(d.Path,"copy.docx");
        Assert.Throws<InvalidDataException>(() => ReportAlbum.Build(src,d.Path,dest));
        Assert.False(File.Exists(dest));
    }

    [Fact]
    public void MissingPhotoRejectedBeforeOutput()
    {
        using var d = new TempDirectory();
        var src = Template(d.Path);
        string dest = Path.Combine(d.Path,"copy.docx");
        Assert.Throws<FileNotFoundException>(() => ReportAlbum.Build(src,d.Path,dest));
        Assert.False(File.Exists(dest));
    }

    [Fact]
    public Task ReportContainsNineImagesAndKeepsSource() => StageTwoTests.OnSta(() =>
    {
        using var d = new TempDirectory();
        var template = Template(d.Path);
        var original = File.ReadAllBytes(template);
        var dest = Path.Combine(d.Path,"new.docx");
        var image = BitmapSource.Create(20,10,96,96,PixelFormats.Bgr32,null,new byte[800],80);
        foreach (var f in ReportAlbum.Figures) ScenePrint.Write(image,Path.Combine(d.Path,f.Name));
        ReportAlbum.Build(template,d.Path,dest);
        Assert.Equal(original,File.ReadAllBytes(template));
        using var zip = ZipFile.OpenRead(dest);
        Assert.Equal(9,zip.Entries.Count(e => e.FullName.StartsWith("word/media/",StringComparison.Ordinal)));
        using var stream = zip.GetEntry("word/document.xml")!.Open();
        var doc = XDocument.Load(stream);
        Assert.Equal(9,doc.Descendants(W+"drawing").Count());
        Assert.Equal(ReportAlbum.Figures.Select(f=>f.Title),doc.Descendants(W+"t").Select(n => n.Value));
        Assert.Empty(Directory.GetFiles(d.Path,"*.tmp"));
    });

    [Fact]
    public Task InvalidPhotoDoesNotLeavePartialDocument() => StageTwoTests.OnSta(() =>
    {
        using var d = new TempDirectory();
        var template = Template(d.Path);
        var dest = Path.Combine(d.Path,"new.docx");
        foreach (var f in ReportAlbum.Figures) File.WriteAllBytes(Path.Combine(d.Path,f.Name),Array.Empty<byte>());
        Assert.Throws<InvalidDataException>(() => ReportAlbum.Build(template,d.Path,dest));
        Assert.False(File.Exists(dest));
        Assert.Empty(Directory.GetFiles(d.Path,"*.tmp"));
    });
}
