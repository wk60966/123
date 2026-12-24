using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class SignatureTests
{
    [Theory]
    [InlineData("royal")]
    [InlineData("alpine")]
    [InlineData("polar")]
    [InlineData("moscow")]
    [InlineData("pearl")]
    [InlineData("retro")]
    public void SignatureScenesHaveDistinctBackgroundsAndUseOwnAnchors(string id)
    {
        var t = TemplateCatalog.GetById(id);
        Assert.Equal(id,t.Id);
        Assert.Equal(8,TemplateCatalog.All.Select(s => s.Wallpaper).Distinct().Count());
        var rows = WidgetCatalog.Build(new UserSettings { Template = id });
        foreach (var (key,anchor) in t.Anchors)
        {
            var w = rows.Single(x => x.Id == key);
            Assert.Equal((anchor.X,anchor.Y),(w.X,w.Y));
            Assert.InRange(w.X+w.Width,0d,1280d);
            Assert.InRange(w.Y+w.Height,0d,720d);
        }
        foreach (var file in new[] { t.SaladImageUri,t.Wallpaper })
        {
            using var stream = typeof(TemplateCatalog).Assembly.GetManifestResourceStream("NovogodniyRabochiyStol."+file.Replace('/','.'));
            Assert.NotNull(stream);
            Assert.True(stream.Length > 10_000);
        }
    }

    [Theory]
    [InlineData(0,0)]
    [InlineData(5,1)]
    [InlineData(15,2)]
    [InlineData(25,3)]
    [InlineData(35,4)]
    [InlineData(45,5)]
    [InlineData(55,6)]
    [InlineData(70,7)]
    [InlineData(75,8)]
    [InlineData(80,9)]
    public void ShowcaseCues(double seconds,int cue)
    {
        var show = new ShowPlan("royal","polar",80,"А","Б",false,false);
        Assert.Equal(cue,show.Chapter(seconds));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    [InlineData(100)]
    [InlineData(120)]
    public void TimedSequenceIsIsolated(int seconds)
    {
        var show = new ShowPlan("alpine","moscow",seconds,"А","Поздравление",false,false);
        Assert.Equal(6,show.Chapter(seconds-25));
        Assert.Equal(9,show.Chapter(seconds));
        Assert.Equal("alpine",show.Frame(1,false).Template);
        var second = show.Frame(5,true);
        Assert.Equal("moscow",second.Template);
        Assert.True(second.ReduceMotion);
        Assert.False(second.Weather || second.AutoStart || second.StartLayerOnLaunch || second.Effects.Video);
        Assert.True(second.Widgets.Single(w => w.Kind == WidgetKind.Countdown).Visible);
    }

    [Fact]
    public void DefaultsLeaveReactionOff()
    {
        var settings = SettingsMigration.Parse("{\"SchemaVersion\":4,\"Template\":\"classic\",\"Effects\":{}}");
        var e = settings.Effects;
        Assert.False(e.Banks || e.Gusts || e.Thaw || e.Adaptive || e.ReactiveLights);
        Assert.All(WidgetCatalog.Build(settings),w => Assert.False(w.AutoInk));
    }

    [Fact]
    public void SavedStackIsNotOverwrittenByTies()
    {
        var old = new UserSettings { Widgets = [new WidgetSpec { Id = "clock",Stack = 22 }] };
        Assert.Equal(22,WidgetCatalog.Build(old).Single(w => w.Id == "clock").Stack);
        var rows = WidgetCatalog.Build(new UserSettings());
        Assert.Equal(rows.Count,rows.Select(w => w.Stack).Distinct().Count());
    }

    [Fact]
    public void ArchiveRetainsLayerMetadata()
    {
        using var temp = new TempDirectory();
        var input = new UserSettings { Template = "retro", Effects = new SceneEffects { Gusts = true, Thaw = true } };
        var rows = WidgetCatalog.Build(input);
        var w = rows.Single(x => x.Id == "date");
        w.Group = "Окно/Огни"; w.Alias = "Календарь"; w.AutoInk = true;
        WidgetCatalog.Store(input,rows);
        var file = Path.Combine(temp.Path,"winter.nrst");
        WinterProject.Write(file,input);
        var saved = WinterProject.Read(file,new WallpaperService(temp.Path));
        Assert.Equal("retro",saved.Template);
        Assert.Equal(input.Effects,saved.Effects);
        Assert.Equal(w,saved.Widgets.Single(x => x.Id == "date"));
    }

    [Fact]
    public void AdaptiveRateThrottlesAndRecovers()
    {
        var a = new AdaptiveRate();
        int cap = 60;
        for (int i=0;i<=60;i++) cap = a.Sample(i/20d,60,true);
        Assert.Equal(30,cap);
        for (int i=1;i<=480;i++) cap = a.Sample(3+i/60d,60,true);
        Assert.Equal(60,cap);
        Assert.Equal(144,a.Sample(15,144,false));
    }

    [Theory]
    [InlineData(0,1)]
    [InlineData(50,.25)]
    [InlineData(100,0)]
    [InlineData(150,0)]
    public void CursorHasFiniteRadius(double distance,double force) =>
        Assert.Equal(force,SnowDrift.Force(distance,100),6);

    [Fact]
    public void ContrastIsSymmetric()
    {
        Assert.Equal(21d,Palette.Ratio(0,1),6);
        Assert.Equal(1d,Palette.Luminance(255,255,255),6);
        Assert.Equal(Palette.Ratio(.2,.8),Palette.Ratio(.8,.2));
    }

    [Fact]
    public Task LocalInkFollowsPhoto() => StageTwoTests.OnSta(() =>
    {
        var pixels = new byte[160*90*4];
        for (int i=0;i<160*90;i++)
        {
            if (i%160>=80) Array.Fill(pixels,(byte)255,i*4,3);
            pixels[i*4+3]=255;
        }
        var palette = new Palette(BitmapSource.Create(160,90,96,96,PixelFormats.Bgra32,null,pixels,640));
        var w = new WidgetSpec { Kind = WidgetKind.Date,Size = 24,X = 20,Y = 50 };
        Assert.Equal("#FFFFFF",palette.Analyse(w,Colors.Transparent,Colors.Black,new SceneEffects()).Ink);
        w.X = 880;
        Assert.Equal("#000000",palette.Analyse(w,Colors.Transparent,Colors.White,new SceneEffects()).Ink);
        Assert.Equal(2,palette.Swatches.Length);
    });

    [Fact]
    public Task VersionsRemainSeparateAndSearchable() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        var shelf = new ProjectShelf(temp.Path);
        var bitmap = BitmapSource.Create(2,2,96,96,PixelFormats.Bgra32,null,new byte[16],8);
        var scene = new UserSettings();
        shelf.Add("Горы",scene,bitmap);
        shelf.Add("Горы",scene,bitmap);
        var versions = shelf.Find("ГОР",false);
        Assert.Equal(2,versions.Count);
        Assert.NotEqual(versions[0].Archive,versions[1].Archive);
        shelf.Toggle(versions[0]);
        Assert.Single(shelf.Find("",true));
        shelf.Toggle(versions[0]);
        Assert.Empty(shelf.Find("",true));
        Assert.Empty(shelf.Find("океан",false));
        Assert.Throws<ArgumentException>(() => shelf.Add("  ",scene,bitmap));
    });

    [Fact]
    public Task LayerToolsAndPreviewUndo() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var scope = Composition.Create(temp.Path);
        var e = scope.GetRequiredService<EditorViewModel>();
        e.BeginPreview();
        var clock = e.Preview.Widgets.Single(w => w.Id == "clock");
        var date = e.Preview.Widgets.Single(w => w.Id == "date");
        e.Preview.Selected = clock;
        clock.Group = "Дом/Зал"; date.Group = "Дом/Окна";
        e.SelectGroup(true);
        Assert.True(clock.Marked && date.Marked);
        clock.StyleIndex = 2;
        e.RememberStyle();
        e.Preview.Selected = date;
        e.ApplyStyle();
        Assert.Equal(2,date.StyleIndex);
        e.MoveLayer(clock,date);
        Assert.True(clock.Stack > date.Stack);
        e.Revert();
        Assert.Equal("",e.Preview.Widgets.Single(w => w.Id == "date").Group);
    });

    [Fact]
    public void BaselineSurvivesRotation()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        store.Save(new UserSettings { City = "Самара" });
        var before = File.ReadAllText(store.SettingsPath);
        store.Save(new UserSettings { City = "Псков" });
        store.Save(new UserSettings { City = "Омск" });
        Assert.Equal(before, File.ReadAllText(Path.Combine(temp.Path,"settings.before-signature.json")));
        Assert.Equal("Омск",store.Load().Settings.City);
    }
}
