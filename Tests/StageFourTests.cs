using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views.Controls;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class StageFourTests
{
    [Fact]
    public void ExistingSceneDoesNotOptIntoModules()
    {
        var settings = SettingsMigration.Parse("{\"SchemaVersion\":3,\"SnowFps\":15,\"Clock\":false," +
            "\"Effects\":{\"Parallax\":true},\"Widgets\":[{\"Id\":\"countdown\",\"Visible\":true}]}");
        Assert.Equal(4, settings.SchemaVersion);
        Assert.Equal(15, settings.SnowFps);
        Assert.Equal(new SceneEffects(), settings.Effects);
        var rows = WidgetCatalog.Build(settings);
        Assert.False(rows.Single(w => w.Kind == WidgetKind.Countdown).Visible);
        Assert.False(rows.Single(w => w.Kind == WidgetKind.Clock).Visible);
    }

    [Fact]
    public void InvalidValuesAreBounded()
    {
        var effects = new SceneEffects
        {
            Brightness = -300, Saturation = 222, Contrast = -3, Blur = 100,
            Depth = 58, Glow = 101, Tempo = 0, FadeMs = 0, Video = true, VideoPath = "https://example.org/a.mp4"
        }.Normalize();
        Assert.Equal(-100, effects.Brightness);
        Assert.Equal(200, effects.Saturation);
        Assert.Equal(0, effects.Contrast);
        Assert.Equal(24, effects.Blur);
        Assert.Equal(36, effects.Depth);
        Assert.Equal(100, effects.Glow);
        Assert.Equal(20, effects.Tempo);
        Assert.Equal(100, effects.FadeMs);
        Assert.False(effects.Video);
        Assert.Empty(effects.VideoPath);
    }

    [Theory]
    [InlineData(@"\\server\movies\loop.mp4", false)]
    [InlineData(@"C:\folder\clip.mov", false)]
    [InlineData(@"C:\folder\clip.mp4:ads.wmv", false)]
    [InlineData(@"D:\кино\вьюга.WMV", true)]
    [InlineData(@"E:\loop.mp4", true)]
    public void VideoAcceptsOnlySupportedLocalPaths(string file, bool valid) =>
        Assert.Equal(valid, SceneEffects.IsVideoPath(file));

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(1, 0, false)]
    [InlineData(0, 128, false)]
    [InlineData(255, 255, false)]
    public void PowerPolicyIgnoresMissingBatteries(int ac, int battery, bool pause) =>
        Assert.Equal(pause, DesktopVisibilityMonitor.RunningOnBattery((byte)ac, (byte)battery));

    [Theory]
    [InlineData(144, 30, 30)]
    [InlineData(144, 60, 60)]
    [InlineData(144, 144, 144)]
    [InlineData(60, 144, 60)]
    [InlineData(60, 15, 15)]
    public void FrameDeadlinesCarryRemainderAndIgnoreDuplicates(int display, int cap, int expected)
    {
        var pacer = new FramePacer();
        var count = 0;
        for (int i = 0; i < display * 10; i++)
        {
            var now = TimeSpan.FromSeconds(i / (double)display);
            if (pacer.TryAdvance(now, cap, out var seconds))
            {
                count++;
                Assert.InRange(seconds, 0.0001, .1);
            }
            Assert.False(pacer.TryAdvance(now, cap, out _));
        }
        Assert.Equal(expected * 10, count);
        Assert.True(pacer.TryAdvance(TimeSpan.FromMinutes(2), cap, out var resumed));
        Assert.InRange(resumed, 0.0001, .1);
    }

    [Theory]
    [InlineData(31, "1 день")]
    [InlineData(30, "2 дня")]
    [InlineData(21, "11 дней")]
    [InlineData(11, "21 день")]
    public void DayNames(int day, string word)
    {
        var instant = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero);
        Assert.Contains(word, NewYear.Countdown(instant, TimeZoneInfo.Utc));
    }

    [Fact]
    public void CountdownUsesConfiguredTimeZoneAndRoundsUp()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("UTC+3", TimeSpan.FromHours(3), "UTC+3", "UTC+3");
        var midnight = new DateTimeOffset(2026, 12, 31, 21, 0, 0, TimeSpan.Zero);
        Assert.EndsWith("00:00:01", NewYear.Countdown(midnight.AddMilliseconds(-10), zone));
        Assert.Equal("С Новым 2027 годом!", NewYear.Countdown(midnight, zone));
        Assert.Contains("364 дня", NewYear.Countdown(midnight.AddMinutes(1), zone));
    }

    [Fact]
    public Task PreviewRollsBackEffectsFpsAndCounter() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var services = Composition.Create(temp.Path);
        var editor = services.GetRequiredService<EditorViewModel>();
        editor.BeginPreview();
        editor.EveningCommand.Execute(null);
        editor.Advanced.SnowFps = 144;
        editor.PauseOnBattery = true;
        var counter = editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown);
        counter.Visible = true;
        counter.Move(870, 540);
        Assert.True(counter.Rendered);
        Assert.NotEmpty(counter.DisplayText);
        var snapshot = editor.CreateSettingsSnapshot();
        Assert.True(snapshot.Effects.Garland);
        Assert.True(snapshot.Effects.Parallax);
        Assert.True(snapshot.Effects.ColorEnabled);
        Assert.True(snapshot.Effects.Fade);
        Assert.True(snapshot.Effects.PauseOnBattery);
        editor.Revert();
        Assert.Equal(new SceneEffects(), editor.CreateSettingsSnapshot().Effects);
        Assert.Equal(30, editor.Advanced.SnowFps);
        Assert.False(editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown).Visible);
        Assert.True(WidgetCatalog.Build(snapshot).Single(w => w.Kind == WidgetKind.Countdown).Visible);
    });

    [Fact]
    public void EffectsSurviveDiskRoundTrip()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        var original = new UserSettings
        {
            SnowFps = 144,
            Effects = new() { Brightness = 17, Blur = 4, Fade = true, Garland = true, Aurora = true, Parallax = true }
        };
        var rows = WidgetCatalog.Build(original);
        rows.Single(w => w.Kind == WidgetKind.Countdown).Visible = true;
        WidgetCatalog.Store(original, rows);
        store.Save(original);
        var loaded = store.Load().Settings;
        Assert.Equal(original.Effects, loaded.Effects);
        Assert.Equal(144, loaded.SnowFps);
        Assert.True(WidgetCatalog.Build(loaded).Single(w => w.Kind == WidgetKind.Countdown).Visible);
    }

    private static BitmapSource Pixel()
    {
        var source = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 0, 0, 255, 129 }, 4);
        source.Freeze();
        return source;
    }

    [Fact]
    public Task SoftwareColorKeepsAlphaAndSupportsCancellation() => StageTwoTests.OnSta(() =>
    {
        var pixel = Pixel();
        var options = new SceneEffects { ColorEnabled = true, Saturation = 0 };
        var result = ColorProcessor.Apply(pixel, options);
        var bytes = new byte[4];
        result.CopyPixels(bytes, 4, 0);
        Assert.Equal(new byte[] { 54, 54, 54, 129 }, bytes);
        Assert.True(result.IsFrozen);
        Assert.Same(pixel, ColorProcessor.Apply(pixel, new SceneEffects()));
        Assert.Throws<OperationCanceledException>(() =>
            ColorProcessor.Apply(pixel, options, new CancellationToken(true)));
    });

    [Fact]
    public Task OffscreenSurfaceBakesBrightnessIntoPixels() => StageTwoTests.OnSta(() =>
    {
        var options = new SceneEffects { ColorEnabled = true, Brightness = 100, Parallax = true, Fade = true };
        var plan = new ScenePlan(Pixel(), options, 144, true, false);
        Assert.False(plan.TracksPointer);
        Assert.False(plan.CanMove);
        var surface = new EffectsSurface { Plan = plan, Width = 32, Height = 32 };
        surface.Measure(new Size(32, 32));
        surface.Arrange(new Rect(0, 0, 32, 32));
        surface.UpdateLayout();
        var target = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
        target.Render(surface);
        var pixel = new byte[4];
        target.CopyPixels(new Int32Rect(16, 16, 1, 1), pixel, 4, 0);
        Assert.InRange((int)pixel[3], 127, 131);
        Assert.Equal(pixel[3], pixel[0]);
        Assert.Equal(pixel[3], pixel[1]);
        Assert.Equal(pixel[3], pixel[2]);
    });

    [Fact]
    public Task CompileEmbeddedShaderEvenWithoutHardwareAcceleration() => StageTwoTests.OnSta(() =>
    {
        var shader = new ColorShader { Lift = .2, Gain = 1.2, Chroma = .8 };
        Assert.Equal(.2, shader.Lift);
        Assert.Equal(1.2, shader.Gain);
        Assert.Equal(.8, shader.Chroma);
    });
}
