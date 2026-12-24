using System.IO;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class SettingsServiceTests
{
    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaultsWithoutError()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);

        var result = service.Load();

        Assert.False(result.HasError);
        Assert.Equal(TemplateCatalog.ClassicId, result.Settings.Template);
        Assert.Equal(2, result.Settings.SnowIntensity);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsValues()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        var settings = new UserSettings
        {
            Template = TemplateCatalog.WinterId,
            Snow = false,
            SnowIntensity = 3,
            City = "Казань",
            Greeting = "Привет",
            TimeFormat = DisplayOptions.Time12,
            ShowSeconds = true,
            ClockFontSize = 80
        };
        settings.Labels.Add(new LabelItem { Text = "Надпись", FontSize = 30, X = 10, Y = 20 });
        settings.Placements.Add(new WidgetPlacement { Id = WidgetLayout.Clock, X = 300, Y = 200 });

        service.Save(settings);
        var loaded = service.Load();

        Assert.False(loaded.HasError);
        Assert.Equal(TemplateCatalog.WinterId, loaded.Settings.Template);
        Assert.False(loaded.Settings.Snow);
        Assert.Equal(3, loaded.Settings.SnowIntensity);
        Assert.Equal("Казань", loaded.Settings.City);
        Assert.Equal(DisplayOptions.Time12, loaded.Settings.TimeFormat);
        Assert.True(loaded.Settings.ShowSeconds);
        Assert.Equal(80, loaded.Settings.ClockFontSize);
        Assert.Single(loaded.Settings.Labels);
        Assert.Equal("Надпись", loaded.Settings.Labels[0].Text);
        Assert.Single(loaded.Settings.Placements);
        Assert.Equal(300, loaded.Settings.Placements[0].X);
    }

    [Theory]
    [InlineData("{ это не json")]
    [InlineData("")]
    [InlineData("null")]
    public void Load_WhenFileBroken_ReportsErrorAndDefaults(string content)
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        File.WriteAllText(service.SettingsPath, content);

        var result = service.Load();

        Assert.True(result.HasError);
        Assert.NotNull(result.ErrorMessage);
        Assert.Equal(TemplateCatalog.ClassicId, result.Settings.Template);
        Assert.Null(result.BackupSettings);
        Assert.True(File.Exists(service.SettingsPath), "Повреждённый файл не должен удаляться при чтении.");
    }

    [Fact]
    public void Load_WhenFileTooLarge_ReportsError()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        File.WriteAllText(service.SettingsPath, new string(' ', 1_100_000));

        Assert.True(service.Load().HasError);
    }

    [Fact]
    public void Load_WhenBrokenButBackupIsValid_OffersBackupSettings()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        service.Save(new UserSettings { City = "Сочи" });
        service.Save(new UserSettings { City = "Омск" });
        Assert.True(File.Exists(service.BackupPath));

        File.WriteAllText(service.SettingsPath, "{ broken");
        var result = service.Load();

        Assert.True(result.HasError);
        Assert.NotNull(result.BackupSettings);
        Assert.Equal("Сочи", result.BackupSettings!.City);
    }

    [Fact]
    public void Save_WhenCurrentFileBroken_KeepsGoodBackupAndStoresBrokenFileSeparately()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        service.Save(new UserSettings { City = "Сочи" });
        service.Save(new UserSettings { City = "Омск" });
        File.WriteAllText(service.SettingsPath, "{ broken");

        service.Save(new UserSettings { City = "Тула" });

        var loaded = service.Load();
        Assert.False(loaded.HasError);
        Assert.Equal("Тула", loaded.Settings.City);
        Assert.Single(Directory.GetFiles(dir.Path, "settings.corrupted-*.json"));

        File.WriteAllText(service.SettingsPath, "{ broken again");
        var afterBreak = service.Load();
        Assert.True(afterBreak.HasError);
        Assert.Equal("Сочи", afterBreak.BackupSettings?.City);
    }

    [Fact]
    public void Load_NormalizesInvalidValuesFromValidJson()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);
        File.WriteAllText(service.SettingsPath,
            "{\"Template\":\"unknown\",\"SnowIntensity\":99,\"ClockFontSize\":5,\"TextColor\":\"red\",\"City\":\"   \"}");

        var result = service.Load();

        Assert.False(result.HasError);
        Assert.Equal(TemplateCatalog.ClassicId, result.Settings.Template);
        Assert.Equal(3, result.Settings.SnowIntensity);
        Assert.Equal(DisplayOptions.MinClockFontSize, result.Settings.ClockFontSize);
        Assert.Equal(DisplayOptions.DefaultTextColor, result.Settings.TextColor);
        Assert.Equal(UserSettings.DefaultCity, result.Settings.City);
    }

    [Fact]
    public void Save_LeavesNoTemporaryFile()
    {
        using var dir = new TempDirectory();
        var service = new SettingsService(dir.Path);

        service.Save(new UserSettings());
        service.Save(new UserSettings());

        Assert.False(File.Exists(service.SettingsPath + ".tmp"));
    }
}
