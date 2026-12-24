namespace NovogodniyRabochiyStol.Rendering;

internal readonly record struct RenderCounts(long Snow, long Effects, long Dial, long Cursor, long Colors)
{
    internal static RenderCounts Between(RenderCounts before, RenderCounts after) =>
        new(after.Snow - before.Snow, after.Effects - before.Effects, after.Dial - before.Dial,
            after.Cursor - before.Cursor, after.Colors - before.Colors);
}

internal static class RenderCounters
{
    private static long _snow, _effects, _dial, _cursor, _colors;
    private static int _subscribers;
    internal static void Begin() => Interlocked.Increment(ref _subscribers);
    internal static void End() => Interlocked.Decrement(ref _subscribers);
    private static void Count(ref long value)
    {
        if (Volatile.Read(ref _subscribers) > 0) Interlocked.Increment(ref value);
    }
    internal static void Snow() => Count(ref _snow);
    internal static void Effect() => Count(ref _effects);
    internal static void Dial() => Count(ref _dial);
    internal static void Cursor() => Count(ref _cursor);
    internal static void ColorPass() => Count(ref _colors);
    internal static RenderCounts Read() => new(Interlocked.Read(ref _snow), Interlocked.Read(ref _effects),
        Interlocked.Read(ref _dial), Interlocked.Read(ref _cursor), Interlocked.Read(ref _colors));
}
