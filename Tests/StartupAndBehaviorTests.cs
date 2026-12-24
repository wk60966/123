using System.IO;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class StartupAndBehaviorTests
{
    [Fact]
    public void StartupOptions_NullAndEmptyMeanVisibleStart()
    {
        Assert.False(StartupOptions.Parse(null).StartHidden);
        Assert.False(StartupOptions.Parse(Array.Empty<string>()).StartHidden);
        Assert.False(StartupOptions.Parse(new[] { "--other" }).StartHidden);
    }

    [Theory]
    [InlineData("--tray")]
    [InlineData("--TRAY")]
    [InlineData("  --tray  ")]
    public void StartupOptions_TrayArgumentStartsHidden(string argument)
    {
        Assert.True(StartupOptions.Parse(new[] { "--first", argument }).StartHidden);
    }

    [Fact]
    public void BehaviorDefaults_AreSafe()
    {
        var settings = new UserSettings();

        Assert.False(settings.AutoStart);
        Assert.False(settings.MinimizeToTray);
        Assert.False(settings.StartLayerOnLaunch);
    }

    [Fact]
    public void BehaviorPreferences_RoundTripThroughSettings()
    {
        var source = new UserSettings { AutoStart = true, MinimizeToTray = false, StartLayerOnLaunch = true };
        var prefs = new AdvancedPreferences();
        prefs.ReadFrom(source);

        var target = new UserSettings();
        prefs.WriteTo(target);

        Assert.True(target.AutoStart);
        Assert.False(target.MinimizeToTray);
        Assert.True(target.StartLayerOnLaunch);
    }

    [Fact]
    public void OldSettingsFileWithoutNewFields_GetsDefaults()
    {
        using var dir = new TempDirectory();
        var service = new Services.SettingsService(dir.Path);
        File.WriteAllText(service.SettingsPath, "{\"Template\":\"winter\",\"City\":\"Казань\"}");

        var result = service.Load();

        Assert.False(result.HasError);
        Assert.Equal(TemplateCatalog.WinterId, result.Settings.Template);
        Assert.False(result.Settings.MinimizeToTray);
        Assert.False(result.Settings.AutoStart);
        Assert.Equal(30, result.Settings.SnowFps);
    }
}
