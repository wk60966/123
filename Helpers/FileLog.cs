using System.IO;
using System.Diagnostics;

namespace NovogodniyRabochiyStol.Helpers;

public static class FileLog
{
    private const int KeepDays = 7;
    private static TextWriterTraceListener? _listener;

    public static string? CurrentFilePath { get; private set; }

    public static void Initialize()
    {
        if (_listener != null)
        {
            return;
        }

        try
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "NovogodniyRabochiyStol",
                "Logs");
            Directory.CreateDirectory(folder);
            DeleteOldFiles(folder);

            CurrentFilePath = Path.Combine(folder, "app-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
            var stream = new FileStream(CurrentFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            _listener = new TextWriterTraceListener(stream, "NovogodniyRabochiyStolLog");
            Trace.Listeners.Add(_listener);
            Trace.AutoFlush = true;
            Trace.TraceInformation("=== Запуск " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _listener = null;
        }
    }

    public static void Shutdown()
    {
        if (_listener == null)
        {
            return;
        }

        Trace.TraceInformation("=== Завершение " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
        Trace.Listeners.Remove(_listener);
        _listener.Flush();
        _listener.Dispose();
        _listener = null;
    }

    private static void DeleteOldFiles(string folder)
    {
        try
        {
            var border = DateTime.Now.AddDays(-KeepDays);
            foreach (var file in Directory.GetFiles(folder, "app-*.log"))
            {
                if (File.GetLastWriteTime(file) < border)
                {
                    File.Delete(file);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
