using System.Buffers.Binary;
using System.Diagnostics;
using NAudio.Wave;
using NAudio.CoreAudioApi;

namespace NovogodniyRabochiyStol.Modules;

public static class PlaybackPulse
{
    private static double _energy;
    private static long _stamp;
    private static int _active;
    public static bool Active => Volatile.Read(ref _active) != 0;

    public static double Energy(ReadOnlySpan<byte> buffer)
    {
        double sum = 0;
        int n = 0;
        for (int i = 0; i + 4 <= buffer.Length; i += 4)
        {
            var sample = BinaryPrimitives.ReadSingleLittleEndian(buffer.Slice(i, 4));
            if (!float.IsFinite(sample)) continue;
            var value = Math.Clamp(sample, -1f, 1f);
            sum += value * value;
            n++;
        }
        return n == 0 ? 0 : Math.Clamp((Math.Sqrt(sum / n) - .002) * 4.2, 0, 1);
    }

    public static double Level()
    {
        if (!Active) return 0;
        var elapsed = Stopwatch.GetElapsedTime(Interlocked.Read(ref _stamp)).TotalSeconds;
        return Volatile.Read(ref _energy) * Math.Exp(-Math.Max(0, elapsed - .12) * 8);
    }

    public static Task ListenAsync(CancellationToken token, Action ready) => Task.Run(async () =>
    {
        token.ThrowIfCancellationRequested();
        using var capture = new WasapiLoopbackCapture();
        var mix = capture.WaveFormat;
        capture.WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(mix.SampleRate, mix.Channels);
        var stopped = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Samples(object? sender, WaveInEventArgs args)
        {
            if (token.IsCancellationRequested) return;
            Volatile.Write(ref _energy, Energy(args.Buffer.AsSpan(0, args.BytesRecorded)));
            Interlocked.Exchange(ref _stamp, Stopwatch.GetTimestamp());
        }
        void Finished(object? sender, StoppedEventArgs e) => stopped.TrySetResult(e.Exception);
        capture.DataAvailable += Samples;
        capture.RecordingStopped += Finished;
        try
        {
            token.ThrowIfCancellationRequested();
            capture.StartRecording();
            Volatile.Write(ref _active, 1);
            ready();
            using var registration = token.Register(() => stopped.TrySetResult(null));
            var failure = await stopped.Task.ConfigureAwait(false);
            if (failure != null) throw failure;
            if (!token.IsCancellationRequested) throw new InvalidOperationException("Устройство вывода отключено.");
        }
        finally
        {
            Volatile.Write(ref _active, 0);
            capture.DataAvailable -= Samples;
            capture.RecordingStopped -= Finished;
            capture.StopRecording();
            Volatile.Write(ref _energy, 0d);
        }
    }, token);
}
