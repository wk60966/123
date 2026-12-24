using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.Services;

internal sealed record ReadinessItem(string Title, string Detail, bool Attention = false);

internal static class Readiness
{
    public static string Platform => $"{RuntimeInformation.OSDescription} · {RuntimeInformation.ProcessArchitecture} · {RuntimeInformation.FrameworkDescription}";
    public static string BuildKey => $"{typeof(Readiness).Module.ModuleVersionId:N}-{Environment.OSVersion.Version}-{RuntimeInformation.ProcessArchitecture}";

    public static ReadinessItem Backup(string root)
    {
        var store = new WallpaperStore(root);
        var bytes = store.ReadBytes();
        const string title = "Исходный фон";
        if (bytes == null)
            return new(title,"Журнала нет. Это нормально до первого применения и после возврата фона.");
        var journal = store.Parse(bytes);
        using var payload = JsonDocument.Parse(bytes);
        var legacy = !payload.RootElement.TryGetProperty("Version",out _);
        if (journal.Pending != null)
            return new(title,"В журнале осталась незавершённая операция. Сначала проверьте восстановление в разделе «Рабочий стол».",true);
        var original = journal.Original;
        if (original.State.SolidColor.HasValue)
            return new(title,"В журнале сохранён однотонный фон. Проверьте возврат цвета вручную.");
        if (!File.Exists(original.CopyPath))
            return new(title,"Сохранённая копия отсутствует. Сохраните исходное изображение отдельно до проверки возврата.",true);
        using var stream = File.OpenRead(original.CopyPath);
        var hash = Convert.ToHexString(SHA256.HashData(stream));
        if (stream.Length == 0 || !hash.Equals(original.Sha256,StringComparison.OrdinalIgnoreCase))
            return new(title,"Содержимое копии изменилось. Не удаляйте журнал и сохраните оригинал отдельно.",true);
        return legacy
            ? new(title,"Старая копия v3 читается. Исходной контрольной суммы нет.",true)
            : new(title,"Контрольная сумма копии совпала с журналом. Возврат проверьте вручную.");
    }

    public static ReadinessItem[] Scan(string root, int tier, int scale, bool offline, bool defense, bool running)
    {
        var rows = new List<ReadinessItem>
        {
            new("Среда",Platform),
            new("Отрисовка",$"Масштаб окна {scale}% · WPF Tier {tier}. " +
                (tier == 0 ? "Для показа снизьте интенсивность снега и отключите размытие." : "Плавность проверьте в полноэкранном режиме."), tier == 0),
            new("Погода",offline ? "Только кэш до выхода. Актуальность данных зависит от последнего обновления."
                : "Обновление разрешено. Для автономного показа включите «Погода без сети»."),
            new("Показ",(defense ? "Режим защиты включён." : "Обычный режим. На чужом ПК включите «Режим защиты» перед показом.") +
                (running ? " Слой запущен." : " Слой выключен."))
        };
        void Probe(string name, Func<ReadinessItem> check, string fallback)
        {
            try { rows.Add(check()); }
            catch (Exception ex) { rows.Add(new(name,$"{fallback} ({ex.GetType().Name})",true)); }
        }
        Probe("Экраны",() => new("Экраны",string.Join("   ·   ",DisplayArea.Read().Select((a,i) => $"{i+1} — {a.Width} × {a.Height}"))),
            "Проверьте подключение проектора.");
        Probe("Проводник",() => HostPlan.Inspect() is { Valid: true } plan
            ? new("Проводник",$"Найдена структура {plan.Name}. Встраивание и клики ещё не проверены.")
            : new("Проводник","Готовый слой не обнаружен. Он может появиться при применении. Запасной вариант — полноэкранный показ.",true),
            "Не удалось проверить структуру окон. Доступен показ в окне.");
        Probe("Ресурсы",() => new("Ресурсы",$"Проверено по SHA-256 — {ResourceCheck.Verify()}."),
            "Проверьте исходники и повторите сборку.");
        Probe("Исходный фон",() => Backup(root),"Журнал или копия недоступны. Сохраните оригинал отдельно и проверьте восстановление.");
        return rows.ToArray();
    }
}
