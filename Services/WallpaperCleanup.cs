using System.IO;
using System.Diagnostics;
using System.Text.Json;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed partial class WallpaperService
{
    private const long MaxFileSizeBytes = 30L * 1024 * 1024;

    private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg", ".bmp" };

    private readonly string _directory;

    public WallpaperService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NovogodniyRabochiyStol",
            "Wallpapers"))
    {
    }

    public WallpaperService(string directory)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
    }

    public string WallpapersDirectory => _directory;

    public void CleanupUnused(string? keepPath)
    {
        try
        {
            if (!Directory.Exists(_directory))
            {
                return;
            }

            if ((File.GetAttributes(_directory) & FileAttributes.ReparsePoint) != 0) return;
            var root = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(_directory)));
            if (root == null) return;

            if (new WallpaperStore(root).HasJournal) return;

            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(keepPath)) keep.Add(Path.GetFullPath(keepPath));
            foreach (var name in SceneRecovery.Sources.Select(item => item.FileName).Prepend("settings.json"))
            {
                var previous = Path.Combine(root,name);
                try
                {
                    if ((File.GetAttributes(previous) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) return;
                }
                catch (FileNotFoundException) { continue; }
                if (new FileInfo(previous).Length > SceneRecovery.Limit) return;
                var settings = SettingsMigration.Parse(File.ReadAllText(previous));
                foreach (var screen in settings.Profiles)
                    if(!string.IsNullOrWhiteSpace(screen.Photo)) keep.Add(Path.GetFullPath(screen.Photo));
                if (!string.IsNullOrWhiteSpace(settings.CustomWallpaper))
                    keep.Add(Path.GetFullPath(settings.CustomWallpaper));
            }

            foreach (var file in Directory.EnumerateFiles(_directory))
            {
                if (!AllowedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)
                    || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(file), "N", out _)
                    || keep.Contains(Path.GetFullPath(file)))
                    continue;

                try
                {
                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Trace.TraceWarning("Не удалось удалить старые обои: " + ex.Message);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or JsonException or FutureSettingsException)
        {
            Trace.TraceWarning("Очистка обоев не выполнена: " + ex.Message);
        }
    }
}
