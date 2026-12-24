using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public static class WinterProject
{
    public static bool Supports(string file) => Path.GetExtension(file).ToLowerInvariant() is ".zip" or ".nrst" or ".winter";
    private const int ImageLimit = 30 * 1024 * 1024;
    private const int JsonLimit = 512 * 1024;
    private static readonly string[] Photos = ["photo.jpg", "photo.jpeg", "photo.png", "photo.bmp"];

    internal static UserSettings Portable(UserSettings s)
    {
        var scene = new UserSettings
        {
            Template = s.Template, Snow = s.Snow, SnowIntensity = s.SnowIntensity, SnowFps = s.SnowFps,
            SnowWind = s.SnowWind, SnowSize = s.SnowSize, City = s.City, TimeFormat = s.TimeFormat,
            ShowSeconds = s.ShowSeconds, DateFormat = s.DateFormat, PhotoOnly = s.PhotoOnly,
            Effects = s.Effects with { Video = false, VideoPath = "", Shortcuts = false, Playlist = false, ChimeMeter = false }
        };
        WidgetCatalog.Store(scene, WidgetCatalog.Build(s));
        return scene;
    }

    public static void Write(string file, UserSettings source)
    {
        var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                var scene = Portable(source);
                if (source.CustomWallpaper.Length > 0)
                {
                    var name = "photo" + Path.GetExtension(source.CustomWallpaper).ToLowerInvariant();
                    if (!Photos.Contains(name)) throw new InvalidDataException("Неизвестный формат фото.");
                    using var input = File.OpenRead(source.CustomWallpaper);
                    using var image = zip.CreateEntry(name, CompressionLevel.NoCompression).Open();
                    CopyLimited(input, image, ImageLimit);
                    scene.CustomWallpaper = name;
                }
                using var data = zip.CreateEntry("scene.json").Open();
                var bytes = JsonSerializer.SerializeToUtf8Bytes(scene);
                if (bytes.Length > JsonLimit) throw new InvalidDataException("Слишком большой проект.");
                data.Write(bytes);
            }
            File.Move(temp, file, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static UserSettings Read(string file, IWallpaperService photos)
    {
        if (new FileInfo(file).Length > ImageLimit + 2 * JsonLimit) throw new InvalidDataException("Слишком большой архив.");
        using var zip = ZipFile.OpenRead(file);
        if (zip.Entries.Count is < 1 or > 2 || zip.GetEntry("scene.json") is not { } entry)
            throw new InvalidDataException("Неверная структура проекта.");
        using var data = new MemoryStream();
        using (var input = entry.Open()) CopyLimited(input, data, JsonLimit);
        var json = Encoding.UTF8.GetString(data.ToArray());
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("SchemaVersion", out _)
            || !doc.RootElement.TryGetProperty("Widgets", out var widgets) || widgets.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Не найдены слои проекта.");
        var incoming = SettingsMigration.Parse(json);
        if (incoming.Labels.Any(label => label.Id.Length > 90))
            throw new InvalidDataException("Слишком длинный идентификатор надписи.");
        var scene = Portable(incoming);
        var name = incoming.CustomWallpaper;
        if (name.Length == 0 && zip.Entries.Count == 1) return scene;
        if (!Photos.Contains(name) || zip.GetEntry(name) is not { } photo) throw new InvalidDataException("Некорректное вложение.");
        var temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + Path.GetExtension(name));
        try
        {
            using (var input = photo.Open())
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                CopyLimited(input, output, ImageLimit);
            scene.CustomWallpaper = photos.Import(temp, out var error) ?? throw new InvalidDataException(error);
            return scene;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    private static void CopyLimited(Stream input, Stream output, int limit)
    {
        var buffer = new byte[65536];
        int amount;
        while ((amount = input.Read(buffer)) > 0)
        {
            limit -= amount;
            if (limit < 0) throw new InvalidDataException("Превышен размер вложения.");
            output.Write(buffer, 0, amount);
        }
    }
}
