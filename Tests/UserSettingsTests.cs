using NovogodniyRabochiyStol.Models;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class UserSettingsTests
{
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(2, 2)]
    [InlineData(10, 3)]
    public void Normalize_ClampsSnowIntensity(int input, int expected)
    {
        var settings = new UserSettings { SnowIntensity = input };

        settings.Normalize();

        Assert.Equal(expected, settings.SnowIntensity);
    }

    [Fact]
    public void Normalize_TruncatesLongGreetingAndCity()
    {
        var settings = new UserSettings
        {
            Greeting = new string('а', 500),
            City = new string('б', 500)
        };

        settings.Normalize();

        Assert.Equal(UserSettings.MaxGreetingLength, settings.Greeting.Length);
        Assert.Equal(UserSettings.MaxCityLength, settings.City.Length);
    }

    [Fact]
    public void Normalize_HandlesNullCollectionsAndStrings()
    {
        var settings = new UserSettings
        {
            Greeting = null!,
            City = null!,
            Placements = null!,
            Labels = null!,
            CustomWallpaper = null!
        };

        settings.Normalize();

        Assert.Equal(string.Empty, settings.Greeting);
        Assert.Equal(UserSettings.DefaultCity, settings.City);
        Assert.Empty(settings.Placements);
        Assert.Empty(settings.Labels);
        Assert.Equal(string.Empty, settings.CustomWallpaper);
    }

    [Fact]
    public void Normalize_RemovesUnknownAndDuplicatePlacements()
    {
        var settings = new UserSettings();
        settings.Placements.Add(new WidgetPlacement { Id = "unknown", X = 1, Y = 1 });
        settings.Placements.Add(new WidgetPlacement { Id = WidgetLayout.Clock, X = 10, Y = 10 });
        settings.Placements.Add(new WidgetPlacement { Id = WidgetLayout.Clock, X = 20, Y = 20 });
        settings.Placements.Add(new WidgetPlacement { Id = WidgetLayout.Date, X = 99999, Y = -5 });

        settings.Normalize();

        Assert.Equal(2, settings.Placements.Count);
        Assert.Equal(20, settings.Placements.Single(p => p.Id == WidgetLayout.Clock).X);
        var date = settings.Placements.Single(p => p.Id == WidgetLayout.Date);
        Assert.Equal(WidgetLayout.CanvasWidth, date.X);
        Assert.Equal(0, date.Y);
    }

    [Fact]
    public void Normalize_LimitsLabelCountAndFixesLabelValues()
    {
        var settings = new UserSettings();
        for (var i = 0; i < LabelItem.MaxCount + 10; i++)
        {
            settings.Labels.Add(new LabelItem { FontSize = 1000, Color = "bad", X = double.NaN, Y = -3 });
        }

        settings.Normalize();

        Assert.Equal(LabelItem.MaxCount, settings.Labels.Count);
        Assert.All(settings.Labels, label =>
        {
            Assert.Equal(LabelItem.MaxFontSize, label.FontSize);
            Assert.Equal(DisplayOptions.DefaultTextColor, label.Color);
            Assert.Equal(0, label.X);
            Assert.Equal(0, label.Y);
        });
    }
}
