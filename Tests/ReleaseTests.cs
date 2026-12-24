using System.IO;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Modules;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class ReleaseTests
{
    [Theory]
    [InlineData(1920,1080,100)]
    [InlineData(1920,1080,125)]
    [InlineData(1920,1080,150)]
    [InlineData(2560,1440,100)]
    [InlineData(2560,1440,125)]
    [InlineData(2560,1440,150)]
    [InlineData(3840,2160,100)]
    [InlineData(3840,2160,125)]
    [InlineData(3840,2160,150)]
    [InlineData(1280,720,150)]
    public void ClientAreaFitsReferenceLayout(int w, int h, int dpi)
    {
        foreach (var mode in Enum.GetValues<WorkspaceMode>())
        {
            var compact = mode == WorkspaceMode.Compact;
            double width = Math.Min(compact ? 420 : 1280, w * 100.0 / dpi) - 2;
            double height = Math.Min(compact ? 680 : 820, h * 100.0 / dpi - 56) - 58;
            var scale = ShellLayout.ContentScale(width, height, compact);
            Assert.InRange(scale, .5, 1);
            Assert.True((compact ? 382 : 924) * scale <= width + .01);
            Assert.True((compact ? 420 : 546) * scale <= height + .01);
        }
    }

    [Theory]
    [InlineData("newyear.wav")]
    [InlineData("apply.wav")]
    [InlineData("restore.wav")]
    [InlineData("bells.wav")]
    [InlineData("click.wav")]
    [InlineData("ambient.wav")]
    public void ReleaseContainsWaveData(string name)
    {
        using var audio = SoundAssets.Open(name);
        using var reader = new BinaryReader(audio);
        Assert.Equal(0x46464952u, reader.ReadUInt32());
        Assert.Equal(audio.Length - 8, (long)reader.ReadUInt32());
        Assert.Equal(0x45564157u, reader.ReadUInt32());
    }

    [Fact]
    public void VisualizerUsesTheEmbeddedSignal()
    {
        Assert.Equal(0d, ChimeEnvelope.At(-1));
        Assert.Equal(0d, ChimeEnvelope.At(13));
        Assert.Equal(1d, Enumerable.Range(0, 360).Max(i => ChimeEnvelope.At((i + .5) / 30)));
        Assert.Throws<ArgumentException>(() => { using var data = SoundAssets.Open("../outside.wav"); });
    }

    [Fact]
    public void ExtrasAreOffAndDoNotOverrideUserPhotos()
    {
        var settings = new UserSettings();
        Assert.False(settings.Effects.ChimeMeter);
        Assert.False(settings.Effects.Shortcuts);
        Assert.False(BackdropPlaylist.Available(settings));
        settings.Effects = new() { Playlist = true, PlaylistSeconds = 1 };
        settings.Normalize();
        Assert.Equal(15, settings.Effects.PlaylistSeconds);
        Assert.True(BackdropPlaylist.Available(settings));
        settings.CustomWallpaper = @"C:\winter.jpg";
        Assert.False(BackdropPlaylist.Available(settings));
        settings.CustomWallpaper = "";
        settings.ReduceMotion = true;
        Assert.False(BackdropPlaylist.Available(settings));
    }

    [Fact]
    public void ClockDateAndLabelKeepIndependentHexValues()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        var project = new UserSettings { Labels = [new LabelItem { Text = "Привет" }] };
        var rows = WidgetCatalog.Build(project);
        var clock = rows.Single(w => w.Kind == WidgetKind.Clock);
        var date = rows.Single(w => w.Kind == WidgetKind.Date);
        clock.Color = "#AA4433";
        clock.Size = 105;
        date.Color = "#29EA9F";
        date.Size = 27;
        date.Visible = false;
        rows.Single(w => w.Kind == WidgetKind.Label).Color = "#8765AF";
        WidgetCatalog.Store(project, rows);
        store.Save(project);
        var loaded = store.Load().Settings;
        var restored = WidgetCatalog.Build(loaded);
        Assert.Equal("#AA4433", loaded.TextColor);
        Assert.Equal("#8765AF", loaded.Labels.Single().Color);
        Assert.Equal(clock, restored.Single(w => w.Kind == WidgetKind.Clock));
        Assert.Equal(date, restored.Single(w => w.Kind == WidgetKind.Date));
    }

    [Theory]
    [InlineData("winter", true)]
    [InlineData("classic", false)]
    public Task AtmosphereIsReversible(string template, bool cold) => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var provider = Composition.Create(temp.Path);
        var catalog = provider.GetRequiredService<TemplatesViewModel>();
        var editor = catalog.Editor;
        var before = editor.CreateSettingsSnapshot();
        var card = catalog.Templates.Single(c => c.Info.Id == template);
        card.Sample.Showcase(true);
        Assert.True(card.Sample.ShowSnow);
        Assert.True(card.Sample.Plan!.AnimatesLights);
        card.Sample.Showcase(false);
        Assert.False(card.Sample.ShowSnow);
        catalog.TrySceneCommand.Execute(card);
        Assert.True(editor.InPreview);
        Assert.Equal(template, editor.SelectedTemplate.Id);
        Assert.True(editor.Garland);
        Assert.Equal(cold, editor.Aurora);
        Assert.True(editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown).Rendered);
        editor.Revert();
        Assert.False(editor.InPreview);
        Assert.Equal(before.Template, editor.SelectedTemplate.Id);
        Assert.Equal(before.Effects, editor.CreateSettingsSnapshot().Effects);
        Assert.False(editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown).Visible);
    });

    [Fact]
    public Task DemoIsLocalAndCanBeStoppedBeforeSound() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var provider = Composition.Create(temp.Path);
        var session = provider.GetRequiredService<EditorViewModel>();
        using var demo = new CelebrationSession(provider.GetRequiredService<ISoundService>());
        var initial = System.Text.Json.JsonSerializer.Serialize(session.CreateSettingsSnapshot());
        demo.ToggleCommand.Execute(null);
        Assert.True(demo.Active);
        demo.ToggleCommand.Execute(null);
        Assert.False(demo.Active);
        Assert.Equal(initial, System.Text.Json.JsonSerializer.Serialize(session.CreateSettingsSnapshot()));
        Assert.False(File.Exists(Path.Combine(temp.Path, "settings.json")));
    });
}
