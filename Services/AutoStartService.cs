using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class AutoStartService : IAutoStartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NovogodniyRabochiyStol";

    public bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Trace.TraceWarning("Не удалось прочитать автозагрузку: " + ex.Message);
            return false;
        }
    }

    public bool SetEnabled(bool enabled, out string error)
    {
        error = string.Empty;

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, true);
            if (key == null)
            {
                error = "Не удалось открыть раздел автозагрузки в реестре.";
                return false;
            }

            if (!enabled)
            {
                key.DeleteValue(ValueName, false);
                return true;
            }

            var command = BuildCommand();
            if (command == null)
            {
                error = "Автозагрузка доступна только для собранной программы (файл .exe), а не при запуске из среды разработки.";
                return false;
            }

            key.SetValue(ValueName, command, RegistryValueKind.String);
            return true;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            Trace.TraceError("Ошибка настройки автозагрузки: " + ex);
            error = "Не удалось изменить автозагрузку: " + ex.Message;
            return false;
        }
    }

    private static string? BuildCommand()
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return null;
        }

        if (string.Equals(Path.GetFileNameWithoutExtension(path), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return "\"" + path + "\" " + StartupOptions.TrayArgument;
    }
}
