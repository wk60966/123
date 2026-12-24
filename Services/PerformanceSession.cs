using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Services;

internal readonly record struct PerformanceSample(double Time, double CpuSeconds, long Working, long PrivateBytes,
    long Allocated, int Gen2, RenderCounts Counts)
{
    internal static PerformanceSample Capture()
    {
        using var process = Process.GetCurrentProcess();
        return new(Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency, process.TotalProcessorTime.TotalSeconds,
            process.WorkingSet64, process.PrivateMemorySize64, GC.GetTotalAllocatedBytes(false),
            GC.CollectionCount(2), RenderCounters.Read());
    }
}

internal readonly record struct PerformanceInterval(double Seconds, double Cpu, long Working, long PrivateBytes,
    long Allocated, int Gen2, RenderCounts Counts)
{
    internal static PerformanceInterval Between(PerformanceSample start, PerformanceSample end, int cores)
    {
        var dt = end.Time - start.Time;
        if (dt <= 0 || !double.IsFinite(dt)) throw new ArgumentOutOfRangeException(nameof(end));
        var load = (end.CpuSeconds - start.CpuSeconds) * 100 / (dt * Math.Max(1, cores));
        return new(dt, Math.Clamp(load, 0, 100), end.Working, end.PrivateBytes,
            Math.Max(0, end.Allocated - start.Allocated), Math.Max(0, end.Gen2 - start.Gen2),
            RenderCounts.Between(start.Counts, end.Counts));
    }
}

internal sealed class PerformanceRun
{
    private readonly PerformanceSample _start;
    private readonly int _cores;
    private readonly List<PerformanceInterval> _rows = new(302);
    private PerformanceSample _last;
    internal IReadOnlyList<PerformanceInterval> Rows => _rows;
    internal long PeakWorking { get; private set; }

    internal PerformanceRun(PerformanceSample start, int cores)
    {
        _start = _last = start;
        _cores = cores;
        PeakWorking = start.Working;
    }
    internal double Elapsed => _last.Time - _start.Time;
    internal long WorkingChange => _last.Working - _start.Working;
    internal PerformanceInterval Total => PerformanceInterval.Between(_start, _last, _cores);

    internal void Add(PerformanceSample sample)
    {
        if (sample.Time <= _last.Time || !double.IsFinite(sample.Time)) return;
        _rows.Add(PerformanceInterval.Between(_last, sample, _cores));
        _last = sample;
        PeakWorking = Math.Max(PeakWorking, sample.Working);
    }

    internal string Csv()
    {
        var culture = CultureInfo.GetCultureInfo("ru-RU");
        var builder = new StringBuilder("секунда;интервал_с;CPU_процента;рабочая_память_байт;частная_память_байт;выделено_NET_байт;GC2;шаги_снега;шаги_эффектов;отрисовки_циферблата;чтения_курсора;коррекции_CPU\r\n");
        double time = 0;
        foreach (var row in _rows)
        {
            time += row.Seconds;
            var c = row.Counts;
            builder.AppendFormat(culture, "{0:F3};{1:F3};{2:F3};{3};{4};{5};{6};{7};{8};{9};{10};{11}\r\n",
                time, row.Seconds, row.Cpu, row.Working, row.PrivateBytes, row.Allocated, row.Gen2,
                c.Snow, c.Effects, c.Dial, c.Cursor, c.Colors);
        }
        return builder.ToString();
    }

    internal void Export(string file)
    {
        var staging = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(staging, Csv(), new UTF8Encoding(true));
            File.Move(staging, file, true);
        }
        finally { if (File.Exists(staging)) File.Delete(staging); }
    }
}

internal sealed class PerformanceSession : IDisposable
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
    private readonly Func<PerformanceSample> _capture;
    private bool _disposed;
    internal PerformanceRun? Current { get; private set; }
    internal PerformanceRun? Previous { get; private set; }
    internal bool Running { get; private set; }
    internal int Duration { get; private set; }
    internal string Error { get; private set; } = "";
    internal event Action? Changed;

    internal PerformanceSession(Func<PerformanceSample>? capture = null)
    {
        _capture = capture ?? PerformanceSample.Capture;
        _timer.Tick += Tick;
    }

    internal void Start(int seconds)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Running) return;
        if (seconds is not (30 or 60 or 300)) throw new ArgumentOutOfRangeException(nameof(seconds));
        Error = "";
        Duration = seconds;
        RenderCounters.Begin();
        Running = true;
        try
        {
            var next = new PerformanceRun(_capture(), Environment.ProcessorCount);
            if (Current is { Rows.Count: > 0 }) Previous = Current;
            Current = next;
            _timer.Start();
        }
        catch (Exception ex) { Fail(ex); }
        Changed?.Invoke();
    }

    private void Tick(object? sender, EventArgs e) => Sample(false);
    internal void Stop() => Sample(true);
    internal void Sample(bool finish)
    {
        if (!Running || Current == null) return;
        try
        {
            Current.Add(_capture());
            if (finish || Current.Elapsed >= Duration || Current.Rows.Count >= 302) Release();
        }
        catch (Exception ex) { Fail(ex); }
        Changed?.Invoke();
    }

    private void Fail(Exception ex)
    {
        Release();
        Error = "Измерение остановлено. " + ex.Message;
    }

    private void Release()
    {
        if (!Running) return;
        Running = false;
        _timer.Stop();
        RenderCounters.End();
    }

    public void Dispose()
    {
        if (_disposed) return;
        Release();
        _timer.Tick -= Tick;
        Changed = null;
        _disposed = true;
    }
}
