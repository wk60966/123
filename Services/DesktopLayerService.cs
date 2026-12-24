using System.Diagnostics;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views;

namespace NovogodniyRabochiyStol.Services;

public sealed class DesktopLayerService : IDesktopLayerService
{
    private List<DesktopLayerWindow> _windows = new();
    private List<SceneViewModel> _scenes = new();
    private LayerSnapshot? _current;
    internal ClockReading[] ReadClocks() => _scenes.Select(scene => scene.ReadClock()).ToArray();
    private HostPlan? _active;
    private bool _hidden;
    internal HostPlan? Plan { get; set; }
    public bool IsRunning => _current != null;
    public bool IsHealthy => IsRunning && _windows.Count > 0 && _windows.All(w => w.EnsureHealthy());
    public string Description => _active == null ? "" : $"{_active.Name} · экранов {_windows.Count}";
    public event EventHandler? StateChanged;
    public LayerSnapshot? Capture() => _current;

    internal void Conceal(bool hidden)
    {
        _hidden = hidden;
        foreach (var scene in _scenes) scene.Conceal(hidden);
        foreach (var window in _windows)
        {
            window.Opacity = hidden ? 0 : 1;
            if (!hidden) window.RefreshBounds();
        }
    }

    internal bool NeedsRepair(DisplayArea[] screens) =>
        IsRunning && (_active == null || !_active.Screens.SequenceEqual(screens) || !IsHealthy);

    public bool Start(UserSettings settings, string weatherText, out string error)
    {
        error = "";
        var plan = Plan;
        if (plan?.Valid != true)
        {
            error = "Не найден безопасный узел Explorer. Доступен статичный фон.";
            return false;
        }

        var next = new List<DesktopLayerWindow>();
        var scenes = new List<SceneViewModel>();
        SceneViewModel? common = null;
        SceneViewModel Create(UserSettings source)
        {
            var result = new SceneViewModel();
            scenes.Add(result);
            result.Apply(source, weatherText);
            result.Conceal(_hidden);
            if (source.DrawBackdrop && result.BackgroundImage == null)
                throw new InvalidOperationException("Не удалось прочитать файл обоев.");
            return result;
        }
        try
        {
            foreach (var screen in plan.Screens)
            {
                var profile = settings.UseProfiles ? settings.Profiles.LastOrDefault(p => p.Screen == screen.Key) : null;
                var scene = profile == null ? (common ??= Create(settings)) : Create(profile.Resolve(settings));
                var window = new DesktopLayerWindow(scene, plan, screen) { Opacity = _hidden ? 0 : 1 };
                next.Add(window);
                if (!window.TryAttachToDesktop(out var reason)) throw new InvalidOperationException(reason);
                window.Show();
                window.RefreshBounds();
                if (!window.EnsureHealthy())
                    throw new InvalidOperationException($"Не удалось разместить слой на экране {screen.Width} × {screen.Height}.");
            }
        }
        catch (Exception ex)
        {
            Close(next, scenes);
            Trace.TraceError("Размещение слоя: " + ex);
            error = ex.Message;
            return false;
        }

        var old = _windows;
        var oldScene = _scenes;
        _windows = next;
        _scenes = scenes;
        _current = new(settings, weatherText);
        _active = plan;
        Close(old, oldScene);
        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    internal void RefreshLive(UserSettings settings, string weather)
    {
        if (_scenes.Count != 1 || !IsHealthy) throw new InvalidOperationException("Временный слой потерян.");
        _scenes[0].Apply(settings, weather);
        _current = new(settings, weather);
    }

    internal void SetConditions(Conditions? sky)
    {
        if (_current != null) _current.Settings.Sky = sky;
        foreach (var scene in _scenes) scene.SetConditions(sky);
    }

    public void UpdateWeather(string weatherText)
    {
        if (_current == null) return;
        foreach (var scene in _scenes) scene.SetWeatherText(weatherText);
        _current = _current with { WeatherText = weatherText };
    }

    public void Stop()
    {
        Close(_windows, _scenes);
        _windows.Clear();
        _active = null;
        _current = null;
        _scenes.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void Close(IEnumerable<DesktopLayerWindow> windows, IEnumerable<SceneViewModel> scenes)
    {
        foreach (var window in windows)
        {
            try { window.Close(); }
            catch (InvalidOperationException ex) { Trace.TraceWarning("Закрытие окна: " + ex); }
        }
        foreach (var scene in scenes) scene.Dispose();
    }

    public void Dispose() => Stop();
}
