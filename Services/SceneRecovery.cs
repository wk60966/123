using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

internal sealed record RecoveryEntry(RecoverySource Source, DateTime? Saved, UserSettings? Scene, string Detail);

internal sealed partial class SceneRecovery(string directory)
{
    internal string Point => Path.Combine(directory, "rehearsal.nrst");

    internal IReadOnlyList<RecoveryEntry> Inspect()
    {
        var entries = new List<RecoveryEntry>();
        foreach (var source in Sources)
        {
            var file = new FileInfo(Path.Combine(directory, source.FileName));
            try
            {
                if (!file.Exists)
                {
                    entries.Add(new(source, null, null, "Копия пока недоступна."));
                    continue;
                }
                if (file.Length > Limit || (file.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Проверьте размер и тип файла.");
                var data = SettingsMigration.Parse(File.ReadAllText(file.FullName));
                var scene = WinterProject.Portable(data);
                if (data.CustomWallpaper.Length > 0)
                    scene.CustomWallpaper = RequirePhoto(data.CustomWallpaper);
                var clock = scene.Widgets.Single(w => w.Kind == WidgetKind.Clock);
                var time = !clock.Visible ? "скрыты" : scene.ShowSeconds ? "с секундами" : "без секунд";
                var background = scene.CustomWallpaper.Length == 0 ? "встроенный фон" : "своё фото";
                var info = $"{TemplateCatalog.GetById(scene.Template).Name}  ·  {background}  ·  часы {time}  ·  надписей {scene.Labels.Count}";
                entries.Add(new(source, file.LastWriteTime, scene, info));
            }
            catch (FutureSettingsException ex) { entries.Add(new(source, null, null, ex.Message)); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException or
                UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                entries.Add(new(source, null, null, ex is InvalidDataException ? ex.Message :
                    "Копия не читается. Файл сохранён без изменений."));
            }
        }
        return entries;
    }

    private string RequirePhoto(string path)
    {
        var folder = Path.GetFullPath(Path.Combine(directory, "Wallpapers"));
        if (!Path.IsPathFullyQualified(path) || !string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),
                folder, StringComparison.OrdinalIgnoreCase) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _))
            throw new InvalidDataException("Фотография вне папки импорта. Откройте её вручную через «Свои обои».");
        var file = new FileInfo(path);
        if (!file.Exists || file.Length is <= 0 or > 31457280 ||
            (file.Attributes & FileAttributes.ReparsePoint) != 0 ||
            (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Фотография недоступна. Выберите другую копию или верните импортированный файл.");
        return file.FullName;
    }

    internal void SavePoint(UserSettings project, bool replace)
    {
        Directory.CreateDirectory(directory);
        var stage = Path.Combine(directory, "verify-" + Guid.NewGuid().ToString("N"));
        var archive = Path.Combine(stage, "check.nrst");
        Directory.CreateDirectory(stage);
        try
        {
            if (project.CustomWallpaper.Length > 0) RequirePhoto(project.CustomWallpaper);
            WinterProject.Write(archive, project);
            var verification = WinterProject.Read(archive, new WallpaperService(Path.Combine(stage, "Wallpapers")));
            if (System.Text.Json.JsonSerializer.Serialize(verification.Effects.Movie) != System.Text.Json.JsonSerializer.Serialize(project.Effects.Movie) ||
                verification.Template != project.Template || verification.TimeFormat != project.TimeFormat ||
                verification.ShowSeconds != project.ShowSeconds || verification.DateFormat != project.DateFormat ||
                verification.Snow != project.Snow || verification.SnowIntensity != project.SnowIntensity ||
                verification.City != project.City || verification.PhotoOnly != project.PhotoOnly ||
                !WidgetCatalog.Build(project).SequenceEqual(WidgetCatalog.Build(verification)) ||
                (verification.CustomWallpaper.Length > 0) != (project.CustomWallpaper.Length > 0))
                throw new InvalidDataException("Контрольное чтение дало другую сцену. Прошлая точка сохранена.");
            if (project.CustomWallpaper.Length > 0)
            {
                using var original = File.OpenRead(project.CustomWallpaper);
                using var restored = File.OpenRead(verification.CustomWallpaper);
                if (original.Length != restored.Length || !SHA256.HashData(original).SequenceEqual(SHA256.HashData(restored)))
                    throw new InvalidDataException("Содержимое фото изменилось. Сохраните точку ещё раз.");
            }
            if (replace && File.Exists(Point)) File.Replace(archive, Point, null, true);
            else File.Move(archive, Point, false);
        }
        finally
        {
            try { Directory.Delete(stage, true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { System.Diagnostics.Trace.TraceWarning("Не удалось убрать временную проверку. " + ex.Message); }
        }
    }
}
