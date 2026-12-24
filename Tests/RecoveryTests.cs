using System.IO;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class RecoveryTests
{
    private static string Photo(TempDirectory folder, bool valid = true)
    {
        var dir = Directory.CreateDirectory(Path.Combine(folder.Path, "Wallpapers")).FullName;
        var path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".png");
        if (valid)
        {
            using var input = typeof(TemplateCatalog).Assembly.GetManifestResourceStream(
                "NovogodniyRabochiyStol.Assets.Scenes.winter.dish.png")!;
            using var output = File.Create(path);
            input.CopyTo(output);
        }
        else File.WriteAllText(path, "not a photo");
        return path;
    }

    private static void Put(TempDirectory temp, string name, UserSettings data) =>
        File.WriteAllText(Path.Combine(temp.Path, name), JsonSerializer.Serialize(data));

    [Theory]
    [InlineData("settings.json.bak")]
    [InlineData("settings.before-diamond.json")]
    [InlineData("settings.before-signature.json")]
    public void MissingProfileCanUseEachCopyWithoutWriting(string source)
    {
        using var temp = new TempDirectory();
        Put(temp, source, new UserSettings { City = "Рыбинск" });
        var store = new SettingsService(temp.Path);
        var loaded = store.Load();
        Assert.True(loaded.HasError);
        Assert.Equal("Рыбинск", loaded.BackupSettings?.City);
        Assert.Contains(source, loaded.ErrorMessage ?? "");
        Assert.False(File.Exists(store.SettingsPath));
        Assert.Single(Directory.GetFiles(temp.Path));
    }

    [Theory]
    [InlineData("settings.json")]
    [InlineData("settings.json.bak")]
    [InlineData("settings.before-diamond.json")]
    [InlineData("settings.before-signature.json")]
    public void CleanupPreservesTrackedPhotoInEveryGeneration(string source)
    {
        using var temp = new TempDirectory();
        var keep = Photo(temp, false);
        var other = Photo(temp, false);
        Put(temp, source, new UserSettings { CustomWallpaper = keep });
        new WallpaperService(Path.GetDirectoryName(keep)!).CleanupUnused(null);
        Assert.True(File.Exists(keep));
        Assert.False(File.Exists(other));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"SchemaVersion\":999}")]
    public void UnreadableCopyStopsCleanupAndStillAllowsOlderRecovery(string broken)
    {
        using var temp = new TempDirectory();
        var keep = Photo(temp, false);
        File.WriteAllText(Path.Combine(temp.Path, "settings.before-diamond.json"), broken);
        Put(temp, "settings.before-signature.json", new UserSettings { City = "Омск" });
        new WallpaperService(Path.GetDirectoryName(keep)!).CleanupUnused(null);
        Assert.True(File.Exists(keep));
        var entries = new SceneRecovery(temp.Path).Inspect();
        Assert.Null(entries.Single(e => e.Source.FileName == "settings.before-diamond.json").Scene);
        Assert.Equal("Омск", new SettingsService(temp.Path).Load().BackupSettings?.City);
    }

    [Fact]
    public void FallbackOrderIsPreviousThenDiamondThenSignature()
    {
        using var temp = new TempDirectory();
        Put(temp, "settings.before-signature.json", new UserSettings { City = "Уфа" });
        Put(temp, "settings.before-diamond.json", new UserSettings { City = "Тула" });
        Put(temp, "settings.json.bak", new UserSettings { City = "Москва" });
        var store = new SettingsService(temp.Path);
        Assert.Equal("Москва", store.Load().BackupSettings?.City);
        File.WriteAllText(store.BackupPath, "{");
        Assert.Equal("Тула", store.Load().BackupSettings?.City);
    }

    [Fact]
    public void DamagedMainGoesToQuarantineAndDoesNotReplaceGoodBackup()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        Put(temp, "settings.json.bak", new UserSettings { City = "Псков" });
        File.WriteAllText(store.SettingsPath, "broken");
        var previous = File.ReadAllBytes(store.BackupPath);
        store.Save(new UserSettings { City = "Истра" });
        Assert.Equal("Истра", store.Load().Settings.City);
        Assert.Equal(previous, File.ReadAllBytes(store.BackupPath));
        Assert.Equal("broken", File.ReadAllText(Assert.Single(Directory.GetFiles(temp.Path, "settings.corrupted-*.json"))));
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
    }

    [Fact]
    public void LockedProfileDoesNotBecomeCorrupted()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        store.Save(new UserSettings { City = "Сочи" });
        using (File.Open(store.SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => store.Save(new UserSettings { City = "Омск" }));
        Assert.Equal("Сочи", store.Load().Settings.City);
        Assert.Empty(Directory.GetFiles(temp.Path, "settings.corrupted-*.json"));
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
    }

    [Fact]
    public void BlockedCheckpointPathDoesNotReplaceSettingsOrLeaveStageFiles()
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        store.Save(new UserSettings { City = "Москва" });
        Directory.CreateDirectory(Path.Combine(temp.Path,"settings.before-diamond.json"));
        var error = Record.Exception(() => store.Save(new UserSettings { City = "Тула" }));
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Equal("Москва", store.Load().Settings.City);
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
    }

    [Fact]
    public void InspectExcludesUnavailableImageAndKeepsOtherCards()
    {
        using var temp = new TempDirectory();
        var photo = Photo(temp, false);
        Put(temp, "settings.json.bak", new UserSettings { CustomWallpaper = photo });
        Put(temp, "settings.before-diamond.json", new UserSettings { Template = TemplateCatalog.WinterId });
        File.Delete(photo);
        var list = new SceneRecovery(temp.Path).Inspect();
        Assert.Null(list[0].Scene);
        Assert.Equal(TemplateCatalog.WinterId, list[1].Scene?.Template);
        Assert.Equal(SceneRecovery.Sources.Count, list.Count);
    }

    [Fact]
    public void ManualPointNeedsExplicitReplacement()
    {
        using var temp = new TempDirectory();
        var service = new SceneRecovery(temp.Path);
        service.SavePoint(new UserSettings { City = "Пермь" }, false);
        var bytes = File.ReadAllBytes(service.Point);
        Assert.ThrowsAny<IOException>(() => service.SavePoint(new UserSettings(), false));
        Assert.Equal(bytes, File.ReadAllBytes(service.Point));
        service.SavePoint(new UserSettings { City = "Тула" }, true);
        var scene = WinterProject.Read(service.Point, new WallpaperService(Path.Combine(temp.Path, "Wallpapers")));
        Assert.Equal("Тула", scene.City);
        Assert.Empty(Directory.GetDirectories(temp.Path, "verify-*"));
    }

    [Fact]
    public Task DamagedPhotoCannotReplaceManualPoint() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        var service = new SceneRecovery(temp.Path);
        service.SavePoint(new UserSettings(), false);
        var original = File.ReadAllBytes(service.Point);
        var source = new UserSettings { CustomWallpaper = Photo(temp, false) };
        Assert.Throws<InvalidDataException>(() => service.SavePoint(source, true));
        Assert.Equal(original, File.ReadAllBytes(service.Point));
        Assert.Empty(Directory.GetDirectories(temp.Path, "verify-*"));
    });

    [Fact]
    public Task PointIsIndependentFromTheImportedPhoto() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        var service = new SceneRecovery(temp.Path);
        var original = Photo(temp);
        var bytes = File.ReadAllBytes(original);
        var project = new UserSettings { CustomWallpaper = original, ShowSeconds = true, PhotoOnly = true };
        project.Labels.Add(new LabelItem { Text = "До встречи!", IsVisible = false });
        service.SavePoint(project, false);
        File.Delete(original);
        var restored = WinterProject.Read(service.Point, new WallpaperService(Path.Combine(temp.Path, "Wallpapers")));
        Assert.Equal(bytes, File.ReadAllBytes(restored.CustomWallpaper));
        Assert.True(restored.PhotoOnly && restored.ShowSeconds);
        Assert.False(Assert.Single(restored.Labels).IsVisible);
        Assert.Empty(Directory.GetDirectories(temp.Path, "verify-*"));
    });

    [Fact]
    public Task RecoveredSceneStaysInPreviewUntilCommit() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        var store = new SettingsService(temp.Path);
        store.Save(new UserSettings { City = "Омск", Weather = false, PauseOnFullscreen = false });
        using var editor = new EditorViewModel(store, new WeatherService(),
            new WallpaperService(Path.Combine(temp.Path, "Wallpapers")), new DialogService());
        editor.LoadFrom(store.Load().Settings);
        editor.AutoSaveEnabled = true;
        var bytes = File.ReadAllBytes(store.SettingsPath);
        var recovered = new UserSettings
        {
            City = "Тула", Template = "winter", ShowSeconds = true, StartLayerOnLaunch = true, AutoStart = true,
            Effects = new SceneEffects { Video = true, VideoPath = "movie.mp4", Playlist = true, Shortcuts = true }
        };
        editor.PreviewRecovery(recovered);
        Assert.True(editor.InPreview && editor.ShowSeconds);
        Assert.Equal("Тула", editor.City);
        Assert.False(editor.Advanced.StartLayerOnLaunch || editor.Advanced.AutoStart || editor.Video || editor.Playlist || editor.Shortcuts);
        Assert.Equal(bytes, File.ReadAllBytes(store.SettingsPath));
        Assert.Throws<InvalidOperationException>(() => editor.PreviewRecovery(recovered));
        editor.Revert();
        Assert.Equal("Омск", editor.City);
        Assert.Equal(bytes, File.ReadAllBytes(store.SettingsPath));
        editor.PreviewRecovery(recovered);
        editor.Commit();
        Assert.False(editor.InPreview);
        Assert.Equal("Тула", store.Load().Settings.City);
        Assert.Equal(bytes, File.ReadAllBytes(store.BackupPath));
    });

    [Fact]
    public Task MissingPictureCannotStartPreview() => StageTwoTests.OnSta(() =>
    {
        using var temp = new TempDirectory();
        using var editor = new EditorViewModel(new SettingsService(temp.Path), new WeatherService(),
            new WallpaperService(Path.Combine(temp.Path, "Wallpapers")), new DialogService());
        var before = editor.City;
        var source = new UserSettings { City = "Сочи", CustomWallpaper = Path.Combine(temp.Path, "missing.jpg") };
        Assert.Throws<InvalidDataException>(() => editor.PreviewRecovery(source));
        Assert.False(editor.InPreview);
        Assert.Equal(before, editor.City);
    });
}
