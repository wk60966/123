using System.Diagnostics;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed record DesktopStatus(bool Running, bool HasBackup, string Description, bool Live);

public sealed class DesktopRuntime
{
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private readonly DesktopLayerService _applied = new();
    private readonly DesktopLayerService _live = new();
    private readonly DesktopApplyCoordinator _coordinator;
    private readonly DesktopBackgroundService _background;
    private readonly Task _watch;
    private readonly Task _forecast;
    private readonly IWeatherService _weather;
    private int _failures;
    private Task? _closing;
    private readonly TaskCompletionSource<bool> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public DesktopRuntime(DesktopBackgroundService background, IWeatherService weather)
    {
        _weather = weather;
        _background = background;
        _coordinator = new(background, _applied);
        var thread = new Thread(Pump) { IsBackground = true, Name = "Winter.Desktop.STA" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        _watch = WatchAsync();
        _forecast = PollAsync();
    }

    private void Pump()
    {
        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            dispatcher.UnhandledException += (_, e) =>
            {
                Trace.TraceError("Поток слоя: " + e.Exception);
                e.Handled = true;
                try
                {
                    _live.Stop();
                    _applied.Stop();
                    _applied.Conceal(false);
                    Changed?.Invoke(Status("Ошибка отрисовки. Слой остановлен."));
                }
                catch (Exception failure) { Trace.TraceError(failure.ToString()); }
            };
            _ready.TrySetResult(dispatcher);
            Dispatcher.Run();
        }
        catch (Exception ex) { _ready.TrySetException(ex); Trace.TraceError(ex.ToString()); }
        finally { _finished.TrySetResult(true); }
    }

    public event Action<DesktopStatus>? Changed;

    private DesktopStatus Status(string? note = null)
    {
        var visible = _live.IsRunning ? _live : _applied;
        return new(visible.IsRunning, _background.HasBackup,
            note ?? (visible.IsRunning ? visible.Description : "Слой остановлен"), _live.IsRunning);
    }

