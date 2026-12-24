namespace NovogodniyRabochiyStol.Rendering;

public sealed class FramePacer
{
    private int _rate;
    private double _deadline;
    private double _last;
    public void Reset() => _rate = 0;

    public bool TryAdvance(TimeSpan time, int fps, out double elapsed)
    {
        fps = Math.Clamp(fps, 1, 144);
        var now = time.TotalSeconds;
        var interval = 1.0 / fps;
        elapsed = 0;
        if (_rate != fps || now < _last || now - _last > 0.5)
        {
            _rate = fps;
            _deadline = now + interval;
            _last = now;
            elapsed = interval;
            return true;
        }
        if (now <= _last || now + 0.00001 < _deadline) return false;
        elapsed = Math.Min(0.1, now - _last);
        _last = now;
        do _deadline += interval; while (_deadline <= now + 0.00001);
        return true;
    }
}
