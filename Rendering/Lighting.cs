using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Rendering;

public static class Lighting
{
    public static double Frost(SceneEffects options, double? degrees)
    {
        if (!options.Frost) return 0;
        if (options.FrostWeather && degrees is double t && double.IsFinite(t))
            return Math.Clamp((6 - t) / 31, 0, 1);
        return Math.Clamp(options.FrostAmount / 100d, 0, 1);
    }

    public static (double Day, double Sunset, double Night) Blend(double dial)
    {
        var phase = Math.Clamp(dial, 0, 100) * .02;
        var day = Math.Max(0, 1 - phase);
        var night = Math.Max(0, phase - 1);
        return (day, 1 - day - night, night);
    }

    public static double Ease(double current, double target, double seconds)
    {
        var value = current + (target - current) * (1 - Math.Exp(-9 * Math.Clamp(seconds, 0, .1)));
        return Math.Abs(target - value) < .05 ? target : value;
    }
}
