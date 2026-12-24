using System.Diagnostics;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class DesktopApplyCoordinator
{
    private readonly IDesktopBackgroundService _background;
    private readonly IDesktopLayerService _layer;
    private int _busy;

    public DesktopApplyCoordinator(IDesktopBackgroundService background, IDesktopLayerService layer)
    {
        _background = background;
        _layer = layer;
    }

    public DesktopBackgroundResult Apply(UserSettings settings, string weather) =>
        Execute(settings ?? throw new ArgumentNullException(nameof(settings)), weather);

    public DesktopBackgroundResult Present(UserSettings settings, string weather)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0)
            return DesktopBackgroundResult.Fail("Рабочий стол занят.");
        try
        {
            if (_background.HasBackup)
                return DesktopBackgroundResult.Fail("Сначала верните исходный фон в разделе «Рабочий стол».");
            var temporary = settings.Copy();
            temporary.DrawBackdrop = true;
            temporary.UseProfiles = false;
            var previous = _layer.Capture();
            try
            {
                if (_layer.Start(temporary, weather, out var error) && _layer.IsHealthy)
                    return DesktopBackgroundResult.Ok("Временная сцена показана. При выходе исходный фон останется на месте.");
                throw new InvalidOperationException(string.IsNullOrEmpty(error) ? "Слой недоступен." : error);
            }
            catch (Exception ex)
            {
                if (!ReferenceEquals(previous, _layer.Capture()))
                {
                    if (previous == null) _layer.Stop();
                    else if (!_layer.Start(previous.Settings, previous.WeatherText, out var message))
                        return DesktopBackgroundResult.Fail(ex.Message + " Не удалось вернуть предыдущий слой. " + message);
                }
                return DesktopBackgroundResult.Fail(ex.Message + " Доступен автономный показ в редакторе.");
            }
        }
        finally { Volatile.Write(ref _busy, 0); }
    }

    public DesktopBackgroundResult Restore() => Execute(null, string.Empty);

    private DesktopBackgroundResult Execute(UserSettings? settings, string weather)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0)
            return DesktopBackgroundResult.Fail("Уже выполняется изменение рабочего стола.");

        try
        {
            var previous = _layer.Capture();
            var touched = false;
            DesktopBackgroundResult result;
            try
            {
                if (settings == null)
                {
                    result = _background.RestoreOriginal(() =>
                    {
                        touched = true;
                        _layer.Stop();
                        if (_layer.IsRunning)
                            throw new InvalidOperationException("Слой не остановился.");
                    });
                }
                else
                {
                    var overlay = JsonSerializer.Deserialize<UserSettings>(JsonSerializer.SerializeToUtf8Bytes(settings))
                        ?? throw new InvalidOperationException("Не удалось создать снимок сцены.");
                    overlay.Sky = settings.Sky;
                    overlay.GlassSource = settings.CustomWallpaper;
                    overlay.UseTemplateForGlass = string.IsNullOrEmpty(settings.CustomWallpaper);
                    overlay.CustomWallpaper = string.Empty;
                    overlay.DrawBackdrop = overlay.Effects.ColorEnabled || overlay.Effects.LiveGlass ||
                        (!overlay.ReduceMotion && (overlay.Effects.Parallax || overlay.Effects.Video || Modules.BackdropPlaylist.Available(overlay)));
                    result = _background.Apply(settings, () =>
                    {
                        touched = true;
                        if (!_layer.Start(overlay, weather, out var error))
                            throw new InvalidOperationException("Не удалось подготовить слой. " + error);
                    }, () => _layer.IsHealthy);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("Не удалось завершить операцию рабочего стола: " + ex);
                result = DesktopBackgroundResult.Fail(ex.Message);
            }

            if (result.Success || !touched)
                return result;

            try
            {
                if (previous == null)
                {
                    _layer.Stop();
                    if (_layer.IsRunning)
                        throw new InvalidOperationException("Новое окно слоя не остановилось.");
                }
                else
                {
                    if (!_layer.IsHealthy) _layer.Stop();
                    if (!_layer.Start(previous.Settings, previous.WeatherText, out var error) || !_layer.IsHealthy)
                        throw new InvalidOperationException("Слой не восстановлен. " + error);
                }
                return result;
            }
            catch (Exception ex)
            {
                Trace.TraceError("Не удалось вернуть прежнюю сцену: " + ex);
                return DesktopBackgroundResult.Fail(result.Message +
                    "\nНе удалось вернуть прежний слой. " + ex.Message +
                    "\nПроверьте рабочий стол и перезапустите слой вручную.");
            }
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }
}