    private async Task<T> Run<T>(Func<T> work, bool discover = false)
    {
        var token = _stop.Token;
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var dispatcher = await _ready.Task.ConfigureAwait(false);
            var plan = discover ? await HostPlan.DiscoverAsync(token).ConfigureAwait(false) : null;
            return await dispatcher.InvokeAsync(() =>
            {
                if (discover) _applied.Plan = _live.Plan = plan;
                return work();
            }, DispatcherPriority.Normal, token).Task.ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public Task<DesktopStatus> ReadAsync() => Run(() => Status());
    internal Task<ClockReading[]> ReadClocksAsync() => Run(() => (_live.IsRunning ? _live : _applied).ReadClocks());

    public Task<DesktopBackgroundResult> StartAsync(UserSettings settings, string weather, bool live, bool full)
        => Run(() =>
        {
            _failures = 0;
            var layer = live ? _live : _applied;
            settings.DrawBackdrop = full || live;
            settings.UseProfiles = full && !live;
            if (!layer.Start(settings, weather, out var error)) return DesktopBackgroundResult.Fail(error);
            if (live) _applied.Conceal(true);
            return DesktopBackgroundResult.Ok(layer.Description);
        }, true);

    public Task<bool> UpdateAsync(UserSettings settings, string weather) => Run(() =>
    {
        if (!_live.IsRunning) return false;
        settings.DrawBackdrop = true;
        _live.RefreshLive(settings, weather);
        return true;
    });

    public Task<bool> WeatherAsync(string city, string weather, Conditions? sky) => Run(() =>
    {
        if (_live.IsRunning || _applied.Capture()?.Settings is not { Weather: true } s ||
            !string.Equals(s.City, city, StringComparison.OrdinalIgnoreCase)) return false;
        _applied.SetConditions(sky);
        _applied.UpdateWeather(weather);
        return true;
    });

    private void EndLive()
    {
        _live.Stop();
        _applied.Conceal(false);
    }

    public Task<bool> CancelAsync() => Run(() => { EndLive(); return true; });
    public Task<bool> StopAsync() => Run(() => { EndLive(); _applied.Stop(); return true; });

    public Task<DesktopBackgroundResult> ApplyAsync(UserSettings settings, string weather, bool still)
        => Run(() =>
        {
            if (still)
            {
                var result = _background.ApplyStatic(settings);
                if (result.Success)
                {
                    _live.Stop();
                    _applied.Stop();
                    _applied.Conceal(false);
                }
                return result;
            }

            var applied = _coordinator.Apply(settings, weather);
            if (applied.Success) EndLive();
            return applied;
        }, !still);

    public Task<DesktopBackgroundResult> PresentAsync(UserSettings settings, string weather) => Run(() =>
    {
        var result = _coordinator.Present(settings, weather);
        if (result.Success)
        {
            EndLive();
            _failures = 0;
        }
        return result;
    }, true);

    public Task<DesktopBackgroundResult> RestoreAsync() => Run(() => _coordinator.Restore());

    private async Task PollAsync()
    {
        var token = _stop.Token;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                try
                {
                    var current = await Run(() => _applied.Capture()).ConfigureAwait(false);
                    if (current?.Settings.Weather != true) continue;
                    var result = await _weather.GetAsync(current.Settings.City, token).ConfigureAwait(false);
                    await Run(() =>
                    {
                        if (!ReferenceEquals(current, _applied.Capture()) || _live.IsRunning) return false;
                        _applied.SetConditions(result.Sky);
                        _applied.UpdateWeather(result.Text);
                        return true;
                    }).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Trace.TraceWarning("Обновление погоды слоя: " + ex.Message);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task WatchAsync()
    {
        var token = _stop.Token;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                try
                {
                    var lost = await Run(() =>
                    {
                        if (!_applied.IsRunning && !_live.IsRunning) return false;
                        var screens = DisplayArea.Read();
                        return _applied.NeedsRepair(screens) || _live.NeedsRepair(screens);
                    }).ConfigureAwait(false);
                    if (lost)
                        await Run(Repair, true).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Trace.TraceWarning("Проверка Explorer: " + ex);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private bool Repair()
    {
        if (!_applied.IsRunning && !_live.IsRunning) return true;
        foreach (var group in new[] { _applied, _live })
        {
            if (group.Capture() is not { } current) continue;
            if (!group.Start(current.Settings, current.WeatherText, out var reason))
            {
                if (++_failures >= 5)
                {
                    _failures = 0;
                    _live.Stop();
                    _applied.Stop();
                    _applied.Conceal(false);
                    Changed?.Invoke(Status("Слой остановлен. Повторите запуск или выберите статичный фон. " + reason));
                }
                else Changed?.Invoke(Status("Восстановление слоя. " + reason));
                return false;
            }
        }
        _failures = 0;
        Changed?.Invoke(Status());
        return true;
    }

    public Task CloseAsync() => _closing ??= CloseCoreAsync();

    private async Task CloseCoreAsync()
    {
        try { await StopAsync().ConfigureAwait(false); }
        catch (Exception ex) { Trace.TraceWarning(ex.Message); }
        _stop.Cancel();
        try { await Task.WhenAll(_watch, _forecast).ConfigureAwait(false); }
        catch (Exception ex) { Trace.TraceError("Завершение наблюдения: " + ex.Message); }
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var dispatcher = await _ready.Task.ConfigureAwait(false);
            await dispatcher.InvokeAsync(() =>
            {
                try { _live.Dispose(); }
                finally
                {
                    try { _applied.Dispose(); }
                    finally { dispatcher.BeginInvokeShutdown(DispatcherPriority.Background); }
                }
            }).Task.ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
            await _finished.Task.ConfigureAwait(false);
            Changed = null;
            _stop.Dispose();
            _gate.Dispose();
        }
    }
}
