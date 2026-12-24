using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class StageTwoTests
{
    [Theory]
    [InlineData(WidgetKind.Countdown)]
    [InlineData(WidgetKind.Label)]
    [InlineData(WidgetKind.Salad)]
    [InlineData(WidgetKind.Clock)]
    [InlineData(WidgetKind.Date)]
    [InlineData(WidgetKind.Decoration)]
    [InlineData(WidgetKind.Greeting)]
    [InlineData(WidgetKind.Weather)]
    public void FullBoundsSurviveResizeAndInvalidCoordinates(WidgetKind kind)
    {
        var spec = new WidgetSpec { Kind = kind, Size = 9999, X = 1280, Y = 720, Text = new string('Я', 120) };
        spec.Clamp();
        Assert.InRange(spec.X, 0, 1280 - spec.Width);
        Assert.InRange(spec.Y, 0, 720 - spec.Height);
        Assert.Equal(spec.MaxSize, spec.Size);
        spec.X = double.NaN;
        spec.Y = double.NegativeInfinity;
        spec.Clamp();
        Assert.Equal(0d, spec.X);
        Assert.Equal(0d, spec.Y);
    }

    [Theory]
    [InlineData(Backdrop.None, 100, 0.0)]
    [InlineData(Backdrop.Glass, 0, 0.0)]
    [InlineData(Backdrop.Dark, 37, 0.37)]
    [InlineData(Backdrop.Template, 101, 1.0)]
    public void SurfaceNeverChangesInk(Backdrop style, int opacity, double expected)
    {
        var row = new WidgetSpec { Background = style, Opacity = opacity, Color = "#BADA55" };
        row.Clamp();
        Assert.Equal(expected, row.Alpha, 6);
        Assert.Equal(1d, row.InkOpacity);
        Assert.Equal("#BADA55", row.Color);
    }

    [Fact]
    public void UpgradeLegacyPositionsAndVisibility()
    {
        var settings = new UserSettings { Date = false, Clock = true, ShowLabels = false };
        settings.Labels.Add(new() { Text = "Привет" });
        settings.Placements.Add(new() { Id = "clock", X = 10, Y = 13 });
        var widgets = WidgetCatalog.Build(settings);
        Assert.Equal(16, widgets.Count);
        Assert.All(widgets, w => Assert.Equal(Backdrop.None, w.Background));
        Assert.False(widgets.Single(w => w.Kind == WidgetKind.Label).Visible);
        Assert.False(widgets.Single(w => w.Kind == WidgetKind.Date).Visible);
        Assert.Equal(10d, widgets.Single(w => w.Kind == WidgetKind.Clock).X);
    }

    [Fact]
    public void StylesSurviveRealSettingsAndDeepCopy()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        var settings = new UserSettings();
        settings.Labels.Add(new() { Text = "Декабрь" });
        var widgets = WidgetCatalog.Build(settings);
        var label = widgets.Single(w => w.Kind == WidgetKind.Label);
        label.Background = Backdrop.Template;
        label.Color = "#FAD399";
        label.Opacity = 37;
        widgets[0].Removed = true;
        WidgetCatalog.Store(settings, widgets);
        store.Save(settings);
        var snapshot = store.Load().Settings;
        var copy = snapshot.Copy();
        copy.Widgets.Clear();
        var loaded = WidgetCatalog.Build(snapshot);
        Assert.Equal(label, loaded.Single(w => w.Kind == WidgetKind.Label));
        Assert.True(loaded[0].Removed);
        Assert.False(loaded[0].Visible);
    }

    [Fact]
    public Task CancelRestoresSelectionAndLeavesSavedBytesIntact() => OnSta(() =>
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        using var editor = MakeEditor(temp, store);
        editor.LoadFrom(new UserSettings { City = "Тула", Date = false });
        editor.AutoSaveEnabled = true;
        editor.AddLabelCommand.Execute(null);
        editor.Preview.Selected!.Text = "До";
        editor.FlushPendingSave();
        var saved = File.ReadAllBytes(store.SettingsPath);
        editor.BeginPreview();
        editor.BeginPreview();
        editor.Preview.Selected.Text = "После";
        editor.Preview.Selected.StyleIndex = 2;
        editor.Preview.Selected.Move(1000, 690);
        editor.City = "Пермь";
        editor.ShowSnow = false;
        editor.SelectedTemplate = TemplateCatalog.GetById("winter");
        editor.AddLabelCommand.Execute(null);
        editor.FlushPendingSave();
        Assert.False(editor.SaveCommand.CanExecute(null));
        editor.Revert();
        Assert.False(editor.InPreview);
        Assert.Equal("Тула", editor.City);
        Assert.Equal("До", editor.Preview.Selected!.Text);
        Assert.Equal(0, editor.Preview.Selected.StyleIndex);
        Assert.Equal("classic", editor.SelectedTemplate.Id);
        Assert.True(editor.ShowSnow);
        Assert.Single(editor.CreateSettingsSnapshot().Labels);
        Assert.Equal(saved, File.ReadAllBytes(store.SettingsPath));
    });

    [Fact]
    public Task AcceptPersistsAndRemovedBuiltInCanReturn() => OnSta(() =>
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        using var editor = MakeEditor(temp, store);
        editor.AutoSaveEnabled = true;
        editor.BeginPreview();
        var clock = editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Clock);
        clock.StyleIndex = 1;
        clock.Opacity = 18;
        clock.ToggleRemoval();
        editor.Commit();
        var saved = WidgetCatalog.Build(store.Load().Settings).Single(w => w.Kind == WidgetKind.Clock);
        Assert.True(saved.Removed);
        Assert.False(saved.Visible);
        clock.ToggleRemoval();
        Assert.True(clock.Visible);
        Assert.Equal(18, clock.Opacity);
    });

    [Fact]
    public Task TransparentLayerHasNoOpaqueCornersAndRendersInk() => OnSta(() =>
    {
        var settings = new UserSettings { Snow = false, PauseOnFullscreen = false };
        var rows = WidgetCatalog.Build(settings);
        foreach (var row in rows) row.Visible = row.Kind == WidgetKind.Clock;
        WidgetCatalog.Store(settings, rows);
        using var scene = new SceneViewModel();
        scene.Apply(settings, "");
        var control = new SceneView { DataContext = scene };
        control.Measure(new Size(1280, 720));
        control.Arrange(new Rect(0, 0, 1280, 720));
        control.UpdateLayout();
        var bitmap = new RenderTargetBitmap(1280, 720, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(control);
        var pixels = new byte[1280 * 720 * 4];
        bitmap.CopyPixels(pixels, 1280 * 4, 0);
        var clock = rows.Single(w => w.Kind == WidgetKind.Clock);
        int Alpha(int x, int y) => pixels[4 * (1280 * y + x) + 3];
        Assert.Equal(0, Alpha((int)clock.X + 2, (int)clock.Y + 2));
        Assert.Equal(0, Alpha(0, 0));
        Assert.Contains(Enumerable.Range(0, pixels.Length / 4), i => pixels[i * 4 + 3] > 200);
        control.DataContext = null;
    });

    [Fact]
    public async Task CachedWeatherKeepsErrorAndNeverMixesCities()
    {
        using var temp = new TempDirectory();
        var ok = new CachedWeatherService(new Forecast(WeatherResult.Success("Тула +3 °C")), temp.Path);
        await ok.GetAsync("Тула");
        var offline = new CachedWeatherService(new Forecast(WeatherResult.Fail(WeatherStatus.NoNetwork, "Нет сети")), temp.Path);
        var same = await offline.GetAsync(" тула ");
        Assert.False(same.IsSuccess);
        Assert.Contains("кэш", same.Text);
        Assert.Contains("Нет сети", same.Message);
        Assert.Empty((await offline.GetAsync("Киров")).Text);
    }

    private static EditorViewModel MakeEditor(TempDirectory temp, SettingsService store) =>
        new(store, new Forecast(WeatherResult.Success("Ясно")),
            new WallpaperService(Path.Combine(temp.Path, "Wallpapers")), new DialogService());

    private sealed class Forecast(WeatherResult result) : IWeatherService
    {
        public Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default)
            => Task.FromResult(result);
    }

    internal static Task OnSta(Action test)
    {
        var completed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { test(); completed.TrySetResult(true); }
            catch (Exception ex) { completed.TrySetException(ex); }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completed.Task.WaitAsync(TimeSpan.FromSeconds(20));
    }
}
