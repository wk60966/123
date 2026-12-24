namespace NovogodniyRabochiyStol.Models;

public static class SmartGuides
{
    public static (double Offset, double? Line) Align(double start, double end,
        double offset, double extent, IEnumerable<double> targets)
    {
        var minimum = -start;
        var maximum = Math.Max(minimum, extent - end);
        var result = Math.Clamp(offset, minimum, maximum);
        double? line = null;
        var best = 7d;
        ReadOnlySpan<double> anchors = [start, (start + end) / 2, end];
        foreach (var target in targets)
        foreach (var anchor in anchors)
        {
            var candidate = target - anchor;
            if (candidate < minimum || candidate > maximum) continue;
            var distance = Math.Abs(candidate - offset);
            if (distance >= best) continue;
            best = distance;
            result = candidate;
            line = target;
        }
        return (result, line);
    }
}
