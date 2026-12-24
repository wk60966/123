using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class AdvancedSettingsTests
{
    [Fact]
    public void Defaults_AreSensible()
    {
        var settings = new UserSettings();

        Assert.False(settings.SoundEnabled);
        Assert.Equal(60, settings.SoundVolume);
        Assert.False(settings.AmbientSound);
        Assert.Equal(30, settings.SnowFps);
        Assert.Equal(100, settings.SnowSize);
        Assert.Equal(AppThemes.NightId, settings.Theme);
    }

    [Fact]
    public void Normalize_FixesInvalidAdvancedValues()
    {
        var settings = new UserSettings
        {
            SoundVolume = 500,
            SnowFps = 145,
            SnowWind = -9999,
            SnowSize = 1,
            Theme = "rainbow"
        };

        settings.Normalize();

        Assert.Equal(100, settings.SoundVolume);
        Assert.Equal(30, settings.SnowFps);
        Assert.Equal(-100, settings.SnowWind);
        Assert.Equal(50, settings.SnowSize);
        Assert.Equal(AppThemes.CranberryId, settings.Theme);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Normalize_KeepsAllowedFrameRates(int fps)
    {
        var settings = new UserSettings { SnowFps = fps };

        settings.Normalize();

        Assert.Equal(fps, settings.SnowFps);
    }

    [Fact]
    public void Preferences_RoundTripThroughSettings()
    {
        var source = new UserSettings
        {
            SoundEnabled = false,
            SoundVolume = 35,
            UiSounds = false,
            AmbientSound = true,
            NewYearChime = false,
            SnowFps = 60,
            SnowWind = 40,
            SnowSize = 150,
            PauseOnFullscreen = false,
            Theme = AppThemes.NightId,
            AppSnow = false
        };
        var prefs = new AdvancedPreferences();
        prefs.ReadFrom(source);

        var target = new UserSettings();
        prefs.WriteTo(target);

        Assert.False(target.SoundEnabled);
        Assert.Equal(35, target.SoundVolume);
        Assert.False(target.UiSounds);
        Assert.True(target.AmbientSound);
        Assert.False(target.NewYearChime);
        Assert.Equal(60, target.SnowFps);
        Assert.Equal(40, target.SnowWind);
        Assert.Equal(150, target.SnowSize);
        Assert.False(target.PauseOnFullscreen);
        Assert.Equal(AppThemes.NightId, target.Theme);
        Assert.False(target.AppSnow);
    }

    [Fact]
    public void Preferences_ClampValuesAndRaiseChangeEvents()
    {
        var prefs = new AdvancedPreferences();
        var changed = new List<string?>();
        prefs.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        prefs.SoundVolume = 250;
        prefs.SnowWind = -250;
        prefs.Theme = "unknown";

        Assert.Equal(100, prefs.SoundVolume);
        Assert.Equal("100 %", prefs.SoundVolumeText);
        Assert.Equal(-100, prefs.SnowWind);
        Assert.Equal("Влево, 100 %", prefs.SnowWindText);
        Assert.Equal(AppThemes.CranberryId, prefs.Theme);
        Assert.Contains(nameof(AdvancedPreferences.SoundVolume), changed);
    }

    [Fact]
    public void AppThemes_AllPalettesHaveValidColors()
    {
        Assert.Equal(11, AppThemes.All.Count);
        Assert.Equal(AppThemes.All.Count, AppThemes.All.Select(p => p.Id).Distinct().Count());

        foreach (var palette in AppThemes.All)
        {
            foreach (var color in new[]
                     {
                         palette.Accent, palette.AccentDark, palette.Gold,
                         palette.WindowBackground, palette.Card, palette.Text, palette.MutedText
                     })
            {
                Assert.Matches("^#[0-9A-Fa-f]{6}$", color);
            }
        }
    }

    [Fact]
    public void SnowEngine_WithStrongWindStaysInBounds()
    {
        var engine = new SnowEngine();
        engine.SetCount(100, 800, 600);

        for (var step = 0; step < 1500; step++)
        {
            engine.Update(0.033, 800, 600, 90);
            engine.Update(0.033, 800, 600, -90);
        }

        for (var i = 0; i < engine.Count; i++)
        {
            Assert.InRange(engine[i].X, -50, 850);
        }
    }
}
