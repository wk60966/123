using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

internal sealed record WallpaperJournal(
    int Version,
    WallpaperBackup Original,
    WallpaperBackup? Pending,
    string? ActiveImage,
    UserSettings? AppliedSettings,
    string? SettingsBeforeApply);

internal sealed class WallpaperStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _root;
    public string Folder { get; }
    public string AppliedFolder { get; }
    public string JournalPath => Path.Combine(Folder, "backup.json");

    public WallpaperStore(string root)
    {
        _root = Path.GetFullPath(root);
        Folder = Path.Combine(_root, "Backup");
        AppliedFolder = Path.Combine(_root, "Applied");
    }

    public bool HasJournal
    {
        get
        {
            try { return Exists(JournalPath); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return true; }
        }
    }

    public FileStream Lock()
    {
        Directory.CreateDirectory(Folder);
        return new FileStream(Path.Combine(Folder, "operation.lock"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
    }

    public string? ReadSettings()
    {
        var path = Path.Combine(_root, "settings.json");
        if (!Exists(path)) return null;
        if (new FileInfo(path).Length > 1_000_000)
            throw new InvalidDataException("Слишком большой файл настроек. Сначала восстановите настройки.");
        return File.ReadAllText(path);
    }

    public byte[]? ReadBytes()
    {
        if (!Exists(JournalPath)) return null;
        if (new FileInfo(JournalPath).Length > 8_000_000)
            throw new InvalidDataException("Превышен размер журнала восстановления.");
        return File.ReadAllBytes(JournalPath);
    }

    public WallpaperJournal Parse(byte[] bytes)
    {
        using var document = JsonDocument.Parse(bytes);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Журнал обоев повреждён.");
        if (!root.TryGetProperty("Version", out _))
        {
            if (!root.TryGetProperty("OriginalCopyPath", out _))
                throw new InvalidDataException("У журнала обоев нет версии или пути к резервной копии.");
            return ReadLegacy(root);
        }

        var journal = root.Deserialize<WallpaperJournal>(Options);
        if (journal is null || journal.Version != 1 || journal.Original is null
            || !root.TryGetProperty("Pending", out _) || !root.TryGetProperty("ActiveImage", out _))
            throw new InvalidDataException("Неизвестный или неполный журнал обоев.");
        Validate(journal.Original);
        if (journal.Pending != null) Validate(journal.Pending);
        if (journal.ActiveImage != null && !IsGeneratedImage(journal.ActiveImage))
            throw new InvalidDataException("Неверный путь к применённым обоям.");
        return journal;
    }

    private WallpaperJournal ReadLegacy(JsonElement root)
    {
        if (root.GetProperty("OriginalUnknown").GetBoolean())
            throw new InvalidDataException("В старой версии исходный фон не был определён.");
        var copy = root.GetProperty("OriginalCopyPath").GetString();
        if (string.IsNullOrEmpty(copy) || !InFolder(copy, Folder)
            || !Path.GetFileName(copy).StartsWith("original-wallpaper.", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Некорректная копия фона v3.");
        var position = root.GetProperty("TileWallpaper").GetString() == "1"
            ? WallpaperPosition.Tile
            : root.GetProperty("WallpaperStyle").GetString() switch
            {
                "0" or null => WallpaperPosition.Center,
                "2" => WallpaperPosition.Stretch,
                "6" => WallpaperPosition.Fit,
                "10" => WallpaperPosition.Fill,
                "22" => WallpaperPosition.Span,
                _ => throw new InvalidDataException("Неизвестный стиль обоев v3.")
            };
        RequireLocal(copy);
        var backup = new WallpaperBackup(new WallpaperState(copy, position), copy, Hash(copy));
        Validate(backup);
        return new WallpaperJournal(1, backup, null, null, null, null);
    }

    public void Save(WallpaperJournal journal)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(journal, Options);
        if (bytes.Length > 8_000_000)
            throw new InvalidDataException("Недостаточно места в журнале обоев для снимка настроек.");
        Parse(bytes);
        Replace(bytes);
    }

    public void Replace(byte[]? bytes)
    {
        if (bytes == null)
        {
            File.Delete(JournalPath);
            return;
        }

        var temp = Path.Combine(Folder, $"journal-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            if (!File.ReadAllBytes(temp).AsSpan().SequenceEqual(bytes))
                throw new IOException("Проверка записи журнала обоев не пройдена.");
            File.Move(temp, JournalPath, true);
        }
        finally
        {
            TryDelete(temp);
        }
    }

    public WallpaperBackup Capture(WallpaperState state)
    {
        if (state.SolidColor.HasValue)
        {
            var solid = new WallpaperBackup(state, string.Empty, string.Empty);
            Validate(solid);
            return solid;
        }

        RequireLocal(state.Path);
        var extension = Path.GetExtension(state.Path).ToLowerInvariant();
        if (extension.Length == 0)
        {
            using var source = File.OpenRead(state.Path);
            Span<byte> header = stackalloc byte[8];
            source.ReadExactly(header);
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) extension = ".jpg";
            else if (header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) extension = ".png";
            else if (header[0] == 66 && header[1] == 77) extension = ".bmp";
        }
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".jfif" or ".tif" or ".tiff"))
            throw new InvalidDataException("Нельзя надёжно сохранить файл этого типа. Используйте «Только слой».");

        var copy = Path.Combine(Folder, $"original-{Guid.NewGuid():N}{extension}");
        try
        {
            using var input = File.OpenRead(state.Path);
            using (var output = new FileStream(copy, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
                output.Flush(true);
            }
            input.Position = 0;
            var digest = Convert.ToHexString(SHA256.HashData(input));
            if (input.Length == 0 || Hash(copy) != digest)
                throw new IOException("Копия обоев не прошла проверку SHA-256.");
            var backup = new WallpaperBackup(state, copy, digest);
            Validate(backup);
            return backup;
        }
        catch
        {
            TryDelete(copy);
            throw;
        }
    }

    public WallpaperState Resolve(WallpaperBackup backup)
    {
        Validate(backup);
        var state = backup.State;
        if (state.SolidColor.HasValue) return state;
        if (Path.HasExtension(state.Path) && !InFolder(state.Path, Path.Combine(_root, "Wallpapers"))
            && Matches(state.Path, backup.Sha256)) return state;
        if (Matches(backup.CopyPath, backup.Sha256)) return state with { Path = backup.CopyPath };
        throw new InvalidDataException("Оригинал и резервная копия недоступны или изменились.");
    }

    private void Validate(WallpaperBackup backup)
    {
        var state = backup.State;
        if (state is null || !Enum.IsDefined(state.Position))
            throw new InvalidDataException("Неизвестный режим размещения обоев.");
        if (state.SolidColor is uint color)
        {
            if (state.Path != "" || backup.CopyPath != "" || backup.Sha256 != "" || color > 0xFFFFFF)
                throw new InvalidDataException("Некорректное описание однотонного фона.");
            return;
        }
        RequireLocal(state.Path);
        RequireLocal(backup.CopyPath);
        if (!InFolder(backup.CopyPath, Folder)
            || !Path.GetFileName(backup.CopyPath).StartsWith("original-", StringComparison.OrdinalIgnoreCase)
            || backup.Sha256 is not { Length: 64 } || !backup.Sha256.All(Uri.IsHexDigit))
            throw new InvalidDataException("Нарушена структура резервной копии.");
    }

    private static void RequireLocal(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)
            || path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal)
            || new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network)
            throw new InvalidDataException("Для замены фона требуется локальная картинка. Доступен режим «Только слой».");
    }

    public bool IsGeneratedImage(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !InFolder(path, AppliedFolder)) return false;
        var name = Path.GetFileNameWithoutExtension(path);
        return name.StartsWith("applied-", StringComparison.Ordinal)
            && Guid.TryParseExact(name[8..], "N", out _) && Path.GetExtension(path) == ".png";
    }

    private static bool InFolder(string path, string folder) =>
        string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), folder, StringComparison.OrdinalIgnoreCase);

    private static bool Exists(string path)
    {
        try { File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
    }

    private static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }

    private static bool Matches(string path, string digest)
    {
        try { return string.Equals(Hash(path), digest, StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    public static void TryDelete(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning("Не удалось удалить временный файл: " + ex.Message);
        }
    }
}
