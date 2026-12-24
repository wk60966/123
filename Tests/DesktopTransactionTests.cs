using System.IO;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class DesktopTransactionTests : IDisposable
{
    private readonly TempDirectory _dir = new();
    private readonly TestPlatform _windows = new();
    private readonly TestLayer _layer = new();
    private readonly DesktopApplyCoordinator _coordinator;
    private readonly WallpaperState _original;
    private string Journal => Path.Combine(_dir.Path, "Backup", "backup.json");

    public DesktopTransactionTests()
    {
        var path = Path.Combine(_dir.Path, "Исходное фото.jpg");
        File.WriteAllText(path, "initial bytes");
        _original = new WallpaperState(path, WallpaperPosition.Fit);
        _windows.State = _original;
        _coordinator = CreateCoordinator();
    }

    private DesktopApplyCoordinator CreateCoordinator() =>
        new(new DesktopBackgroundService(_dir.Path, _windows), _layer);

    private DesktopBackgroundResult Apply(string text = "A") =>
        _coordinator.Apply(new UserSettings { Greeting = text }, "weather " + text);

    [Fact]
    public void ReapplyThenRestoreAfterRestart_PreservesInitialWallpaper()
    {
        Assert.True(Apply().Success);
        var first = _windows.State.Path;
        Assert.True(Apply("B").Success);
        Assert.False(File.Exists(first));
        Assert.Equal("B", _layer.Current!.Settings.Greeting);
        Assert.True(CreateCoordinator().Restore().Success);
        Assert.Equal(_original, _windows.State);
        Assert.True(File.Exists(_windows.State.Path));
        Assert.False(File.Exists(Journal));
        Assert.False(_layer.IsRunning);
    }

    [Fact]
    public void SavedSettingsAndInputImage_AreNotLostWhenLayerOmitsBackground()
    {
        var input = new UserSettings { CustomWallpaper = _original.Path };
        var settingsPath = Path.Combine(_dir.Path, "settings.json");
        File.WriteAllText(settingsPath, "{\"Clock\":false}");
        Assert.True(_coordinator.Apply(input, "").Success);
        Assert.Equal(_original.Path, input.CustomWallpaper);
        Assert.Equal("", _layer.Current!.Settings.CustomWallpaper);
        using var doc = JsonDocument.Parse(File.ReadAllText(Journal));
        Assert.Equal(File.ReadAllText(settingsPath), doc.RootElement.GetProperty("SettingsBeforeApply").GetString());
        Assert.Equal(_original.Path, doc.RootElement.GetProperty("AppliedSettings").GetProperty("CustomWallpaper").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingOrReplacedOriginal_RestoresFromPersistentCopy(bool delete)
    {
        Assert.True(Apply().Success);
        if (delete) File.Delete(_original.Path);
        else File.WriteAllText(_original.Path, "edited outside the application");
        Assert.True(_coordinator.Restore().Success);
        var fallback = _windows.State.Path;
        Assert.NotEqual(_original.Path, fallback);
        Assert.Equal("initial bytes", File.ReadAllText(fallback));
        Assert.True(Apply("B").Success);
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal("initial bytes", File.ReadAllText(_windows.State.Path));
        Assert.True(File.Exists(fallback));
        if (!delete) Assert.Equal("edited outside the application", File.ReadAllText(_original.Path));
    }

    [Fact]
    public void LayerRejectsFirstStart_DoesNotWriteToWindows()
    {
        _layer.RejectNext = true;
        Assert.False(Apply().Success);
        Assert.Equal(0, _windows.Writes);
        Assert.False(_layer.IsRunning);
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public void FailureAfterPartialLayerUpdate_RestoresSceneAndOldJournal()
    {
        Assert.True(Apply().Success);
        var old = File.ReadAllBytes(Journal);
        var first = _windows.State;
        _layer.RejectNext = true;
        Assert.False(Apply("B").Success);
        Assert.Equal(1, _windows.Writes);
        Assert.Equal(first, _windows.State);
        Assert.Equal("A", _layer.Current!.Settings.Greeting);
        Assert.Equal("weather A", _layer.Current.WeatherText);
        Assert.Equal(old, File.ReadAllBytes(Journal));
    }

    [Fact]
    public void ExceptionAfterChangingWindows_RollsBackToAThenRestoresOriginal()
    {
        Assert.True(Apply().Success);
        var first = _windows.State;
        _windows.FailuresLeft = 1;
        Assert.False(Apply("B").Success);
        Assert.Equal(first, _windows.State);
        Assert.True(File.Exists(first.Path));
        Assert.Equal("A", _layer.Current!.Settings.Greeting);
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal(_original, _windows.State);
    }

    [Fact]
    public void LostLayerAfterWrite_RollsBackBothParts()
    {
        _windows.AfterNextWrite = () => _layer.Stop();
        Assert.False(Apply().Success);
        Assert.Equal(_original, _windows.State);
        Assert.False(_layer.IsRunning);
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public void SilentWindowsRejection_DetectedByReadback()
    {
        _windows.IgnoreNext = true;
        Assert.False(Apply().Success);
        Assert.Equal(2, _windows.Writes);
        Assert.False(_layer.IsRunning);
        Assert.Equal(_original, _windows.State);
    }

    [Fact]
    public void FailedRestore_LeavesLayerAndJournalAvailableForRetry()
    {
        Assert.True(Apply().Success);
        var installed = _windows.State;
        _windows.FailuresLeft = 1;
        Assert.False(_coordinator.Restore().Success);
        Assert.Equal(installed, _windows.State);
        Assert.True(_layer.IsRunning);
        Assert.Equal(0, _layer.Stops);
        Assert.True(File.Exists(Journal));
        Assert.True(_coordinator.Restore().Success);
    }

    [Fact]
    public void FailedLayerStop_CompensatesRestore()
    {
        Assert.True(Apply().Success);
        var installed = _windows.State;
        _layer.FailStopOnce = true;
        Assert.False(_coordinator.Restore().Success);
        Assert.True(_layer.IsHealthy);
        Assert.Equal(installed, _windows.State);
        Assert.True(_coordinator.Restore().Success);
    }

    [Fact]
    public void FailedCompensation_BlocksNextApplyButAllowsRecovery()
    {
        _windows.FailuresLeft = 2;
        var failure = Apply();
        Assert.False(failure.Success);
        Assert.Contains("Откат не завершён", failure.Message);
        var pending = File.ReadAllBytes(Journal);
        Assert.False(Apply("B").Success);
        Assert.Equal(pending, File.ReadAllBytes(Journal));
        Assert.True(CreateCoordinator().Restore().Success);
        Assert.Equal(_original, _windows.State);
    }

    [Theory]
    [InlineData("{broken")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("{\"Version\":99}")]
    public void BadJournal_NeverOverwritten(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Journal)!);
        File.WriteAllText(Journal, content);
        Assert.False(Apply().Success);
        Assert.False(_coordinator.Restore().Success);
        Assert.Equal(content, File.ReadAllText(Journal));
        Assert.Equal(0, _windows.Writes);
        Assert.Equal(0, _layer.Starts);
    }

    [Fact]
    public void BackupUnavailableAndOriginalGone_RefusesToReplaceActiveWallpaper()
    {
        Assert.True(Apply().Success);
        var installed = _windows.State;
        File.Delete(_original.Path);
        using var doc = JsonDocument.Parse(File.ReadAllText(Journal));
        var copy = doc.RootElement.GetProperty("Original").GetProperty("CopyPath").GetString()!;
        File.WriteAllText(copy, "wrong bytes");
        Assert.False(Apply("B").Success);
        Assert.False(_coordinator.Restore().Success);
        Assert.Equal(installed, _windows.State);
        Assert.True(_layer.IsRunning);
        Assert.True(File.Exists(Journal));
    }

    [Fact]
    public void LegacyV3Backup_IsNeverDeletedWhileInUse()
    {
        var folder = Path.GetDirectoryName(Journal)!;
        Directory.CreateDirectory(folder);
        var copy = Path.Combine(folder, "original-wallpaper.png");
        File.WriteAllText(copy, "v3 png");
        File.WriteAllText(Journal, JsonSerializer.Serialize(new
        {
            OriginalPath = _original.Path, OriginalCopyPath = copy,
            WallpaperStyle = "6", TileWallpaper = "0", OriginalUnknown = false
        }));
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal(copy, _windows.State.Path);
        Assert.True(File.Exists(copy));
        Assert.Equal(WallpaperPosition.Fit, _windows.State.Position);
    }

    [Fact]
    public void SolidColor_RoundTripsWithoutInventingAnImage()
    {
        var solid = new WallpaperState("", WallpaperPosition.Center, 0x123456);
        _windows.State = solid;
        Assert.True(Apply().Success);
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal(solid, _windows.State);
    }

    [Fact]
    public void RenderFailure_ChangesNeitherLayerNorDesktop()
    {
        _windows.FailRender = true;
        Assert.False(Apply().Success);
        Assert.Equal(0, _windows.Writes);
        Assert.Equal(0, _layer.Starts);
        Assert.Empty(Directory.GetFiles(Path.Combine(_dir.Path, "Applied")));
    }

    [Fact]
    public void FilesNotOwnedByOperation_AreKept()
    {
        Assert.True(Apply().Success);
        var note = Path.Combine(_dir.Path, "Applied", "notes.txt");
        var extra = Path.Combine(_dir.Path, "Backup", "manual.jpg");
        File.WriteAllText(note, "keep");
        File.WriteAllText(extra, "keep");
        Assert.True(Apply("B").Success);
        Assert.True(_coordinator.Restore().Success);
        Assert.True(File.Exists(note));
        Assert.True(File.Exists(extra));
    }

    [Fact]
    public void NestedOperation_CannotOverwriteCurrentTransaction()
    {
        DesktopBackgroundResult? nested = null;
        _windows.AfterNextWrite = () => nested = Apply("B");
        Assert.True(Apply().Success);
        Assert.NotNull(nested);
        Assert.False(nested.Success);
        Assert.Equal(1, _windows.Writes);
        Assert.Equal("A", _layer.Current!.Settings.Greeting);
    }

    [Fact]
    public void ExtensionlessWindowsCache_RestoredCopyHasUsableExtension()
    {
        var path = Path.Combine(_dir.Path, "TranscodedWallpaper");
        File.WriteAllBytes(path, new byte[] { 0xFF, 0xD8, 0xFF, 1, 2, 3, 4, 5 });
        _windows.State = new WallpaperState(path, WallpaperPosition.Fit);
        Assert.True(Apply().Success);
        File.Delete(path);
        Assert.True(_coordinator.Restore().Success);
        Assert.EndsWith(".jpg", _windows.State.Path);
        Assert.True(File.Exists(_windows.State.Path));
    }

    [Fact]
    public void Cleanup_PreservesFilesReferencedBySettingsBackupAndPendingSession()
    {
        var folder = Path.Combine(_dir.Path, "Wallpapers");
        Directory.CreateDirectory(folder);
        var previous = Path.Combine(folder, $"{Guid.NewGuid():N}.jpg");
        var other = Path.Combine(folder, $"{Guid.NewGuid():N}.png");
        var personal = Path.Combine(folder, "personal.png");
        foreach (var item in new[] { previous, other, personal }) File.WriteAllText(item, "image");
        var service = new WallpaperService(folder);
        File.WriteAllText(Path.Combine(_dir.Path, "settings.json.bak"),
            JsonSerializer.Serialize(new UserSettings { CustomWallpaper = previous }));
        Assert.True(Apply().Success);
        service.CleanupUnused(null);
        Assert.True(File.Exists(other));
        Assert.True(_coordinator.Restore().Success);
        service.CleanupUnused(null);
        Assert.True(File.Exists(previous));
        Assert.True(File.Exists(personal));
        Assert.False(File.Exists(other));
    }

    [Fact]
    public void StaticModeUsesSameOriginalAndNeverNeedsExplorer()
    {
        var service = new DesktopBackgroundService(_dir.Path, _windows);
        var source = new UserSettings { Greeting = "Открытка" };
        Assert.True(service.ApplyStatic(source).Success);
        Assert.True(_windows.LastStatic);
        Assert.False(source.StaticComposition);
        Assert.Equal(0, _layer.Starts);
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal(_original, _windows.State);
    }

    [Fact]
    public void StaticFailurePreservesActiveDesktopAndJournal()
    {
        Assert.True(Apply().Success);
        var previous = _windows.State;
        var bytes = File.ReadAllBytes(Journal);
        _windows.FailuresLeft = 1;
        var service = new DesktopBackgroundService(_dir.Path, _windows);
        Assert.False(service.ApplyStatic(new UserSettings()).Success);
        Assert.Equal(previous, _windows.State);
        Assert.True(_layer.IsRunning);
        Assert.Equal(bytes, File.ReadAllBytes(Journal));
    }

    public void Dispose()
    {
        _layer.Dispose();
        _dir.Dispose();
    }

    [Fact]
    public void DefenseIsASeparateLayerAndNeverWritesToWindows()
    {
        var source = new UserSettings();
        Assert.True(_coordinator.Present(source, "Казань").Success);
        Assert.True(_layer.Current!.Settings.DrawBackdrop);
        Assert.False(source.DrawBackdrop);
        Assert.True(_coordinator.Present(new UserSettings { Template = "winter" }, "").Success);
        _layer.Stop();
        Assert.Equal(_original, _windows.State);
        Assert.Equal(0, _windows.Writes);
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public void FailedDefenseKeepsThePreviousScene()
    {
        Assert.True(_coordinator.Present(new UserSettings { Greeting = "A" }, "Снег").Success);
        _layer.RejectNext = true;
        Assert.False(_coordinator.Present(new UserSettings { Greeting = "B" }, "").Success);
        Assert.Equal("A", _layer.Current!.Settings.Greeting);
        Assert.Equal("Снег", _layer.Current.WeatherText);
        Assert.Equal(0, _windows.Writes);
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public void DefenseRequiresResolutionOfOldJournal()
    {
        Assert.True(Apply().Success);
        var journal = File.ReadAllBytes(Journal);
        var count = _windows.Writes;
        Assert.False(_coordinator.Present(new UserSettings(), "").Success);
        Assert.Equal(count, _windows.Writes);
        Assert.Equal(journal, File.ReadAllBytes(Journal));
        Assert.True(_coordinator.Restore().Success);
        Assert.Equal(_original, _windows.State);
    }

    private sealed class TestPlatform : IWallpaperPlatform
    {
        public WallpaperState State { get; set; } = new("", WallpaperPosition.Center, 0);
        public int Writes { get; private set; }
        public int FailuresLeft { get; set; }
        public bool IgnoreNext { get; set; }
        public bool LastStatic { get; private set; }
        public bool FailRender { get; set; }
        public Action? AfterNextWrite { get; set; }
        public WallpaperState Read() => State;

        public void Write(WallpaperState state)
        {
            Writes++;
            if (!IgnoreNext) State = state;
            IgnoreNext = false;
            var callback = AfterNextWrite;
            AfterNextWrite = null;
            callback?.Invoke();
            if (FailuresLeft > 0)
            {
                FailuresLeft--;
                throw new IOException("Смоделирован частичный отказ записи.");
            }
        }

        public void Render(UserSettings settings, string target)
        {
            LastStatic = settings.StaticComposition;
            File.WriteAllText(target, settings.Greeting);
            if (FailRender) throw new IOException("Ошибка кодирования изображения.");
        }
    }

    private sealed class TestLayer : IDesktopLayerService
    {
        public LayerSnapshot? Current { get; private set; }
        public bool RejectNext { get; set; }
        public bool FailStopOnce { get; set; }
        public int Starts { get; private set; }
        public int Stops { get; private set; }
        public bool IsRunning => Current != null;
        public bool IsHealthy => IsRunning;
        public string Description => "Тестовый слой";
        public event EventHandler? StateChanged;
        public LayerSnapshot? Capture() => Current;

        public bool Start(UserSettings settings, string weatherText, out string error)
        {
            Starts++;
            Current = new LayerSnapshot(settings, weatherText);
            StateChanged?.Invoke(this, EventArgs.Empty);
            var reject = RejectNext;
            RejectNext = false;
            error = reject ? "Ошибка размещения" : "";
            return !reject;
        }

        public void UpdateWeather(string weatherText)
        {
            if (Current != null) Current = Current with { WeatherText = weatherText };
        }

        public void Stop()
        {
            Stops++;
            Current = null;
            StateChanged?.Invoke(this, EventArgs.Empty);
            if (FailStopOnce)
            {
                FailStopOnce = false;
                throw new InvalidOperationException("Ошибка остановки слоя");
            }
        }

        public void Dispose() => Stop();
    }
}
