using System.Diagnostics;
using System.IO;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed partial class DesktopBackgroundService : IDesktopBackgroundService
{
    private readonly WallpaperStore _store;
    private readonly IWallpaperPlatform _platform;

    public DesktopBackgroundService(string rootDirectory, IWallpaperPlatform platform)
    {
        _store = new WallpaperStore(rootDirectory);
        _platform = platform ?? throw new ArgumentNullException(nameof(platform));
    }

    public bool HasBackup => _store.HasJournal;

    public DesktopBackgroundResult Apply(UserSettings settings, Action prepareLayer, Func<bool> layerReady) =>
        Run(settings, prepareLayer, layerReady, null);

    public DesktopBackgroundResult ApplyStatic(UserSettings settings)
    {
        var copy = settings.Copy();
        copy.StaticComposition = true;
        return Run(copy, null, null, null);
    }

    public DesktopBackgroundResult RestoreOriginal(Action stopLayer) =>
        Run(null, null, null, stopLayer);

    private DesktopBackgroundResult Run(UserSettings? settings, Action? prepareLayer,
        Func<bool>? layerReady, Action? stopLayer)
    {
        try
        {
            using var lease = _store.Lock();
            return Change(settings, prepareLayer, layerReady, stopLayer);
        }
        catch (Exception ex)
        {
            Trace.TraceError("Ошибка доступа к журналу обоев: " + ex);
            return DesktopBackgroundResult.Fail(Manual("Операция с журналом обоев не завершена. " + ex.Message));
        }
    }

    private DesktopBackgroundResult Change(UserSettings? settings, Action? prepareLayer,
        Func<bool>? layerReady, Action? stopLayer)
    {
        var restore = settings == null;
        byte[]? oldBytes = null;
        WallpaperBackup? before = null;
        string? candidate = null;
        var pendingWritten = false;
        var writeAttempted = false;

        try
        {
            oldBytes = _store.ReadBytes();
            var old = oldBytes == null ? null : _store.Parse(oldBytes);
            if (restore && old == null)
                return DesktopBackgroundResult.Fail(Manual("Журнал исходного фона не найден."));
            if (!restore && old?.Pending != null)
                return DesktopBackgroundResult.Fail(Manual(
                    "Предыдущее изменение прервано. Сначала выберите «Вернуть исходный фон»."));

            var current = _platform.Read();
            if (old == null && _store.IsGeneratedImage(current.Path))
                throw new InvalidDataException("Сейчас установлены обои приложения, но исходный журнал отсутствует.");

            var originalState = old == null ? null : _store.Resolve(old.Original);
            WallpaperState target;
            if (restore)
            {
                target = originalState!;
            }
            else
            {
                Directory.CreateDirectory(_store.AppliedFolder);
                candidate = Path.Combine(_store.AppliedFolder, $"applied-{Guid.NewGuid():N}.png");
                _platform.Render(settings!, candidate);
                if (new FileInfo(candidate).Length == 0)
                    throw new InvalidDataException("Получен пустой файл обоев.");
                target = new WallpaperState(candidate, WallpaperPosition.Fill);
            }

            before = _store.Capture(current);
            var original = old?.Original ?? before;
            var journal = new WallpaperJournal(1, original, before, old?.ActiveImage,
                settings ?? old?.AppliedSettings, restore ? old?.SettingsBeforeApply : _store.ReadSettings());
            _store.Save(journal);
            pendingWritten = true;

            if (!restore && !settings!.StaticComposition)
            {
                prepareLayer!();
                RequireLayer(layerReady!);
            }

            if (!Same(_platform.Read(), current))
                throw new InvalidOperationException("Во время подготовки фон изменился. Повторите операцию.");

            writeAttempted = true;
            _platform.Write(target);
            Verify(target);

            if (restore)
            {
                stopLayer!();
                _store.Replace(null);
            }
            else
            {
                if (!settings!.StaticComposition) RequireLayer(layerReady!);
                _store.Save(journal with { Pending = null, ActiveImage = candidate });
            }

            if (before != original && !PathEquals(before.CopyPath, target.Path))
                WallpaperStore.TryDelete(before.CopyPath);
            if (restore && !PathEquals(original.CopyPath, target.Path) &&
                !PathEquals(original.CopyPath, original.State.Path) &&
                Path.GetFileName(original.CopyPath).StartsWith("original-", StringComparison.Ordinal) &&
                Guid.TryParseExact(Path.GetFileNameWithoutExtension(original.CopyPath)[9..], "N", out _))
                WallpaperStore.TryDelete(original.CopyPath);
            if (old?.ActiveImage is string previous && !PathEquals(previous, target.Path)
                && !PathEquals(previous, original.State.Path))
                WallpaperStore.TryDelete(previous);

            if (!restore)
                return DesktopBackgroundResult.Ok("Оформление применено. Исходный фон сохранён.");
            var fromCopy = target.Path.Length > 0 && PathEquals(target.Path, original.CopyPath);
            return DesktopBackgroundResult.Ok(fromCopy
                ? "Фон возвращён из постоянной копии. Не удаляйте файл:\n" + target.Path
                : "Исходный фон и режим размещения восстановлены.");
        }
        catch (Exception ex)
        {
            Trace.TraceError("Ошибка изменения фона: " + ex);
            var detail = ex is System.Text.Json.JsonException or KeyNotFoundException
                ? "Не удалось прочитать журнал обоев. Существующий файл сохранён."
                : ex.Message;
            var message = (restore ? "Не удалось вернуть фон. " : "Не удалось применить оформление. ") + detail;
            string? rollbackPath = null;
            try
            {
                if (writeAttempted)
                {
                    var previous = _store.Resolve(before!);
                    rollbackPath = previous.Path;
                    _platform.Write(previous);
                    Verify(previous);
                    message += "\nВосстановлен фон перед этой операцией.";
                }
                if (pendingWritten)
                    _store.Replace(oldBytes);
            }
            catch (Exception rollbackError)
            {
                Trace.TraceError("Ошибка отката фона: " + rollbackError);
                return DesktopBackgroundResult.Fail(Manual(message +
                    "\nОткат не завершён. " + rollbackError.Message +
                    "\nСохранён журнал. Повторите «Вернуть исходный фон»."));
            }

            if (before != null && !PathEquals(before.CopyPath, rollbackPath))
                WallpaperStore.TryDelete(before.CopyPath);
            if (!PathEquals(candidate, rollbackPath))
                WallpaperStore.TryDelete(candidate);
            return DesktopBackgroundResult.Fail(restore || !pendingWritten ? Manual(message) : message);
        }
    }

    private static void RequireLayer(Func<bool> ready)
    {
        if (!ready())
            throw new InvalidOperationException("Слой потерял связь с рабочим столом Windows.");
    }

    private void Verify(WallpaperState expected)
    {
        if (!Same(_platform.Read(), expected))
            throw new InvalidOperationException("Windows не подтвердила фон и режим размещения.");
    }

    private static bool Same(WallpaperState left, WallpaperState right) =>
        left.Position == right.Position && left.SolidColor == right.SolidColor && PathEquals(left.Path, right.Path);

    private static bool PathEquals(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private string Manual(string reason) => reason +
        "\n\nДля ручного возврата откройте «Параметры → Персонализация → Фон» и выберите прежнее изображение " +
        "или режим. Папка резервных копий:\n" + _store.Folder;
}
