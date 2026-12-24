namespace NovogodniyRabochiyStol.Rendering;

public sealed class AdaptiveRate
{
    private double _start, _last;
    private int _frames, _requested, _actual, _bad, _good;
    public void Reset() => _requested = 0;
    public int Sample(double time, int requested, bool enabled)
    {
        if (!enabled || requested != _requested || time < _last || time - _last > 1)
        {
            _start = _last = time;
            _actual = requested;
            _requested = enabled ? requested : 0;
            _frames = _bad = _good = 0;
            return requested;
        }
        if (time == _last) return _actual;
        _last = time;
        _frames++;
        if (time - _start < 1) return _actual;
        var rate = _frames / (time - _start);
        _start = time;
        _frames = 0;
        var next = Math.Min(requested,_actual switch { <= 15 => 30, <= 30 => 60, _ => 144 });
        _bad = rate < _actual * .76 ? _bad + 1 : 0;
        _good = rate >= next * .92 ? _good + 1 : 0;
        if (_bad >= 2 || _good >= 5)
        {
            _actual = _bad >= 2 ? _actual switch { > 60 => 60, > 30 => 30, _ => 15 } : next;
            _bad = _good = 0;
        }
        return _actual;
    }
}
