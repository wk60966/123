using System.Buffers.Binary;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Modules;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class UltimateTests
{
    [Theory]
    [InlineData("cranberry", "New Year Imperial Gold")]
    [InlineData("pine", "Wallpaper Engine Graphite Dark")]
    [InlineData("ice", "Apple Pure Light")]
    [InlineData("night", "Midnight Frosted Glass")]
    public void OriginalIdsResolveToNewThemes(string id, string name)
    {
        var scene = SettingsMigration.Parse(JsonSerializer.Serialize(new UserSettings { Theme = id }));
        Assert.Equal(name, AppThemes.GetById(scene.Theme).Name);
    }

    [Theory]
    [InlineData(-40, 1)]
    [InlineData(-25, 1)]
    [InlineData(-9.5, .5)]
    [InlineData(6, 0)]
    [InlineData(25, 0)]
    public void FrostRespondsToThermometer(double degrees, double expected) =>
        Assert.Equal(expected, Lighting.Frost(new SceneEffects { Frost = true, FrostWeather = true }, degrees), 6);

    [Fact]
    public void NoTemperatureUsesManualAmount()
    {
        var options = new SceneEffects { Frost = true, FrostWeather = true, FrostAmount = 35 };
        Assert.Equal(.35, Lighting.Frost(options, null), 6);
        Assert.Equal(.35, Lighting.Frost(options, double.NaN), 6);
        Assert.Equal(0d, Lighting.Frost(options with { Frost = false }, -30));
        var safe = (options with { FrostAmount = 600, SunPosition = -40 }).Normalize();
        Assert.Equal(100, safe.FrostAmount);
        Assert.Equal(0, safe.SunPosition);
    }

    [Theory]
    [InlineData(0, 1, 0, 0)]
    [InlineData(25, .5, .5, 0)]
    [InlineData(50, 0, 1, 0)]
    [InlineData(75, 0, .5, .5)]
    [InlineData(100, 0, 0, 1)]
    public void DialInterpolatesContinuously(double position, double day, double dusk, double night)
    {
        Assert.Equal((day, dusk, night), Lighting.Blend(position));
    }

    [Fact]
    public void LightingSettlesWithoutOvershoot()
    {
        double value = 0;
        for (int i = 0; i < 144; i++)
        {
            var next = Lighting.Ease(value, 100, 1d / 144);
            Assert.InRange(next, value, 100d);
            value = next;
        }
        Assert.Equal(100d, value);
    }

    [Fact]
    public void SilenceAndInvalidAudioAreHarmless()
    {
        var bytes = new byte[11];
        BinaryPrimitives.WriteSingleLittleEndian(bytes, float.NaN);
        Assert.Equal(0d, PlaybackPulse.Energy(bytes));
        BinaryPrimitives.WriteSingleLittleEndian(bytes, .1f);
        Assert.InRange(PlaybackPulse.Energy(bytes), .25, .32);
        BinaryPrimitives.WriteSingleLittleEndian(bytes, -1f);
        Assert.Equal(1d, PlaybackPulse.Energy(bytes));
        Assert.False(PlaybackPulse.Active);
    }

    [Fact]
    public void OldSettingsOptIntoNothing()
    {
        var settings = SettingsMigration.Parse("{\"SchemaVersion\":4,\"Effects\":{}}");
        Assert.False(settings.Effects.Frost);
        Assert.False(settings.Effects.Trail);
        Assert.False(settings.Effects.SunDial);
        Assert.False(settings.Effects.FrostWeather);
        var plan = new ScenePlan(null, settings.Effects with { Trail = true }, 30, false, false);
        Assert.True(plan.PointerTrail);
        Assert.False((plan with { ReduceMotion = true }).PointerTrail);
        Assert.False((plan with { Still = true }).PointerTrail);
    }

    [Theory]
    [InlineData("scene.nrst")]
    [InlineData("scene.ZIP")]
    [InlineData("снег.winter")]
    public void AllSupportedContainersPreserveLightButNotSessionData(string name)
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, name);
        var original = new UserSettings
        {
            AutoStart = true, Sky = new Conditions(75, 2, 45, -12),
            Effects = new SceneEffects { SunDial = true, SunPosition = 57, Frost = true, FrostAmount = 71, Trail = true }
        };
        Assert.True(WinterProject.Supports(name));
        Assert.False(WinterProject.Supports(name + ".exe"));
        WinterProject.Write(file, original);
        var restored = WinterProject.Read(file, new WallpaperService(temp.Path));
        Assert.Equal(original.Effects, restored.Effects);
        Assert.False(restored.AutoStart);
        Assert.Null(restored.Sky);
        Assert.Empty(restored.Profiles);
    }

    [Fact]
    public Task ImportedSceneCanBeRejectedWithoutLosingProject() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var services = Composition.Create(temp.Path);
        var editor = services.GetRequiredService<EditorViewModel>();
        var archive = Path.Combine(temp.Path, "test.nrst");
        editor.City = "Казань";
        editor.Frost = true;
        var scene = new UserSettings { City = "Тула", Template = "winter" };
        WinterProject.Write(archive, scene);
        editor.OpenFile(archive);
        Assert.True(editor.InPreview);
        Assert.False(editor.Listening);
        Assert.Equal("Тула", editor.City);
        editor.Revert();
        Assert.True(editor.Frost);
        Assert.Equal("Казань", editor.City);
        Assert.Equal("classic", editor.SelectedTemplate.Id);
    });

    [Fact]
    public Task FrostDoesNotEnableWeatherOrSnow() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var services = Composition.Create(temp.Path);
        var editor = services.GetRequiredService<EditorViewModel>();
        editor.ShowSnow = false;
        editor.Frost = true;
        editor.FrostWeather = true;
        editor.FrostAmount = 23;
        Assert.False(editor.CreateSettingsSnapshot().Weather);
        Assert.False(editor.Preview.ShowSnow);
        Assert.Equal(.23, editor.Preview.Plan!.FrostLevel, 6);
    });

    [Fact]
    public void WholeGroupSnapsToSceneCentre()
    {
        var result = SmartGuides.Align(100, 300, 436, 1280, [640, 0, 1280]);
        Assert.Equal(440d, result.Offset);
        Assert.Equal(640d, result.Line.GetValueOrDefault());
    }

    [Fact]
    public void NearestNeighbourWins()
    {
        var result = SmartGuides.Align(20, 100, 99, 720, [194, 200, 202]);
        Assert.Equal(100d, result.Offset);
        Assert.Equal(200d, result.Line.GetValueOrDefault());
    }

    [Fact]
    public void UnreachableAlignmentDoesNotLeavePhantomGuide()
    {
        var result = SmartGuides.Align(500, 700, 22, 720, [523]);
        Assert.Equal(20d, result.Offset);
        Assert.Null(result.Line);
    }

    [Fact]
    public void OvershootStopsAtLeftEdgeWithoutAttractingDistantAnchors()
    {
        var result = SmartGuides.Align(120, 450, -300, 1280, [0, 640, 1280]);
        Assert.Equal(-120d, result.Offset);
        Assert.Null(result.Line);
    }
}
