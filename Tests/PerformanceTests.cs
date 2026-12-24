using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using Xunit;

namespace NovogodniyRabochiyStol.Tests;

public sealed class PerformanceTests
{
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(1920, 1080, 34)]
    [InlineData(2560, 1440, 25)]
    [InlineData(3840, 2160, 17)]
    [InlineData(7680, 4320, 8)]
    [InlineData(16384, 4096, 4)]
    public void StripsCoverEveryRowWithinBudget(int width, int height, int expected)
    {
        int rows = ColorProcessor.RowsPerStrip(width, height);
        Assert.Equal(expected, rows);
        Assert.InRange(rows * width * 4, 1, ColorProcessor.StripBudget);
        int covered = 0;
        for (int y = 0; y < height; y += rows) covered += Math.Min(height - y, rows);
        Assert.Equal(height, covered);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-5, 200)]
    public void RejectsInvalidSize(int w, int h) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ColorProcessor.RowsPerStrip(w, h));

    [Theory]
    [InlineData(0, 125, 0)]
    [InlineData(21, 100, 100)]
    [InlineData(-28, 185, 140)]
    [InlineData(-100, 200, 200)]
    [InlineData(100, 0, 63)]
    public Task AllPixelsIncludingLastStripMatchLegacyMath(int brightness, int contrast, int saturation) =>
        StageTwoTests.OnSta(() =>
        {
            const int width = 1024, height = 131, stride = width * 4;
            var input = new byte[height * stride];
            new Random(482).NextBytes(input);
            var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, input, stride);
            source.Freeze();
            var options = new SceneEffects { ColorEnabled = true, Brightness = brightness,
                Contrast = contrast, Saturation = saturation };
            var result = ColorProcessor.Apply(source, options);
            Assert.True(result.IsFrozen);
            var output = new byte[input.Length];
            result.CopyPixels(output, stride, 0);
            var expected = (byte[])input.Clone();
            for (int i = 0; i < input.Length; i += 4)
            {
                double y = input[i] * .0722 + input[i+1] * .7152 + input[i+2] * .2126;
                for (int c = 0; c < 3; c++)
                    expected[i+c] = (byte)Math.Clamp(Math.Round((y + (input[i+c]-y) * (saturation/100d) - 127.5) *
                        (contrast/100d) + 127.5 + 255 * brightness / 100d), 0, 255);
            }
            Assert.Equal(expected, output);
        });

    [Fact]
    public Task BgrInputGetsAnOpaqueAlphaChannel() => StageTwoTests.OnSta(() =>
    {
        var bitmap = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgr24, null, new byte[] { 0, 0, 0 }, 3);
        bitmap.Freeze();
        var result = ColorProcessor.Apply(bitmap, new SceneEffects { ColorEnabled = true, Brightness = 100 });
        var pixel = new byte[4];
        result.CopyPixels(pixel, 4, 0);
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, pixel);
    });

    [Fact]
    public void PartialPixelsAreRejected() =>
        Assert.Throws<ArgumentException>(() => ColorProcessor.Adjust(new byte[5], new SceneEffects()));

    [Fact]
    public void FramePointerUsesOneReadForAllConsumers()
    {
        int count = 0;
        var pointer = new FramePointer(() => new Point(++count, -300));
        var frame = TimeSpan.FromSeconds(1);
        for (int i = 0; i < 80; i++) Assert.Equal(new Point(1, -300), pointer.Sample(frame));
        Assert.Equal(1, count);
        Assert.Equal(new Point(2, -300), pointer.Sample(frame.Add(TimeSpan.FromTicks(1))));
        Assert.Equal(new Point(3, -300), pointer.Sample(TimeSpan.Zero));
    }

    [Fact]
    public void FailedPointerReadIsCachedOnlyForThisFrame()
    {
        int calls = 0;
        var pointer = new FramePointer(() => ++calls == 1 ? null : new Point(20, 50));
        Assert.Null(pointer.Sample(TimeSpan.Zero));
        Assert.Null(pointer.Sample(TimeSpan.Zero));
        Assert.Equal(new Point(20, 50), pointer.Sample(TimeSpan.FromMilliseconds(10)));
    }

    private static PerformanceSample At(double time, double cpu, long working = 100) =>
        new(time, cpu, working, 250, (long)(1000 * time), (int)time,
            new RenderCounts((long)(time * 30), (long)(time * 60), 0, 3, 5));

    [Theory]
    [InlineData(0, 4, 0)]
    [InlineData(1, 4, 12.5)]
    [InlineData(2, 1, 100)]
    [InlineData(8, 2, 100)]
    public void ProcessCpuIsNormalizedByElapsedTimeAndProcessorCount(double cpu, int cores, double expected)
    {
        var value = PerformanceInterval.Between(At(0,0), At(2,cpu), cores);
        Assert.Equal(expected, value.Cpu, 6);
        Assert.Equal(60L, value.Counts.Snow);
        Assert.Equal(120L, value.Counts.Effects);
        Assert.Equal(0L, value.Counts.Colors);
        Assert.Equal(2000L, value.Allocated);
    }

    [Fact]
    public void SummaryWeightsByDurationAndRetainsPeak()
    {
        var run = new PerformanceRun(At(0,0), 2);
        run.Add(At(1,1,500));
        run.Add(At(1,1,999));
        run.Add(At(double.NaN,1,999));
        run.Add(At(5,1,80));
        Assert.Equal(10d, run.Total.Cpu, 6);
        Assert.Equal(500L, run.PeakWorking);
        Assert.Equal(-20L, run.WorkingChange);
        Assert.Equal(5d, run.Elapsed);
        Assert.Equal(5, run.Total.Gen2);
    }

    [Fact]
    public void ExportHasOneNumericRowPerInterval()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path,"load.csv");
        var run = new PerformanceRun(At(0,0), 4);
        run.Add(At(1,1));
        run.Add(At(2,1.5));
        run.Export(path);
        var lines = File.ReadAllLines(path);
        Assert.Equal(3, lines.Length);
        Assert.All(lines, line => Assert.Equal(12, line.Split(';').Length));
        Assert.StartsWith("1,000;1,000;25,000;", lines[1]);
        Assert.DoesNotContain(temp.Path, run.Csv());
        Assert.Empty(Directory.GetFiles(temp.Path, "*.tmp"));
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(300)]
    public Task MeasurementStopsAndKeepsPrevious(int seconds) => StageTwoTests.OnSta(() =>
    {
        double clock = 0;
        using var sampler = new PerformanceSession(() => At(clock,clock/3));
        Assert.False(sampler.Running);
        sampler.Start(seconds);
        var current = sampler.Current;
        Assert.True(sampler.Running);
        sampler.Start(30);
        Assert.Same(current, sampler.Current);
        clock = seconds;
        sampler.Sample(false);
        Assert.False(sampler.Running);
        sampler.Start(60);
        Assert.Same(current, sampler.Previous);
        clock += 2;
        sampler.Stop();
        Assert.Equal(2d, sampler.Current!.Elapsed);
        Assert.False(sampler.Running);
    });

    [Fact]
    public Task FailedReadCanBeRetried() => StageTwoTests.OnSta(() =>
    {
        int calls = 0;
        using var session = new PerformanceSession(() => ++calls == 1 ? throw new IOException("test") : At(calls,0));
        session.Start(30);
        Assert.False(session.Running);
        Assert.NotEmpty(session.Error);
        session.Start(30);
        Assert.True(session.Running);
        Assert.Empty(session.Error);
        session.Dispose();
        Assert.False(session.Running);
        Assert.Throws<ObjectDisposedException>(() => session.Start(30));
    });

    [Fact]
    public Task UnchangedMinuteKeepsTextButUpdatesInstant() => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel(poster: true);
        scene.Apply(new UserSettings { ShowSeconds = false }, "");
        var clock = scene.Widgets.Single(w => w.IsClock);
        var date = scene.Widgets.Single(w => w.Kind == WidgetKind.Date);
        var time = new DateTimeOffset(2026,12,23,10,12,5,TimeSpan.Zero);
        scene.RefreshClock(time);
        var first = clock.DisplayText;
        var day = date.DisplayText;
        scene.RefreshClock(time.AddSeconds(1));
        Assert.Same(first, clock.DisplayText);
        Assert.Same(day, date.DisplayText);
        Assert.Equal(time.AddSeconds(1).LocalDateTime, clock.Instant);
        scene.RefreshClock(time.AddMinutes(1));
        Assert.NotEqual(first, clock.DisplayText);
    });

    [Fact]
    public Task ChangingTimeFormatWithinMinuteRefreshesClock() => StageTwoTests.OnSta(() =>
    {
        using var scene = new SceneViewModel(poster: true);
        var clock = new WidgetViewModel(new WidgetSpec { Kind = WidgetKind.Clock, Id = "clock" }, scene);
        var now = new DateTime(2026,12,24,16,14,30);
        clock.UpdateClock(now, false, DisplayOptions.Time24);
        Assert.Equal("16:14", clock.DisplayText);
        clock.UpdateClock(now, false, DisplayOptions.Time12);
        Assert.Equal("4:14 PM", clock.DisplayText);
        clock.UpdateClock(now, true, DisplayOptions.Time24);
        Assert.Equal("16:14:30", clock.DisplayText);
    });
}
