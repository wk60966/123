using System.IO;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class PolarisTests
{
    private static OrbitScore Map() => new()
    {
        Enabled=true,Paths=[[44,20,155,250,450,75]],
        Panels=[new OrbitPanel("event","До события","2027-01-01T00:00:00Z",250,340,26,"#FFFFFF")],
        Keys=[OrbitKey.Neutral,new OrbitKey(1,80,40,1.5,50,.6)]
    };

    [Theory]
    [InlineData(-1,0)]
    [InlineData(0,0)]
    [InlineData(.25,12.5)]
    [InlineData(.5,40)]
    [InlineData(.75,67.5)]
    [InlineData(1,80)]
    [InlineData(2,80)]
    public void KeyframesAreDeterministic(double time,double result) => Assert.Equal(result,Map().Sample(time).X,6);

    [Theory]
    [InlineData("world","180","02:50:01")]
    [InlineData("world","-720","11:50:01")]
    [InlineData("world","9999","UTC ?")]
    [InlineData("event","2027-01-01T00:00:00Z","00:09:59")]
    [InlineData("event","invalid","Укажите дату")]
    [InlineData("event","2026-01-01T00:00:00Z","Событие наступило")]
    [InlineData("days","2026-12-01T00:00:00Z","30 д")]
    [InlineData("agenda","16:00 Парк | 23:59 Дом","23:59 Дом")]
    [InlineData("agenda","01:00 Чай","На сегодня всё")]
    [InlineData("focus","","Фокус   04:59")]
    [InlineData("note","Привет","Привет")]
    public void ClockAndSchedule(string mode,string value,string expected)
    {
        var p=new OrbitPanel(mode,"",value,230,200,26,"#FFFFFF");
        Assert.Equal(expected,p.Read(new DateTimeOffset(2026,12,31,23,50,1,TimeSpan.Zero)));
    }

    [Fact]
    public void OversizeInputIsBounded()
    {
        var cleaned=(Map() with {Period=999,Color="blue", Paths=Enumerable.Repeat(Enumerable.Repeat(2000d,1011).ToArray(),45).ToArray()}).Clean();
        Assert.Equal(90,cleaned.Period);
        Assert.Equal("#FFE1A6",cleaned.Color);
        Assert.Equal(12,cleaned.Paths.Length);
        Assert.Equal(160,cleaned.Paths[0].Length);
        Assert.Equal(720d,cleaned.Paths[1][1]);
    }

    [Fact]
    public void NullListsAndInvalidItemsAreHandled()
    {
        var raw=SettingsMigration.Parse("""{"SchemaVersion":4,"Effects":{"Orbit":{"Enabled":true,"Keys":[null],"Panels":null,"Paths":[null,[],[1,2,3]]}}}""");
        var map=Assert.IsType<OrbitScore>(raw.Effects.Orbit);
        Assert.Empty(map.Panels);Assert.Empty(map.Paths);Assert.Equal(OrbitKey.Neutral,map.Sample(0));
    }

    [Fact]
    public void ImplicitFeaturesStayOff()
    {
        Assert.Null(SettingsMigration.Parse("""{"SchemaVersion":4,"Widgets":[]}""").Effects.Orbit);
        Assert.False(new OrbitScore().Enabled);
    }

    [Fact]
    public void HistoryDoesNotShareMutableData()
    {
        var p=new UserSettings { Effects=new(){Orbit=Map()},Labels=[new LabelItem{Text="зима"}],
            Widgets=[new WidgetSpec{Id="clock",Size=70}],Placements=[new WidgetPlacement{X=260}]};
        p.Profiles.Add(ScreenScene.Capture("screen",p));
        var n=p.Copy();
        n.Profiles[0].Rows.Clear();n.Labels[0].Text="ночь";n.Widgets[0].Size=130;n.Placements[0].X=0;
        n.Effects.Orbit!.Paths[0][0]=42;
        Assert.NotEmpty(p.Profiles[0].Rows);Assert.Equal(70,p.Widgets[0].Size);Assert.Equal("зима",p.Labels[0].Text);
        Assert.Equal(260d,p.Placements[0].X);Assert.Equal(44d,p.Effects.Orbit!.Paths[0][0]);
    }

    [Fact]
    public void ExportRoundTripIsLocal()
    {
        using var temp=new TempDirectory();
        var path=Path.Combine(temp.Path,"winter.nrst");
        var p=new UserSettings {Effects=new(){Orbit=Map(),ChimeMeter=true,Video=true,VideoPath=@"C:\x.mp4"}};
        WinterProject.Write(path,p);
        var r=WinterProject.Read(path,new WallpaperService(temp.Path));
        Assert.False(r.Effects.Video||r.Effects.ChimeMeter);
        Assert.Equal(JsonSerializer.Serialize(Map()),JsonSerializer.Serialize(r.Effects.Orbit));

        using var sample=typeof(PolarisTests).Assembly.GetManifestResourceStream("Winter.Fixture")
            ?? throw new InvalidDataException("Нет файла примера из студии.");
        var fixture=Path.Combine(temp.Path,"sample.nrst");
        using(var output=File.Create(fixture))sample.CopyTo(output);
        var imported=WinterProject.Read(fixture,new WallpaperService(temp.Path));
        Assert.Equal("winter",imported.Template);
        Assert.True(imported.ShowSeconds);
        var score=Assert.IsType<OrbitScore>(imported.Effects.Orbit);
        Assert.Equal(10,score.Paths.Length);
        Assert.Equal("event",Assert.Single(score.Panels).Mode);
    }

    [Fact]
    public void RepeatedKeysUseLastPose()
    {
        var map=(Map() with {Keys=[OrbitKey.Neutral,OrbitKey.Neutral with {X=7}]}).Clean();
        Assert.Single(map.Keys);
        Assert.Equal(7d,map.Sample(.6).X);
    }

    [Fact]
    public void StudioIsEmbedded()
    {
        using var stream=typeof(TemplateCatalog).Assembly.GetManifestResourceStream("Winter.Polaris");
        Assert.NotNull(stream);
        using var reader=new StreamReader(stream!);
        var html=reader.ReadToEnd();
        Assert.Contains("function exportScene()",html);
        Assert.Contains("connect-src 'none'",html);
        Assert.DoesNotContain("ASSETS_HERE",html);
    }
}
