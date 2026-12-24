namespace NovogodniyRabochiyStol.Models;

internal sealed record ClockReading(Guid Scene, long Ticks, DateTimeOffset Sample,
    DateTimeOffset ReadAt, string Text, bool Matches, bool Enabled, bool Running, bool Seconds)
{
    internal static TimeSpan NextDelay(DateTimeOffset now)
    {
        var remaining = TimeSpan.TicksPerSecond - now.UtcTicks % TimeSpan.TicksPerSecond;
        return TimeSpan.FromTicks(remaining) + TimeSpan.FromMilliseconds(12);
    }

    internal string? ProblemSince(ClockReading earlier)
    {
        if (Scene != earlier.Scene) return "Сцена сменилась. Повторите проверку.";
        if (!Enabled) return "Часы скрыты. В редакторе включите слой «Часы».";
        if (!Running) return "Таймер на паузе. Вернитесь к активной сцене.";
        if (Sample < earlier.Sample) return "Системное время изменилось. Повторите проверку.";
        if (Ticks <= earlier.Ticks || Sample == earlier.Sample) return "За время проверки не было тиков.";
        if ((ReadAt - Sample).Duration() > TimeSpan.FromSeconds(1.65))
            return "Показания отстают от системного времени. Проверьте нагрузку и повторите тест.";
        if (!Matches) return "Виджет не совпадает с локальным временем последнего обновления.";
        return null;
    }
}
