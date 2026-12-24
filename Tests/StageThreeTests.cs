using System.IO;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class StageThreeTests
{
    [Theory]
    [InlineData("classic", true)]
    [InlineData("winter", false)]
    public void ManifestResolvesLocalLayers(string id, bool right)
    {
        var scene = TemplateCatalog.GetById(id);
        Assert.Equal(right, scene.WidgetsOnRight);
        var assembly = typeof(TemplateCatalog).Assembly;
        foreach (var path in new[] { scene.Wallpaper, scene.SaladImageUri })
        {
            using var stream = assembly.GetManifestResourceStream("NovogodniyRabochiyStol." + path.Replace('/', '.'));
            Assert.NotNull(stream);
            Assert.True(stream.Length > 10_000);
        }
        foreach (var key in WidgetLayout.All)
        {
            var position = WidgetLayout.GetDefault(right, key);
            Assert.Equal(scene.Anchors[key].X, position.X);
            Assert.Equal(scene.Anchors[key].Y, position.Y);
        }
        Assert.Equal(9, scene.Decorations.Count);
    }

    [Theory]
    [InlineData(WorkspaceMode.Standard)]
    [InlineData(WorkspaceMode.Expanded)]
    [InlineData(WorkspaceMode.Compact)]
    public void LayoutSurvivesRestart(WorkspaceMode mode)
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        store.Save(new UserSettings { InterfaceMode = mode, ReduceMotion = true });
        var result = store.Load();
        Assert.False(result.HasError);
        Assert.Equal(mode, result.Settings.InterfaceMode);
        Assert.True(result.Settings.ReduceMotion);
        Assert.Equal(UserSettings.CurrentSchema, result.Settings.SchemaVersion);
    }

    [Fact]
    public void MissingConsentIsOffByDefault()
    {
        var settings = SettingsMigration.Parse("{}");
        Assert.False(settings.SoundEnabled);
        Assert.False(settings.AutoStart);
        Assert.False(settings.StartLayerOnLaunch);
        Assert.False(settings.MinimizeToTray);
        Assert.False(settings.NewYearChime);
        Assert.Equal(AppThemes.NightId, settings.Theme);
    }

    [Fact]
    public void UpgradeHonorsExplicitChoiceAndKeepsOriginalBytesUntilSave()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        const string input = "{\"clock\":false,\"SoundEnabled\":true,\"MinimizeToTray\":true,\"Template\":\"winter\"}";
        File.WriteAllText(store.SettingsPath, input);
        var result = store.Load();
        Assert.False(result.HasError);
        Assert.Equal(input, File.ReadAllText(store.SettingsPath));
        Assert.False(result.Settings.Widgets.Single(w => w.Id == "clock").Visible);
        Assert.True(result.Settings.SoundEnabled);
        Assert.True(result.Settings.MinimizeToTray);
        store.Save(result.Settings);
        Assert.Equal(input, File.ReadAllText(store.BackupPath));
    }

    [Fact]
    public void StageTwoStylesAndLabelsSurviveMigration()
    {
        const string old = "{\"Widgets\":[{\"Id\":\"clock\",\"Visible\":false,\"Color\":\"#E6C7BB\",\"Size\":82,\"Background\":2,\"Opacity\":24,\"X\":220,\"Y\":93}],\"Labels\":[{\"Id\":\"my-id\",\"Text\":\"Москва\"}]}";
        var migrated = SettingsMigration.Parse(old);
        var second = SettingsMigration.Parse(JsonSerializer.Serialize(migrated));
        var clock = second.Widgets.Single(w => w.Id == "clock");
        Assert.Equal(220d, clock.X);
        Assert.Equal(93d, clock.Y);
        Assert.Equal(24, clock.Opacity);
        Assert.False(clock.Visible);
        Assert.Equal(Backdrop.Dark, clock.Background);
        Assert.Equal("#E6C7BB", clock.Color);
        Assert.Equal("Москва", second.Widgets.Single(w => w.Id == "label:my-id").Text);
    }

    [Fact]
    public void CustomDecorCoordinatesSurviveUpgrade()
    {
        var settings = SettingsMigration.Parse("""
            {"Widgets":[{"Id":"decor:0","X":301,"Y":75,"Size":37,"Visible":false}]}
            """);
        var star = settings.Widgets.Single(w => w.Id == "decor:0");
        Assert.Equal(301d, star.X);
        Assert.Equal(75d, star.Y);
        Assert.Equal(37, star.Size);
        Assert.False(star.Visible);
    }

    [Fact]
    public void FutureFormatsCannotBeReplaced()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        const string future = "{\"SchemaVersion\":9999,\"Unknown\":\"kept\"}";
        File.WriteAllText(store.SettingsPath, future);
        Assert.Throws<FutureSettingsException>(() => store.Load());
        Assert.Throws<FutureSettingsException>(() => store.Save(new UserSettings()));
        Assert.Equal(future, File.ReadAllText(store.SettingsPath));
        Assert.False(File.Exists(store.BackupPath));
    }

    [Fact]
    public void InvalidModeAndNoPhotoNormalize()
    {
        var settings = SettingsMigration.Parse("{\"SchemaVersion\":3,\"InterfaceMode\":42,\"PhotoOnly\":true}");
        Assert.False(settings.PhotoOnly);
        Assert.Equal(WorkspaceMode.Standard, settings.InterfaceMode);
    }

    [Fact]
    public Task SessionIsSharedAndPhotoModeDoesNotDeleteObjects() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var services = Composition.Create(temp.Path);
        var editor = services.GetRequiredService<EditorViewModel>();
        Assert.Same(editor, services.GetRequiredService<IProjectSession>());
        var path = Path.Combine(temp.Path, "test.jpg");
        using (var stream = typeof(TemplateCatalog).Assembly.GetManifestResourceStream(
            "NovogodniyRabochiyStol.Assets.Scenes.winter.background.jpg"))
        using (var file = File.Create(path))
        {
            Assert.NotNull(stream);
            stream.CopyTo(file);
        }
        editor.LoadFrom(new UserSettings { CustomWallpaper = path });
        var dish = editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Salad);
        editor.PhotoOnly = true;
        Assert.False(dish.Rendered);
        Assert.True(dish.Visible);
        editor.PhotoOnly = false;
        Assert.True(dish.Rendered);
        editor.OpenTemplate(TemplateCatalog.Default);
        Assert.False(editor.HasCustomWallpaper);
        Assert.True(File.Exists(path));
    });

    [Fact]
    public Task ModeSwitchDuringPreviewPreservesSelectionAndRollback() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var services = Composition.Create(temp.Path);
        var editor = services.GetRequiredService<EditorViewModel>();
        editor.BeginPreview();
        editor.AddLabelCommand.Execute(null);
        var item = editor.Preview.Selected;
        editor.Layout = WorkspaceMode.Compact;
        editor.Layout = WorkspaceMode.Expanded;
        Assert.Same(item, editor.Preview.Selected);
        Assert.True(editor.ProInline);
        editor.Wide = true;
        Assert.True(editor.ProSide);
        editor.Revert();
        Assert.DoesNotContain(editor.Preview.Widgets, w => w.IsLabel);
        Assert.True(editor.IsExpanded);
    });
}
