using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.Services;

internal sealed class SessionHealth
{
    private readonly string _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NovogodniyRabochiyStol");
    private string Marker => Path.Combine(_root, "session.active");
    private bool _armed;
    private bool _unclean;

    public bool Begin(bool safe)
    {
        try
        {
            Directory.CreateDirectory(_root);
            _unclean = File.Exists(Marker);
            if (_unclean && !safe)
            {
                var journal = new WallpaperStore(_root).HasJournal;
                safe = MessageBox.Show("Предыдущий сеанс завершился без отметки о выходе. " +
                    (journal ? "Журнал обоев сохранён. Возврат доступен в разделе «Рабочий стол».\n" : "\n") +
                    "Открыть последнее сохранение с программной графикой и отключённым автосохранением?",
                    "Восстановление", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            }
            File.WriteAllText(Marker, DateTimeOffset.UtcNow.ToString("O"));
            _armed = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Trace.TraceWarning(ex.Message); }
        return safe;
    }

    public async void Report(bool safe)
    {
        try
        {
            var tier = RenderCapability.Tier >> 16;
            var displays = string.Join(", ", DisplayArea.Read().Select(s => s.Key));
            var system = $"{DateTimeOffset.Now:O}\n{RuntimeInformation.OSDescription} / {RuntimeInformation.ProcessArchitecture}\n" +
                $"{RuntimeInformation.FrameworkDescription}\nWPF tier {tier}\nЭкраны {displays}\n" +
                $"Безопасный режим {safe}\nНезавершённый сеанс {_unclean}\nЖурнал обоев {new WallpaperStore(_root).HasJournal}\n";
            var report = Path.Combine(_root, "Diagnostics.txt");
            await File.WriteAllTextAsync(report, system + "Начата проверка ресурсов.");
            var count = await Task.Run(ResourceCheck.Verify);
            await File.WriteAllTextAsync(report, system + $"Проверено ресурсов SHA-256 — {count}.");
        }
        catch (InvalidDataException ex)
        {
            Trace.TraceError(ex.Message);
            if (Application.Current?.Dispatcher.HasShutdownStarted == false)
                MessageBox.Show(ex.Message, "Проверка комплекта", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex) { Trace.TraceWarning(ex.Message); }
    }

    public void End()
    {
        try { if (_armed) File.Delete(Marker); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Trace.TraceWarning(ex.Message); }
    }
}
