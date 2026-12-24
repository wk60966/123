using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class DiamondTests
{
    private static double Light(string rgb) => Palette.Luminance(Convert.ToByte(rgb.Substring(1,2),16),
        Convert.ToByte(rgb.Substring(3,2),16),Convert.ToByte(rgb.Substring(5,2),16));

    [Theory]
    [InlineData("#FFFFFF")]
    [InlineData("#000000")]
    [InlineData("#777777")]
    [InlineData("#a43b7D")]
    [InlineData("invalid")]
    [InlineData(null)]
    public void EffectiveAccentContrastsWithWindowAndButton(string? custom)
    {
        foreach (var p in AppThemes.All)
        {
            var choice=DiamondColors.Resolve(p,custom);
            double ink=Light(choice.Accent);
            Assert.True(Palette.Ratio(ink,Light(p.WindowBackground)) >= 4.5);
            Assert.True(Palette.Ratio(ink,Light(p.Card)) >= 4.5);
            Assert.True(Palette.Ratio(ink,Light(choice.Foreground)) >= 4.5);
        }
    }

    [Fact]
    public void LegacySceneHasNoNewEffects()
    {
        var old = SettingsMigration.Parse("{\"SchemaVersion\":4,\"Template\":\"winter\",\"Effects\":{\"Trail\":true}}");
        var fx = old.Effects;
        Assert.True(fx.Trail);
        Assert.Equal(TrailMode.Gold,fx.TrailStyle);
        Assert.False(fx.Tree || fx.Rays || fx.Lens || fx.Mist || fx.Reflections || fx.ContrastGuard || fx.Toys);
        Assert.Equal("",old.Accent);
        Assert.Equal(3,(int)ClockFace.Flip);
        Assert.Equal(3,(int)Backdrop.Template);
    }

    [Fact]
    public void NewValuesSurviveSaveAndReload()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        var source = new UserSettings
        {
            Accent="#5AFAED",Theme=AppThemes.CyberId,
            Effects=new SceneEffects { Tree=true,Rays=true,Lens=true,Mist=true,TrailStyle=TrailMode.Aurora,ContrastGuard=true }
        };
        var rows=WidgetCatalog.Build(source);
        var clock=rows.Single(s=>s.Kind==WidgetKind.Clock);
        clock.Face=ClockFace.Neon;
        clock.Background=Backdrop.Light;
        clock.Opacity=41;
        clock.GlassRadius=20;
        WidgetCatalog.Store(source,rows);
        store.Save(source);
        var original=File.ReadAllText(store.SettingsPath);
        store.Save(source.Copy());
        store.Save(source.Copy());
        Assert.Equal(original,File.ReadAllText(Path.Combine(temp.Path,"settings.before-diamond.json")));
        var next=store.Load().Settings;
        Assert.Equal(source.Accent,next.Accent);
        Assert.Equal(source.Theme,next.Theme);
        Assert.Equal(source.Effects,next.Effects);
        Assert.Equal(clock,WidgetCatalog.Build(next).Single(s=>s.Kind==WidgetKind.Clock));
    }

    [Fact]
    public void InvalidAccentAndTrailFallBack()
    {
        var data=new UserSettings { Accent="bad",Effects=new SceneEffects { TrailStyle=(TrailMode)98 }};
        data.Normalize();
        Assert.Equal("",data.Accent);
        Assert.Equal(TrailMode.Gold,data.Effects.TrailStyle);
    }

    [Theory]
    [InlineData(-8,0)]
    [InlineData(0,0)]
    [InlineData(21,21)]
    [InlineData(35,28)]
    public void GlassBlurIsBounded(int requested,int expected)
    {
        var widget=new WidgetSpec { GlassRadius=requested };
        widget.Clamp();
        Assert.Equal(expected,widget.GlassRadius);
    }

    [Theory]
    [InlineData(8,3,8)]
    [InlineData(16,3,16)]
    [InlineData(24,16,24)]
    [InlineData(32,20,32)]
    [InlineData(0,10,16)]
    [InlineData(16,-100,0)]
    [InlineData(16,1800,1180)]
    public void GridRespectsEdges(int unit,int delta,int expected)
        => Assert.Equal(expected,7+StudioGeometry.Snap(7,107,delta,1280,unit),6);

    [Fact]
    public void TouchingEdgesAreNotOverlaps()
    {
        var a=new LayerBox(96,10,120,40);
        Assert.False(StudioGeometry.Intersects(a,a with { X=216 }));
        Assert.True(StudioGeometry.Intersects(a,a with { X=215 }));
        Assert.False(StudioGeometry.InMargin(a));
        Assert.True(StudioGeometry.InMargin(a with { X=95 }));
        Assert.True(StudioGeometry.InMargin(a with { Y=630 }));
    }

    [Fact]
    public void SamplerIgnoresDuplicateFramesAndSuspension()
    {
        var sampler = new FrameSampler();
        Assert.Null(sampler.Observe(0));
        Assert.Null(sampler.Observe(0));
        for (int i=1;i<60;i++) Assert.Null(sampler.Observe(i/60d));
        var sample=sampler.Observe(1);
        Assert.True(sample.HasValue);
        Assert.Equal(60d,sample.Value.Fps,5);
        Assert.Equal(1000d/60,sample.Value.P95,5);
        Assert.Null(sampler.Observe(30));
        Assert.Null(sampler.Observe(0));
        Assert.Null(sampler.Observe(double.NaN));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    [InlineData(100)]
    [InlineData(120)]
    public void CustomCuesAreOrdered(int seconds)
    {
        var p=new ShowPlan("classic","winter",seconds,"А","С праздником!",false,false)
            { LightsAt=19,NightAt=39,CutAt=40,Diamond=true,BellsDelay=7,Flakes=2 };
        Assert.True(p.ValidTimeline);
        Assert.Equal(3,p.Chapter(p.CueTime(19)));
        Assert.Equal(4,p.Chapter(p.CueTime(39)));
        Assert.Equal(5,p.Chapter(p.CueTime(40)));
        Assert.Equal(6,p.Chapter(seconds-25));
        Assert.Equal(9,p.Chapter(seconds));
        Assert.Equal(2,p.Frame(5,false).SnowIntensity);
        Assert.Equal(ClockFace.Neon,p.Frame(5,false).Widgets.Single(w=>w.Kind==WidgetKind.Clock).Face);
    }

    [Fact]
    public void InvalidTimingUsesOriginalPositions()
    {
        var p=new ShowPlan("classic","winter",80,"А","Б",false,false) { NightAt=22 };
        Assert.False(p.ValidTimeline);
        Assert.Equal(3,p.Chapter(31));
        Assert.Equal(4,p.Chapter(35));
    }

    [Fact]
    public void CalendarHas31UniqueLocalCards()
    {
        var wishes=new HashSet<string>();
        for (int d=1;d<=31;d++)
        {
            var card=DecemberCard.Scene(d,"Ира");
            Assert.True(wishes.Add(card.Greeting));
            Assert.StartsWith("Ира, ",card.Greeting);
            Assert.False(card.Weather || card.StartLayerOnLaunch || card.AutoStart || card.Effects.Video);
            Assert.True(TemplateCatalog.Exists(card.Template));
            Assert.InRange(card.SnowIntensity,1,3);
        }
        Assert.Equal(31,wishes.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(32)]
    public void CalendarRejectsBadDay(int day) =>
        Assert.Throws<ArgumentOutOfRangeException>(()=>DecemberCard.Scene(day,""));

    [Fact]
    public Task LocalContrastDistinguishesSnowFromNight() => StageTwoTests.OnSta(() =>
    {
        var row=new WidgetSpec { Kind=WidgetKind.Clock,Size=65,Color="#FFFFFF" };
        Palette Flat(byte c)
        {
            var pixel=new byte[] { c,c,c,255 };
            return new Palette(BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,pixel,4));
        }
        var light=Flat(255).Inspect(row,Colors.Black,Colors.White,new());
        var dark=Flat(0).Inspect(row,Colors.Black,Colors.White,new());
        Assert.True(light.Risk>dark.Risk);
        Assert.Equal("#000000",light.Ink);
        Assert.Equal("#FFFFFF",dark.Ink);
    });

    [Fact]
    public Task ParallaxNeverChangesSavedPosition() => StageTwoTests.OnSta(() =>
    {
        using var scene=new SceneViewModel();
        var w=new WidgetViewModel(new WidgetSpec { Kind=WidgetKind.Salad,Size=320,X=910,Y=300 },scene);
        var before=w.Snapshot();
        w.SetDepth(10000,-10000);
        Assert.True(w.Motion.X+w.Width+w.X<=1280 && w.Motion.Y+w.Y>=0);
        Assert.Equal(before,w.Snapshot());
        w.SetDepth(0,0);
        Assert.Equal(0d,w.Motion.X);
        Assert.Equal(0d,w.Motion.Y);
    });

    [Theory]
    [InlineData("Экономичный",30,true)]
    [InlineData("Сбалансированный",60,true)]
    [InlineData("Максимальный",144,false)]
    public Task QualityIsOneUndoStep(string name,int fps,bool adaptive) => StageTwoTests.OnSta(() =>
    {
        using var temp=new TempDirectory();
        using var editor=Editor(temp);
        editor.LoadFrom(new UserSettings { SnowFps=15, Weather=false });
        editor.ApplyQuality(name);
        Assert.Equal(fps,editor.Advanced.SnowFps);
        Assert.Equal(adaptive,editor.Adaptive);
        editor.UndoCommand.Execute(null);
        Assert.Equal(15,editor.Advanced.SnowFps);
        Assert.False(editor.Adaptive);
    });

    [Fact]
    public Task SixtyUndoStepsRemainAvailable() => StageTwoTests.OnSta(() =>
    {
        using var temp=new TempDirectory();
        using var editor=Editor(temp);
        editor.LoadFrom(new UserSettings { Weather=false,Effects=new SceneEffects { Glow=0 } });
        for (int i=1;i<=65;i++) editor.Glow=i;
        for (int i=0;i<60;i++) editor.UndoCommand.Execute(null);
        Assert.Equal(5,editor.Glow);
        Assert.False(editor.UndoCommand.CanExecute(null));
        editor.RedoCommand.Execute(null);
        Assert.Equal(6,editor.Glow);
    });

    [Fact]
    public Task CancelRollsBackDiamondChanges() => StageTwoTests.OnSta(() =>
    {
        using var temp=new TempDirectory();
        using var editor=Editor(temp);
        editor.LoadFrom(new UserSettings { Weather=false });
        var before=JsonSerializer.Serialize(editor.CreateSettingsSnapshot());
        editor.BeginPreview();
        editor.Tree=editor.ContrastGuard=editor.Rays=editor.Mist=editor.Toys=editor.Reflections=true;
        editor.TrailIndex=2;
        editor.Advanced.Theme=AppThemes.CyberId;
        editor.Advanced.Accent="#AFFEDA";
        editor.Revert();
        Assert.Equal(before,JsonSerializer.Serialize(editor.CreateSettingsSnapshot()));
    });

    private static EditorViewModel Editor(TempDirectory temp) => new(new SettingsService(temp.Path),new WeatherService(),
        new WallpaperService(Path.Combine(temp.Path,"Wallpapers")),new DialogService());
}
