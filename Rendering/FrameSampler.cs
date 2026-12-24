namespace NovogodniyRabochiyStol.Rendering;

internal sealed class FrameSampler
{
    private readonly double[] _milliseconds = new double[360];
    private double _last = double.NaN;
    private double _start;
    private int _count;
    public void Reset() { _count = 0; _last = double.NaN; }
    public (double Fps, double P95)? Observe(double time)
    {
        if (!double.IsFinite(time)) return null;
        if (double.IsNaN(_last) || time < _last || time - _last > 2)
        {
            _last = _start = time;
            _count = 0;
            return null;
        }
        if (time == _last) return null;
        _milliseconds[_count++] = (time-_last)*1000;
        _last = time;
        if (time - _start < 1 && _count < _milliseconds.Length) return null;
        Array.Sort(_milliseconds,0,_count);
        var fps = _count/(time-_start);
        var p95 = _milliseconds[(int)Math.Ceiling(.95*_count)-1];
        _start = time;
        _count = 0;
        return (fps,p95);
    }
}
