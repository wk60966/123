using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class ModelsTests
{
    [Fact]
    public void FormatTime_24Hours()
    {
        var time = new DateTime(2026, 12, 31, 21, 5, 9);

        var polar = new UserSettings { Template = "polar", Clock = true, ClockFontSize = 120, ShowSeconds = false };
        var clock = WidgetCatalog.Build(polar).Single(w => w.Kind == WidgetKind.Clock);
        Assert.True(clock.Visible);
        Assert.Equal(ClockFace.Digital, clock.Face);
        Assert.Equal(120, clock.Size);
        Assert.Equal(1d, clock.InkOpacity);
        var minute = new DateTime(2026, 12, 21, 9, 55, 59);
        Assert.Equal("09:55", DisplayOptions.FormatTime(minute, DisplayOptions.Time24, polar.ShowSeconds));
        Assert.Equal("09:56", DisplayOptions.FormatTime(minute.AddSeconds(1), DisplayOptions.Time24, polar.ShowSeconds));
        Assert.Equal("21:05", DisplayOptions.FormatTime(time, DisplayOptions.Time24, false));
        Assert.Equal("21:05:09", DisplayOptions.FormatTime(time, DisplayOptions.Time24, true));
    }

    [Fact]
    public void FormatTime_12Hours()
    {
        var time = new DateTime(2026, 12, 31, 21, 5, 9);

        Assert.Equal("9:05 PM", DisplayOptions.FormatTime(time, DisplayOptions.Time12, false));
        Assert.Equal("9:05:09 PM", DisplayOptions.FormatTime(time, DisplayOptions.Time12, true));
    }

    [Fact]
    public void FormatDate_AllFormatsInRussian()
    {
        var date = new DateTime(2026, 12, 31);

        Assert.Equal("31 декабря 2026", DisplayOptions.FormatDate(date, DisplayOptions.DateLong));
        Assert.Equal("31.12.2026", DisplayOptions.FormatDate(date, DisplayOptions.DateShort));
        Assert.Equal("четверг, 31 декабря", DisplayOptions.FormatDate(date, DisplayOptions.DateWeekday));
    }

    [Fact]
    public void FormatDate_UnknownFormatFallsBackToLong()
    {
        Assert.Equal("1 января 2027", DisplayOptions.FormatDate(new DateTime(2027, 1, 1), "что-то"));
    }

    [Fact]
    public void TemplateCatalog_HasBothRequiredTemplates()
    {
        Assert.True(TemplateCatalog.Exists(TemplateCatalog.ClassicId));
        Assert.True(TemplateCatalog.Exists(TemplateCatalog.WinterId));
        Assert.False(TemplateCatalog.Exists("nope"));
        Assert.Equal(TemplateCatalog.ClassicId, TemplateCatalog.GetById("nope").Id);
    }

    [Theory]
    [InlineData(0, "ясно")]
    [InlineData(61, "дождь")]
    [InlineData(85, "снегопад")]
    [InlineData(95, "гроза")]
    [InlineData(12345, "без описания")]
    public void WeatherCodes_DescribeKnownAndUnknownCodes(int code, string expected)
    {
        Assert.Equal(expected, WeatherCodes.Describe(code).Description);
    }

    [Fact]
    public void WeatherResult_FailHasNoTextAndIsNotSuccess()
    {
        var result = WeatherResult.Fail(WeatherStatus.NoNetwork, "нет сети");

        Assert.False(result.IsSuccess);
        Assert.Equal(string.Empty, result.Text);
        Assert.Equal("нет сети", result.Message);
    }

    [Fact]
    public void WidgetLayout_DefaultsMirrorBySide()
    {
        var left = WidgetLayout.GetDefault(false, WidgetLayout.Clock);
        var right = WidgetLayout.GetDefault(true, WidgetLayout.Clock);

        Assert.True(left.X < right.X);
        Assert.Equal(left.Y, right.Y);
        Assert.True(WidgetLayout.IsKnown(WidgetLayout.Weather));
        Assert.False(WidgetLayout.IsKnown(null));
    }

    [Theory]
    [InlineData(1, 60)]
    [InlineData(2, 120)]
    [InlineData(3, SnowEngine.MaxParticles)]
    [InlineData(99, SnowEngine.MaxParticles)]
    public void SnowEngine_ParticleCountMatchesIntensity(int intensity, int expected)
    {
        Assert.Equal(expected, SnowEngine.ParticleCountFor(intensity));
    }

    [Fact]
    public void SnowEngine_SetCountIsCappedAndClearEmpties()
    {
        var engine = new SnowEngine();

        engine.SetCount(10_000, 1920, 1080);
        Assert.Equal(SnowEngine.MaxParticles, engine.Count);

        engine.Clear();
        Assert.Equal(0, engine.Count);
    }

    [Fact]
    public void SnowEngine_UpdateKeepsFlakesNearScreenAndIgnoresZeroSize()
    {
        var engine = new SnowEngine();
        engine.SetCount(120, 800, 600);

        for (var step = 0; step < 2000; step++)
        {
            engine.Update(0.033, 800, 600);
        }

        for (var i = 0; i < engine.Count; i++)
        {
            var flake = engine[i];
            Assert.InRange(flake.Y, -50, 650);
            Assert.InRange(flake.X, -50, 850);
        }

        engine.Update(0.033, 0, 0);
        Assert.Equal(120, engine.Count);
    }
}
