using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Rendering;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class SceneViewModel : ObservableObject, IDisposable
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Normal);
    private readonly Guid _clockId = Guid.NewGuid();
    private DateTimeOffset _lastSample;
    private long _clockTicks;
    private DesktopVisibilityMonitor? _monitor;
    private readonly Modules.BackdropPlaylist _playlist;
    private WidgetViewModel? _selected;
    private string? _wallpaper;
    private UserSettings _settings = new();
    private bool _paused;
    private bool _disposed;

    private readonly bool _poster;
    public SceneViewModel(bool isEditable = false, bool thumbnail = false, bool poster = false)
    {
        _playlist = new Modules.BackdropPlaylist(RefreshArtwork);
        var view = new System.Windows.Data.ListCollectionView(Widgets);
        view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(WidgetViewModel.Stack),
            System.ComponentModel.ListSortDirection.Descending));
        view.SortDescriptions.Add(new System.ComponentModel.SortDescription(nameof(WidgetViewModel.Order),
            System.ComponentModel.ListSortDirection.Ascending));
        Layers = view;
        IsEditable = isEditable;
        _poster = poster;
        IsThumbnail = thumbnail;
        _timer.Tick += Tick;
    }

    public bool IsEditable { get; }
    private bool _previewHidden;
    public bool IsThumbnail { get; }
    private bool _showcase;
    public void Showcase(bool enabled)
    {
        if (!IsThumbnail || _disposed || _showcase == enabled) return;
        _showcase = enabled;
        Plan = new ScenePlan(BackgroundImage as BitmapSource, new SceneEffects
        {
            Garland = enabled, Cinema = enabled, Aurora = enabled && !Template.WidgetsOnRight,
            Glow = 82, Tempo = 72, Parallax = enabled, Depth = 12
        }, 30, !enabled, false) { Classic = Template.WidgetsOnRight, Artwork = Template.Id };
        UpdateTime();
        OnPropertyChanged(nameof(ShowSnow));
    }
    public void SetPreviewActive(bool visible)
    {
        if (!IsEditable || IsThumbnail || _disposed) return;
        _previewHidden = !visible;
        RefreshPause();
    }
    private bool _concealed;
    private (bool Fullscreen, bool Battery) _policy;
    private ScenePlan? _plan;
    private string _colorStatus = "";
    private string _videoStatus = "";
    public string ColorStatus { get => _colorStatus; private set => SetProperty(ref _colorStatus, value); }
    public string VideoStatus { get => _videoStatus; private set => SetProperty(ref _videoStatus, value); }
    public ScenePlan? Plan { get => _plan; private set => SetProperty(ref _plan, value); }

    internal void Conceal(bool hidden)
    {
        _concealed = hidden;
        RefreshPause();
    }

    public bool PhotoOnly => _settings.PhotoOnly;
    public TemplateInfo Template { get; private set; } = TemplateCatalog.Default;
    public ImageSource? SaladImage { get; private set; }
    internal Palette? Colors { get; private set; }
    public IReadOnlyList<string> Swatches => Colors?.Swatches ?? Array.Empty<string>();
    public ImageSource? BackgroundImage { get; private set; }
    public bool DrawBackdrop => IsEditable || _settings.DrawBackdrop;
    public Brush BackgroundBrush => MediaLoader.BrushFromHex(Template.BackgroundColor);
    public bool ShowSnow => _settings.Snow && !_settings.StaticComposition && (!IsThumbnail || _showcase) && !_settings.ReduceMotion;
    private Conditions? WeatherSky => _settings.Weather && _settings.Effects.WeatherSync ? _settings.Sky : null;
    public int SnowIntensity => IsThumbnail ? 1 : WeatherSky?.Density(_settings.SnowIntensity) ?? _settings.SnowIntensity;
    internal void SetConditions(Conditions? sky)
    {
        _settings.Sky = sky;
        OnPropertyChanged(nameof(SnowIntensity));
        OnPropertyChanged(nameof(SnowWind));
        if (_settings.Effects.WeatherSync || _settings.Effects.FrostWeather) RefreshArtwork();
    }
    public int SnowFps => _settings.SnowFps;
    public double SnowWind => WeatherSky?.Drift ?? _settings.SnowWind / 100.0;
    public double SnowSizeScale => _settings.SnowSize / 100.0;
    public global::Polaris.Atlas.Film? Director => _settings.Effects.Movie;
    public OrbitScore? Constellation => _settings.Effects.Orbit;
    public bool OrbitStill => _settings.ReduceMotion || IsThumbnail || _poster || _settings.StaticComposition;
    public bool OrbitPoster => _settings.StaticComposition || IsThumbnail;
    public bool IsSnowPaused => _paused;
    public ObservableCollection<WidgetViewModel> Widgets { get; } = new();
    public System.ComponentModel.ICollectionView Layers { get; }
    public WidgetViewModel? Selected
    {
        get => _selected;
        set
        {
            if (value == null || !SetProperty(ref _selected, value) || !IsEditable || _settings.StaticComposition) return;
            foreach (var w in Widgets) w.Marked = ReferenceEquals(w, value);
        }
    }

    public bool Snap { get; set; } = true;
    private bool _gridSnap, _warnings;
    private int _gridIndex = 1;
    private bool _meter;
    public bool Meter { get => _meter; set => SetProperty(ref _meter,value); }
    public bool GridSnap { get => _gridSnap; set => SetProperty(ref _gridSnap,value); }
    public bool Warnings { get => _warnings; set => SetProperty(ref _warnings,value); }
    public int[] GridUnits { get; } = [8,16,24,32];
    public int GridUnit => GridUnits[_gridIndex];
    public int GridIndex
    {
        get => _gridIndex;
        set { if (value is >= 0 and <= 3) SetProperty(ref _gridIndex,value); }
    }
    public bool Gesturing { get; private set; }
    public event Action? GestureEnded;
    public void BeginGesture() => Gesturing = true;
    public void EndGesture()
    {
        if (!Gesturing) return;
        Gesturing = false;
        GestureEnded?.Invoke();
    }

    public void Mark(WidgetViewModel item, bool additive)
    {
        var group = Widgets.Where(w => w.Marked).ToArray();
        if (additive && item.Marked && group.Length > 1)
        {
            if (Selected == item) Selected = group.First(w => w != item);
            foreach (var w in group) w.Marked = w != item;
            return;
        }
        var keep = additive || item.Marked;
        Selected = item;
        if (keep) foreach (var w in group) w.Marked = true;
        item.Marked = true;
    }
    public event Action<WidgetViewModel>? Changed;
    internal void Edited(WidgetViewModel item)
    {
        if (item.Kind == WidgetKind.Countdown && item.Visible) UpdateTime();
        Changed?.Invoke(item);
    }

    public void Apply(UserSettings settings, string weatherText)
    {
        var selected = Selected?.Id;
        var sameTemplate = Template.Id == settings.Template;
        Configure(settings);
        var specs = WidgetCatalog.Build(settings);
        if (!IsEditable && sameTemplate && Widgets.Count == specs.Count &&
            Widgets.Select(w => w.Id).SequenceEqual(specs.Select(s => s.Id)))
        {
            for (int i = 0; i < specs.Count; i++)
                Widgets[i].UpdateFrom(specs[i]);
            SetWeatherText(weatherText);
            UpdateTime();
            return;
        }
        Widgets.Clear();
        foreach (var spec in specs)
        {
            if (settings.StaticComposition && spec.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Weather or WidgetKind.Countdown)
                continue;
            Widgets.Add(new(spec, this));
        }
        Selected = Widgets.FirstOrDefault(w => w.Id == selected)
            ?? Widgets.FirstOrDefault(w => w.Kind == WidgetKind.Clock) ?? Widgets.FirstOrDefault();
        SetWeatherText(weatherText);
        UpdateTime();
    }

    public void Configure(UserSettings settings)
    {
        var changedMode = _settings.PhotoOnly != settings.PhotoOnly;
        _settings = settings;
        if (changedMode)
            foreach (var item in Widgets) item.UpdateBackdrop();
        if (Template.Id != settings.Template || SaladImage == null)
        {
            Template = TemplateCatalog.GetById(settings.Template);
            SaladImage = SceneArtwork.Load(Template.SaladImageUri, IsThumbnail ? 320 : 1536);
        }
        var still = _poster || IsThumbnail || settings.StaticComposition;
        var policy = (Fullscreen: settings.PauseOnFullscreen, Battery: settings.Effects.PauseOnBattery);
        if (_policy != policy || still) ReleaseMonitor();
        _policy = policy;
        if (!still && !_disposed && _monitor == null && (!IsEditable || _policy.Fullscreen || _policy.Battery))
        {
            _monitor = new DesktopVisibilityMonitor(_policy.Fullscreen, _policy.Battery, !IsEditable);
            _monitor.Changed += MonitorChanged;
        }
        RefreshPause();
        UpdateTime();
        foreach (var name in new[] { nameof(DrawBackdrop), nameof(BackgroundBrush), nameof(BackgroundImage),
            nameof(Director), nameof(Constellation), nameof(OrbitStill), nameof(OrbitPoster), nameof(ShowSnow), nameof(SnowIntensity), nameof(SnowFps), nameof(SnowWind), nameof(SnowSizeScale) })
            OnPropertyChanged(name);
    }

    private void RefreshArtwork()
    {
        if (_disposed) return;
        var settings = _settings;
        var still = _poster || IsThumbnail || settings.StaticComposition;
        var artwork = TemplateCatalog.GetById(_playlist.Select(settings, DrawBackdrop && !still, _paused));
        var path = DrawBackdrop && settings.GlassSource.Length == 0 ? settings.CustomWallpaper : settings.GlassSource;
        var useArt = DrawBackdrop || settings.UseTemplateForGlass || path.Length > 0;
        var source = !useArt ? null : path.Length == 0 ? artwork.Wallpaper : path;
        if (_wallpaper != source)
        {
            _wallpaper = source;
            BackgroundImage = useArt ? SceneArtwork.Background(artwork, path,
                IsThumbnail ? 960 : IsEditable && !settings.StaticComposition ? 1920 : 3840) : null;
            Colors = !IsThumbnail && BackgroundImage is BitmapSource bmp ? new Palette(bmp) : null;
            OnPropertyChanged(nameof(Swatches));
            foreach (var widget in Widgets) widget.UpdateBackdrop();
        }
        var effects = settings.PhotoOnly ? settings.Effects with { Garland = false } : settings.Effects;
        if (settings.PhotoOnly) effects = effects with { Aurora = false, Tree = false };
        if (path.Length > 0 || effects.Video) effects = effects with { Cinema = false };
        Plan = new ScenePlan(DrawBackdrop ? BackgroundImage as BitmapSource : null, effects,
            settings.SnowFps, still, settings.ReduceMotion, SetColorStatus, SetVideoStatus)
        {
            Temperature = settings.Weather ? settings.Sky?.Temperature : null,
            Classic = artwork.WidgetsOnRight, Artwork = artwork.Id, ClearSky = WeatherSky?.Clear == true && !settings.PhotoOnly
        };
        foreach (var widget in Widgets) widget.RefreshInk();
        OnPropertyChanged(nameof(BackgroundImage));
    }

    public void SetWeatherText(string? weather) =>
        Widgets.FirstOrDefault(w => w.Kind == WidgetKind.Weather)?.UpdateText(
            string.IsNullOrWhiteSpace(weather) ? "Погода недоступна" : weather);

    private void Tick(object? sender, EventArgs e)
    {
        if (_disposed || !_timer.IsEnabled) return;
        _clockTicks++;
        UpdateTime();
        _timer.Interval = ClockReading.NextDelay(DateTimeOffset.UtcNow);
    }

    internal ClockReading ReadClock()
    {
        var clock = Widgets.FirstOrDefault(w => w.IsClock);
        var local = _lastSample.LocalDateTime;
        var seconds = _settings.ShowSeconds || (IsThumbnail && _showcase);
        var valid = clock != null && clock.Instant == local && clock.WithSeconds == seconds &&
            clock.DisplayText == DisplayOptions.FormatTime(local, _settings.TimeFormat, seconds);
        return new(_clockId, _clockTicks, _lastSample, DateTimeOffset.UtcNow, clock?.DisplayText ?? "",
            valid, clock?.Rendered == true, _timer.IsEnabled, seconds);
    }

    private bool _pulseActive;
    public bool PulseActive => _pulseActive;
    private void UpdateTime() => RefreshClock(DateTimeOffset.UtcNow);

    internal void RefreshClock(DateTimeOffset instant)
    {
        if (_disposed || _settings.StaticComposition) return;
        _lastSample = instant;
        SetProperty(ref _pulseActive, !IsThumbnail && !_settings.StaticComposition && !_settings.ReduceMotion &&
            Modules.PlaybackPulse.Active, nameof(PulseActive));
        var now = instant.LocalDateTime;
        var seconds = _settings.ShowSeconds || (IsThumbnail && _showcase);
        foreach (var item in Widgets)
        {
            if (item.Kind == WidgetKind.Clock)
            {
                item.UpdateClock(now, seconds, _settings.TimeFormat);
            }
            else if (item.Kind == WidgetKind.Countdown && item.Visible)
                item.UpdateText(NewYear.Countdown(instant, TimeZoneInfo.Local));
            else if (item.Kind == WidgetKind.Date)
                item.UpdateCalendar(now, _settings.DateFormat);
        }
    }

    private void SetColorStatus(string value) => ColorStatus = value;
    private void SetVideoStatus(string value) => VideoStatus = value;
    private void MonitorChanged(bool hidden) => RefreshPause();
    private void RefreshPause()
    {
        var paused = _previewHidden || _concealed || _monitor?.IsHidden == true;
        SetProperty(ref _paused, paused, nameof(IsSnowPaused));
        RefreshArtwork();
        if (_previewHidden || _concealed || _disposed || _settings.StaticComposition || IsThumbnail || _poster) _timer.Stop();
        else if (!_timer.IsEnabled)
        {
            UpdateTime();
            _timer.Interval = ClockReading.NextDelay(DateTimeOffset.UtcNow);
            _timer.Start();
        }
    }

    private void ReleaseMonitor()
    {
        if (_monitor == null) return;
        _monitor.Changed -= MonitorChanged;
        _monitor.Dispose();
        _monitor = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _playlist.Dispose();
        Plan = null;
        SetProperty(ref _paused, true, nameof(IsSnowPaused));
        _timer.Stop();
        _timer.Tick -= Tick;
        ReleaseMonitor();
        GestureEnded = null;
        Changed = null;
    }
}
