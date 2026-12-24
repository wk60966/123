using System.IO;
using System.Diagnostics;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class SettingsService : ISettingsService
{
    private const long MaxFileSizeBytes = SceneRecovery.Limit;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _directory;

    public SettingsService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NovogodniyRabochiyStol"))
    {
    }

    public SettingsService(string directory)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    }

    public string SettingsPath => Path.Combine(_directory, "settings.json");

    public string BackupPath => SettingsPath + ".bak";

    public SettingsLoadResult Load()
    {
        bool exists = File.Exists(SettingsPath);
        string? error = "Основной файл настроек отсутствует.";
        if (exists)
        {
            var settings = TryRead(SettingsPath, out error);
            if (settings != null) return new SettingsLoadResult(settings,false,null);
        }
        var copies = SceneRecovery.Sources.Select(item => Path.Combine(_directory, item.FileName)).ToArray();
        if (!exists && !copies.Any(File.Exists))
            return new SettingsLoadResult(new UserSettings(),false,null);

        foreach (var candidate in copies)
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                if (TryRead(candidate,out _) is { } backup)
                    return new SettingsLoadResult(new UserSettings(),true,
                        error + " Доступна копия " + Path.GetFileName(candidate) + ".",backup);
            }
            catch (FutureSettingsException ex) { Trace.TraceWarning(ex.Message); }
        }
        return new SettingsLoadResult(new UserSettings(),true,error);
    }

    public void Save(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.SchemaVersion > UserSettings.CurrentSchema)
            throw new FutureSettingsException(settings.SchemaVersion);
        settings.SchemaVersion = UserSettings.CurrentSchema;
        settings.Normalize();
        Directory.CreateDirectory(_directory);

        var existed = File.Exists(SettingsPath);
        var valid = existed && TryRead(SettingsPath, out _, writing: true) != null;
        var temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var bytes = JsonSerializer.SerializeToUtf8Bytes(settings, JsonOptions);
        if (bytes.Length > MaxFileSizeBytes)
            throw new IOException("Проект превышает допустимый размер файла настроек.");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }

            if (!existed)
            {
                File.Move(temporary, SettingsPath, false);
                return;
            }

            if (valid)
            {
                foreach (var name in SceneRecovery.Sources.Select(item => item.FileName).Where(name => name != "settings.json.bak"))
                {
                    var baseline = Path.Combine(_directory,name);
                    if (File.Exists(baseline)) continue;
                    var stage = baseline + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        File.Copy(SettingsPath,stage);
                        File.Move(stage,baseline);
                    }
                    finally { if (File.Exists(stage)) File.Delete(stage); }
                }
                File.Replace(temporary, SettingsPath, BackupPath, true);
            }
            else
            {
                File.Replace(temporary, SettingsPath, QuarantinePath(), true);
            }
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private string QuarantinePath() =>
        Path.Combine(_directory, $"settings.corrupted-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");

    public string? BackupBrokenFile()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return null;
            }

            var target = QuarantinePath();
            File.Move(SettingsPath, target, false);
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError("Не удалось переименовать повреждённый файл настроек: " + ex);
            return null;
        }
    }

    private static UserSettings? TryRead(string path, out string? error, bool writing = false)
    {
        error = null;

        try
        {
            if (new FileInfo(path).Length > MaxFileSizeBytes)
            {
                error = "Файл настроек слишком большой.";
                return null;
            }

            var json = File.ReadAllText(path);
            return SettingsMigration.Parse(json);
        }
        catch (Exception ex) when ((ex is JsonException or NotSupportedException) ||
                                   (!writing && (ex is IOException or UnauthorizedAccessException)))
        {
            Trace.TraceError("Не удалось прочитать настройки (" + path + "): " + ex);
            error = ex.Message;
            return null;
        }
    }
}
