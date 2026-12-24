using System.IO;
using System.IO.Compression;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class PremiumTests
{
    [Fact]
    public void EmbeddedResourcesMatchRelease() => Assert.Equal(25, ResourceCheck.Verify());

    [Theory]
    [InlineData(71, 1)]
    [InlineData(73, 2)]
    [InlineData(75, 3)]
    [InlineData(77, 1)]
    [InlineData(85, 2)]
    [InlineData(86, 3)]
    [InlineData(0, 2)]
    public void WeatherDensityRespectsCode(int code, int density)
    {
        var conditions = new Conditions(code, 100, 270);
        Assert.Equal(density, conditions.Density(2));
        Assert.Equal(1d, conditions.Drift);
        Assert.Equal(code == 0, conditions.Clear);
    }

    [Fact]
    public void ForecastStaysOutOfSettings()
    {
        var project = new UserSettings { Sky = new Conditions(86, 45, 90) };
        Assert.Equal(-1d, project.Copy().Sky!.Drift);
        Assert.Null(SettingsMigration.Parse(JsonSerializer.Serialize(project)).Sky);
    }

    [Theory]
    [InlineData(ClockFace.Digital)]
    [InlineData(ClockFace.Minimal)]
    [InlineData(ClockFace.Dial)]
    [InlineData(ClockFace.Flip)]
    public void FaceRespectsBoundsAndRoundTrips(ClockFace face)
    {
        var spec = new WidgetSpec { Kind = WidgetKind.Clock, Id = "clock", X = 1280, Y = 720,
            Size = 160, Face = face, Locked = true, Stack = 12, Typeface = "Arial" };
        spec.Clamp();
        if (face == ClockFace.Dial) Assert.Equal(spec.Width, spec.Height);
        Assert.Equal(1280, spec.X + spec.Width, 6);
        Assert.Equal(720, spec.Y + spec.Height, 6);
        var project = new UserSettings { Widgets = [spec] }.Copy();
        Assert.Equal(spec, WidgetCatalog.Build(project).Single(s => s.Kind == WidgetKind.Clock));
    }

    [Fact]
    public void UnsafeFontReferencesAreRejected()
    {
        var row = new WidgetSpec { Typeface = @"\\host\font#Name", Stack = 9999, Face = (ClockFace)999 };
        row.Clamp();
        Assert.Equal("Segoe UI", row.Typeface);
        Assert.Equal(128, row.Stack);
        Assert.Equal(ClockFace.Digital, row.Face);
    }

    [Fact]
    public void ProfilePreservesLayerButDoesNotFollowVideoPath()
    {
        var source = new UserSettings { Template = TemplateCatalog.WinterId, Weather = true,
            Effects = new SceneEffects { VideoPath = @"C:\scene.mp4", Video = true, Cinema = true },
            Labels = [new LabelItem { Text = "2027" }] };
        var profile = ScreenScene.Capture("-1920,0/1920x1080", source);
        var common = new UserSettings { City = "Тула", ReduceMotion = true };
        common.Profiles.Add(profile);
        var resolved = common.Copy().Profiles.Single().Resolve(common);
        Assert.Equal(TemplateCatalog.WinterId, resolved.Template);
        Assert.Equal("2027", resolved.Labels.Single().Text);
        Assert.False(resolved.Weather);
        Assert.True(resolved.ReduceMotion);
        Assert.True(resolved.DrawBackdrop);
        Assert.Empty(resolved.Effects.VideoPath);
        Assert.Empty(resolved.Profiles);
        Assert.Equal(TemplateCatalog.ClassicId, common.Template);
    }

    [Fact]
    public void ExtraMotionIsOptional()
    {
        var baseline = new ScenePlan(null, new SceneEffects(), 30, false, false);
        Assert.False(baseline.AnimatesSky);
        var cinema = baseline with { Options = new SceneEffects { Cinema = true } };
        Assert.True(cinema.AnimatesSky);
        Assert.False((cinema with { ReduceMotion = true }).AnimatesSky);
        Assert.False((cinema with { Still = true }).AnimatesSky);
    }

    [Fact]
    public void ExportRestrictsMachineSpecificSettings()
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, "test.winter");
        var project = new UserSettings { AutoStart = true, StartLayerOnLaunch = true, SoundEnabled = true,
            Effects = new SceneEffects { Video = true, VideoPath = @"C:\scene.mp4", Shortcuts = true },
            Labels = [new LabelItem { Text = "С праздником!" }] };
        WinterProject.Write(file, project);
        var result = WinterProject.Read(file, new WallpaperService(temp.Path));
        Assert.Equal("С праздником!", result.Labels.Single().Text);
        Assert.False(result.AutoStart);
        Assert.False(result.SoundEnabled);
        Assert.False(result.StartLayerOnLaunch);
        Assert.False(result.Effects.Shortcuts);
        Assert.Empty(result.Effects.VideoPath);
    }

    [Theory]
    [InlineData("../photo.jpg")]
    [InlineData("video.mp4")]
    [InlineData("folder/photo.png")]
    public void ForeignEntriesAreNeverExtracted(string name)
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, "bad.winter");
        using (var zip = ZipFile.Open(file, ZipArchiveMode.Create))
        {
            zip.CreateEntry(name);
            using var stream = zip.CreateEntry("scene.json").Open();
            JsonSerializer.Serialize(stream, new UserSettings { CustomWallpaper = name });
        }
        Assert.Throws<InvalidDataException>(() => WinterProject.Read(file, new WallpaperService(temp.Path)));
        Assert.Single(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public Task PortablePhotoIsCopied() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        var photo = Path.Combine(temp.Path, "photo.png");
        using (var input = typeof(TemplateCatalog).Assembly.GetManifestResourceStream(
            "NovogodniyRabochiyStol.Assets.Scenes.winter.dish.png")!)
        using (var output = File.Create(photo)) input.CopyTo(output);
        var file = Path.Combine(temp.Path, "photo.winter");
        WinterProject.Write(file, new UserSettings { CustomWallpaper = photo, PhotoOnly = true });
        var result = WinterProject.Read(file, new WallpaperService(Path.Combine(temp.Path, "Wallpapers")));
        Assert.True(result.PhotoOnly);
        Assert.NotEqual(photo, result.CustomWallpaper);
        Assert.Equal(File.ReadAllBytes(photo), File.ReadAllBytes(result.CustomWallpaper));
    });

    [Fact]
    public Task UndoGroupsDragAndRejectsFutureAfterBranch() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = MakeEditor(temp);
        var clock = editor.Preview.Selected!;
        var start = clock.X;
        editor.Preview.BeginGesture();
        clock.Move(74, 120);
        clock.Move(90, 150);
        editor.Preview.EndGesture();
        editor.UndoCommand.Execute(null);
        Assert.Equal(start, editor.Preview.Selected!.X);
        editor.RedoCommand.Execute(null);
        Assert.Equal(90d, editor.Preview.Selected!.X);
        editor.UndoCommand.Execute(null);
        editor.ShowSnow = false;
        Assert.False(editor.RedoCommand.CanExecute(null));
    });

    [Fact]
    public Task ExplicitCancelClearsPreviewHistory() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = MakeEditor(temp);
        editor.BeginPreview();
        editor.AddLabelCommand.Execute(null);
        editor.CopyLabelCommand.Execute(null);
        Assert.Equal(2, editor.CreateSettingsSnapshot().Labels.Count);
        editor.Revert();
        Assert.Empty(editor.CreateSettingsSnapshot().Labels);
        Assert.False(editor.UndoCommand.CanExecute(null));
        Assert.False(editor.RedoCommand.CanExecute(null));
    });

    [Fact]
    public Task LockedGeometryCannotMove() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = MakeEditor(temp);
        var clock = editor.Preview.Selected!;
        var date = editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Date);
        editor.Preview.Mark(date, true);
        Assert.True(clock.Marked && date.Marked);
        date.Locked = true;
        var before = date.Snapshot();
        date.Move(0, 0);
        date.Size = date.MinSize;
        Assert.Equal(before, date.Snapshot());
        Assert.False(editor.RemoveCommand.CanExecute(null));
    });

    private static EditorViewModel MakeEditor(TempDirectory temp) => new(new SettingsService(temp.Path),
        new WeatherService(), new WallpaperService(Path.Combine(temp.Path, "Wallpapers")), new DialogService());
}
