using System.Text.Json;
using global::Polaris.Atlas;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class DirectorTests
{
    private static readonly Pose Start=new(0,20,1,-30,.2);
    private static readonly Pose End=new(280,70,2,70,.8);
    private static Track Example=>new(){Keys=[new(0,Start),new(1,End)]};

    [Theory]
    [InlineData(0,140)]
    [InlineData(1,140)]
    [InlineData(2,245)]
    [InlineData(3,140)]
    [InlineData(4,0)]
    public void CurvesAtMidpoint(int curve,double x)
    {
        var t=Example with{Ease=curve};
        Assert.Equal(x,t.Sample(.5).X,6);
        Assert.Equal(Start,t.Sample(-1));
        Assert.Equal(End,t.Sample(2));
    }

    [Theory]
    [InlineData(0,0,510,true)]
    [InlineData(60,300,59,false)]
    [InlineData(60,300,60,true)]
    [InlineData(60,300,299,true)]
    [InlineData(60,300,300,false)]
    [InlineData(1320,360,0,true)]
    [InlineData(1320,360,359,true)]
    [InlineData(1320,360,360,false)]
    [InlineData(1320,360,1320,true)]
    public void LocalTimeIsHalfOpen(int begin,int end,int minute,bool visible)
    {
        var t=Example with{From=begin,Until=end};
        var when=new DateTime(2026,12,31).AddMinutes(minute);
        Assert.Equal(visible,t.VisibleAt(when));
        Assert.False((t with{Active=false}).VisibleAt(when));
    }

    [Fact]
    public void FiltersForeignToolsAndGuardsLimits()
    {
        var invalid=JsonSerializer.Deserialize<Film>("""{"Tracks":[null,{"Art":101},{"Art":7,"Ink":"red","Keys":[null],"Speed":0}]}""");
        var track=Assert.Single(invalid!.Clean().Tracks);
        Assert.Single(track.Keys);Assert.Equal("#FFE4AD",track.Ink);Assert.Equal(2,track.Speed);
        var excess=new Film{Tracks=Enumerable.Repeat(Example,99).ToArray()};
        Assert.Equal(16,excess.Clean().Tracks.Length);
    }

    [Fact]
    public void DuplicateTimesKeepLast()
    {
        var t=(Example with{Keys=[new(0,Start),new(0,End)]}).Clean();
        Assert.Equal(End,Assert.Single(t.Keys).Value);
    }

    [Fact]
    public void CopyIsIsolated()
    {
        var model=new UserSettings{Effects=new(){Movie=new Film{Tracks=[Example]}}};
        var copy=model.Copy();
        copy.Effects.Movie!.Tracks[0].Keys[0]=new(0,End);
        Assert.Equal(Start,model.Effects.Movie!.Tracks[0].Keys[0].Value);
    }

    [Fact]
    public void OldSceneIsOptIn()=>Assert.Null(SettingsMigration.Parse("""{"SchemaVersion":4,"Widgets":[]}""").Effects.Movie);

    [Fact]
    public void SaveAndReload()
    {
        using var temp=new TempDirectory();
        var store=new SettingsService(temp.Path);
        var scene=new UserSettings{Effects=new(){Movie=new Film{Tracks=[Example with{Caption="Зима"}]}}};
        store.Save(scene);var loaded=store.Load();
        Assert.False(loaded.HasError);
        Assert.Equal(JsonSerializer.Serialize(scene.Effects.Movie),JsonSerializer.Serialize(loaded.Settings.Effects.Movie));
    }

    [Fact]
    public void InvalidCoordinatesClamped()
    {
        var p=new Pose(double.NaN,9999,100,-999,2).Clean();
        Assert.Equal(new Pose(640,720,6,-720,1),p);
    }
}
