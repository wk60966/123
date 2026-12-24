using System.IO;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class ClockTests
{
    private static DateTimeOffset Local(int hour, int minute = 5, int second = 9) =>
        new(new DateTime(2026, 12, 31, hour, minute, second, DateTimeKind.Local));

    [Theory]
    [InlineData(0, 1012)]
    [InlineData(1, 1011)]
    [InlineData(500, 512)]
    [InlineData(990, 22)]
    [InlineData(999, 13)]
    public void DelayTargetsNextSecond(int millis, int expected)
    {
        Assert.Equal(TimeSpan.FromMilliseconds(expected), ClockReading.NextDelay(Local(9).AddMilliseconds(millis)));
    }

    [Theory]
    [InlineData(0, "12h", true, "12:05:09 AM")]
    [InlineData(12, "12h", false, "12:05 PM")]
    [InlineData(23, "12h", true, "11:05:09 PM")]
    [InlineData(0, "24h", false, "00:05")]
    [InlineData(9, "24h", true, "09:05:09")]
    public Task LocalClockFormats(int hour, string format, bool seconds, string expected) => StageTwoTests.OnSta(() =>
    {
        using var sample = new SceneViewModel(poster: true);
        sample.Apply(new UserSettings { TimeFormat = format, ShowSeconds = seconds }, "");
        sample.RefreshClock(Local(hour));
        Assert.Equal(expected, sample.ReadClock().Text);
        Assert.True(sample.ReadClock().Matches);
    });

    [Theory]
    [InlineData(ClockFace.Digital)]
    [InlineData(ClockFace.Dial)]
    [InlineData(ClockFace.Minimal)]
    [InlineData(ClockFace.Flip)]
    [InlineData(ClockFace.Neon)]
    public Task MidnightUpdatesClockAndDate(ClockFace face) => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel(poster: true);
        var settings = new UserSettings { ShowSeconds = true, TimeFormat = DisplayOptions.Time24, Date = true };
        var widgets = WidgetCatalog.Build(settings);
        widgets.Single(w => w.Kind == WidgetKind.Countdown).Visible = true;
        WidgetCatalog.Store(settings, widgets);
        scene.Apply(settings, "");
        var clock = scene.Widgets.Single(w => w.IsClock);
        var date = scene.Widgets.Single(w => w.Kind == WidgetKind.Date);
        clock.FaceIndex = (int)face;
        var start = Local(23, 59, 59);
        scene.RefreshClock(start);
        var previous = date.DisplayText;
        Assert.Equal("23:59:59", clock.DisplayText);
        scene.RefreshClock(start.AddSeconds(1));
        Assert.Equal("00:00:00", clock.DisplayText);
        Assert.Equal(2027, clock.Instant.Year);
        Assert.NotEqual(previous, date.DisplayText);
        Assert.Equal("С Новым 2027 годом!", scene.Widgets.Single(w => w.Kind == WidgetKind.Countdown).DisplayText);
        Assert.False(clock.PlainText);
        Assert.True(date.PlainText);
        Assert.Equal(face != ClockFace.Digital, clock.SpecialClock);
        if (face == ClockFace.Digital) Assert.Null(clock.ClockEffect);
        Assert.True(clock.Rendered);
    });

    [Fact]
    public Task GalleryShowsSecondsOnlyWhileHighlighted() => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel(thumbnail: true);
        scene.Apply(new UserSettings(), "");
        scene.RefreshClock(Local(11));
        Assert.Equal("11:05", scene.ReadClock().Text);
        var clock = scene.Widgets.Single(w => w.IsClock);
        var changed = new List<string>();
        clock.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(WidgetViewModel.DisplayText)) changed.Add(clock.DisplayText);
        };
        scene.RefreshClock(Local(11, 5, 59));
        Assert.Empty(changed);
        scene.RefreshClock(Local(11, 6, 0));
        Assert.Equal("11:06", Assert.Single(changed));
        scene.Showcase(true);
        scene.RefreshClock(Local(11, 6, 1));
        Assert.Equal("11:06:01", scene.ReadClock().Text);
        scene.Showcase(false);
        scene.RefreshClock(Local(12, 6, 2));
        Assert.Equal("12:06", scene.ReadClock().Text);
        Assert.False(scene.ReadClock().Running);
    });

    [Fact]
    public Task StaticWallpaperOmitsAllTimeDependentWidgets() => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel();
        scene.Apply(new UserSettings { StaticComposition = true }, "");
        Assert.DoesNotContain(scene.Widgets, w => w.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Countdown);
        Assert.False(scene.ReadClock().Running);
        Assert.False(scene.ReadClock().Enabled);
    });

    [Fact]
    public Task ConcealResumeAndDisposeControlTheTimer() => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel(isEditable: true);
        scene.Apply(new UserSettings { PauseOnFullscreen = false }, "");
        Assert.True(scene.ReadClock().Running);
        scene.Conceal(true);
        Assert.False(scene.ReadClock().Running);
        scene.RefreshClock(DateTimeOffset.UnixEpoch);
        scene.Conceal(false);
        Assert.True(scene.ReadClock().Running);
        Assert.True(scene.ReadClock().Sample > DateTimeOffset.UnixEpoch);
        scene.Dispose();
        var stopped = scene.ReadClock();
        scene.RefreshClock(DateTimeOffset.UnixEpoch);
        Assert.False(stopped.Running);
        Assert.Equal(stopped.Sample, scene.ReadClock().Sample);
    });

    private static EditorViewModel Editor(TempDirectory temp)
    {
        var editor = new EditorViewModel(new SettingsService(temp.Path), new WeatherService(),
            new WallpaperService(Path.Combine(temp.Path, "Wallpapers")), new DialogService());
        editor.LoadFrom(new UserSettings { ShowSeconds = false, TimeFormat = DisplayOptions.Time12,
            Weather = false, PauseOnFullscreen = false, Template = TemplateCatalog.WinterId });
        return editor;
    }

    [Fact]
    public Task RestoreIsOneUndoStepAndPreservesDate() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = Editor(temp);
        var widget = editor.Preview.Widgets.Single(w => w.IsClock);
        widget.FaceIndex = (int)ClockFace.Flip;
        widget.Move(0, 0);
        widget.ToggleRemoval();
        var before = widget.Snapshot();
        var date = editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Date).Snapshot();
        editor.RestoreClockCommand.Execute(null);
        Assert.True(widget.Rendered && widget.AutoInk && editor.ShowSeconds);
        Assert.Equal(DisplayOptions.Time24, editor.TimeFormat);
        Assert.Equal((int)ClockFace.Digital, widget.FaceIndex);
        Assert.Equal(date, editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Date).Snapshot());
        editor.UndoCommand.Execute(null);
        Assert.Equal(before, editor.Preview.Widgets.Single(w => w.IsClock).Snapshot());
        Assert.False(editor.ShowSeconds);
        Assert.Equal(DisplayOptions.Time12, editor.TimeFormat);
        editor.RedoCommand.Execute(null);
        Assert.True(editor.Preview.ReadClock().Enabled);
    });

    [Fact]
    public Task LockedClockCannotBeReset() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = Editor(temp);
        var clock = editor.Preview.Widgets.Single(w => w.IsClock);
        clock.Locked = true;
        var before = clock.Snapshot();
        Assert.False(editor.RestoreClockCommand.CanExecute(null));
        editor.RestoreClockCommand.Execute(null);
        Assert.Equal(before, clock.Snapshot());
        Assert.False(editor.ShowSeconds);
    });

    [Fact]
    public Task PreviewCancelRestoresHiddenClock() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = Editor(temp);
        editor.Preview.Widgets.Single(w => w.IsClock).Visible = false;
        editor.BeginPreview();
        editor.RestoreClockCommand.Execute(null);
        Assert.True(editor.Preview.ReadClock().Enabled);
        editor.Revert();
        Assert.False(editor.Preview.ReadClock().Enabled);
        Assert.False(editor.ShowSeconds);
    });

    [Theory]
    [InlineData("healthy", true)]
    [InlineData("frozen", false)]
    [InlineData("hidden", false)]
    [InlineData("stale", false)]
    [InlineData("wrongText", false)]
    [InlineData("paused", false)]
    [InlineData("otherScene", false)]
    [InlineData("rewind", false)]
    public void ProbeSeparatesHiddenSecondsFromBrokenClocks(string state, bool healthy)
    {
        var now = Local(11);
        var first = new ClockReading(Guid.NewGuid(), 5, now, now, "11:05", true, true, true, false);
        var next = first with { Ticks = 6, Sample = now.AddSeconds(1), ReadAt = now.AddSeconds(1) };
        next = state switch
        {
            "frozen" => next with { Ticks = first.Ticks },
            "hidden" => next with { Enabled = false },
            "stale" => next with { ReadAt = now.AddSeconds(8) },
            "wrongText" => next with { Matches = false },
            "paused" => next with { Running = false },
            "otherScene" => next with { Scene = Guid.NewGuid() },
            "rewind" => next with { Sample = now.AddSeconds(-1) },
            _ => next
        };
        Assert.Equal(healthy, next.ProblemSince(first) == null);
    }
}
