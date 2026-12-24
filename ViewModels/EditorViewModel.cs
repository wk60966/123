using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel : ObservableObject, IProjectSession, IDisposable
{
    private readonly ISettingsService _store;
    private readonly IWeatherService _weather;
    private readonly IWallpaperService _wallpapers;
    private readonly IDialogService _dialogs;
    private readonly DispatcherTimer _save = new(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly DispatcherTimer _poll = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(30) };
    private WorkspaceMode _layout;
    private UserSettings _draft = new();
    private sealed record Checkpoint(UserSettings Settings, string Weather, string Status, string? Selection);
    private Checkpoint? _checkpoint;
    private bool _loading, _dirty, _disposed;
    private string _weatherText = "", _weatherStatus = "", _saveStatus = "";

    public EditorViewModel(ISettingsService store, IWeatherService weather, IWallpaperService wallpapers, IDialogService dialogs)
    {
        _store = store;
        _weather = weather;
        _wallpapers = wallpapers;
        _dialogs = dialogs;
        Advanced.PropertyChanged += AdvancedChanged;
        Preview.Changed += WidgetChanged;
        _save.Tick += AutoSave;
        _typing.Tick += CitySettled;
        _poll.Tick += Poll;
        _poll.Start();
        ChooseVideoCommand = new RelayCommand(ChooseVideo);
        ClearVideoCommand = new RelayCommand(() =>
            UpdateEffects(_draft.Effects with { Video = false, VideoPath = "" }));
        ResetEffectsCommand = new RelayCommand(() => UpdateEffects(new SceneEffects()));
        EveningCommand = new RelayCommand(Evening);
        ResetSnowCommand = new RelayCommand(() =>
        {
            Advanced.SnowSize = 100;
            Advanced.SnowWind = 0;
            Advanced.SnowFps = 30;
            Advanced.PauseOnFullscreen = true;
            SelectedIntensityIndex = 1;
        });
        SaveCommand = new RelayCommand(() => Save(true), () => !InPreview);
        RefreshWeatherCommand = new AsyncRelayCommand(RefreshWeatherAsync);
        AddLabelCommand = new RelayCommand(AddLabel,
            () => Preview.Widgets.Count(w => w.IsLabel) < LabelItem.MaxCount);
        RemoveCommand = new RelayCommand(Remove, () => Preview.Selected is { Locked: false });
        ResetLayoutCommand = new RelayCommand(ResetLayout);
        ChooseWallpaperCommand = new RelayCommand(() => ImportWallpaper());
        ClearWallpaperCommand = new RelayCommand(() => Wallpaper(""), () => HasCustomWallpaper);
        Preview.Apply(_draft, "");
        InitStudio();
    }

    public WorkspaceMode Layout
    {
        get => _layout;
        set
        {
            if (!SetProperty(ref _layout, value)) return;
            OnPropertyChanged(nameof(IsExpanded));
            OnPropertyChanged(nameof(ProSide));
            OnPropertyChanged(nameof(ProInline));
            Modified();
        }
    }
    public ICommand ResetSnowCommand { get; }
    public IReadOnlyList<int> FrameRates { get; } = new[] { 15, 30, 60, 144 };
    public string RenderingTier => "WPF · уровень " + (System.Windows.Media.RenderCapability.Tier >> 16);
    private bool _wide;
    public bool Wide
    {
        get => _wide;
        set
        {
            if (!SetProperty(ref _wide, value)) return;
            OnPropertyChanged(nameof(ProSide));
            OnPropertyChanged(nameof(ProInline));
        }
    }
    public bool ProSide => IsExpanded && Wide;
    public bool ProInline => IsExpanded && !Wide;
    public bool IsExpanded => Layout == WorkspaceMode.Expanded;
    public bool PhotoOnly
    {
        get => _draft.PhotoOnly;
        set
        {
            if (!HasCustomWallpaper || value == PhotoOnly) return;
            _draft.PhotoOnly = value;
            Preview.Configure(_draft);
            foreach (var item in Preview.Widgets) item.UpdateBackdrop();
            Modified();
            OnPropertyChanged();
        }
    }
    public SceneViewModel Preview { get; } = new(true);
    public AdvancedPreferences Advanced { get; } = new();
    public event Action? SceneChanged;
    public event Action<string, string>? ForecastChanged;
    public bool AutoSaveEnabled { get; set; }
    public bool InPreview => _checkpoint != null;
    public string LoadNotice { get; private set; } = "";
    public string WeatherText { get => _weatherText; private set => SetProperty(ref _weatherText, value); }
    public string WeatherStatus { get => _weatherStatus; private set => SetProperty(ref _weatherStatus, value); }
    public string SaveStatus { get => _saveStatus; private set => SetProperty(ref _saveStatus, value); }
    public IReadOnlyList<TemplateInfo> Templates => TemplateCatalog.All;
    public IReadOnlyList<string> IntensityOptions { get; } = new[] { "Лёгкий снег", "Умеренный снег", "Снегопад" };
    public IReadOnlyList<ChoiceOption> TimeFormats => DisplayOptions.TimeFormats;
    public IReadOnlyList<ChoiceOption> DateFormats => DisplayOptions.DateFormats;
    public bool HasCustomWallpaper => _draft.CustomWallpaper.Length > 0;
    public string WallpaperName => HasCustomWallpaper ? Path.GetFileName(_draft.CustomWallpaper) : "Фон шаблона";
    public ICommand SaveCommand { get; }
    public ICommand RefreshWeatherCommand { get; }
    public ICommand AddLabelCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ResetLayoutCommand { get; }
    public ICommand ChooseWallpaperCommand { get; }
    public ICommand ClearWallpaperCommand { get; }

    public void OpenTemplate(TemplateInfo template)
    {
        if (HasCustomWallpaper) Wallpaper("");
        SelectedTemplate = template;
        Video = false;
        Preview.Widgets.Single(w => w.Kind == WidgetKind.Salad).Visible = true;
    }

    public TemplateInfo SelectedTemplate
    {
        get => TemplateCatalog.GetById(_draft.Template);
        set
        {
            if (value == null) return;
            if (value.Id == _draft.Template) return;
            if (HasCustomWallpaper) Wallpaper("");
            var previous = SelectedTemplate;
            _draft = CreateSettingsSnapshot();
            _draft.Template = value.Id;
            _draft.Widgets.RemoveAll(w => w.Kind == WidgetKind.Decoration);
            _draft.Placements.Clear();
            var positions = WidgetCatalog.Build(new UserSettings { Template = value.Id });
            foreach (var item in _draft.Widgets)
            {
                var seed = positions.FirstOrDefault(w => w.Id == item.Id);
                if (seed == null || item.Locked) continue;
                if (item.Kind == WidgetKind.Greeting && item.Color == previous.AccentColor) item.Color = value.AccentColor;
                if (item.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Weather or WidgetKind.Countdown)
                {
                    if (value.Id == "pearl" && item.Color == "#FFFFFF") item.Color = "#202E46";
                    if (previous.Id == "pearl" && item.Color == "#202E46") item.Color = "#FFFFFF";
                }
                item.X = seed.X;
                item.Y = seed.Y;
            }
            Preview.Apply(_draft, WeatherText);
            Modified();
            OnPropertyChanged();
        }
    }

    public bool ShowSnow
    {
        get => _draft.Snow;
        set { if (ShowSnow != value) { _draft.Snow = value; Change(); } }
    }
    public int SelectedIntensityIndex
    {
        get => _draft.SnowIntensity - 1;
        set { if (value is >= 0 and <= 2 && value != SelectedIntensityIndex) { _draft.SnowIntensity = value + 1; Change(); } }
    }
    public string TimeFormat
    {
        get => _draft.TimeFormat;
        set { if (DisplayOptions.IsTimeFormat(value) && value != TimeFormat) { _draft.TimeFormat = value; Change(); } }
    }
    public bool ShowSeconds
    {
        get => _draft.ShowSeconds;
        set { if (value != ShowSeconds) { _draft.ShowSeconds = value; Change(); } }
    }
    public string DateFormat
    {
        get => _draft.DateFormat;
        set { if (DisplayOptions.IsDateFormat(value) && value != DateFormat) { _draft.DateFormat = value; Change(); } }
    }
    public string City
    {
        get => _draft.City;
        set
        {
            if (value == City) return;
            CancelWeather();
            _draft.Sky = null;
            _draft.City = value ?? "";
            WeatherText = "";
            WeatherStatus = City.Trim().Length == 0 ? "Укажите населённый пункт." :
                _draft.Weather ? "Ожидаем окончания ввода…" : "Включите слой «Погода» или нажмите «Обновить».";
            if (_draft.Weather && City.Trim().Length > 0) _typing.Start();
            Preview.SetWeatherText("");
            Change();
        }
    }

    private void Change([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        OnPropertyChanged(name);
        Preview.Configure(_draft);
        Modified();
    }

    public void LoadFrom(UserSettings settings)
    {
        if (InPreview) return;
        _layout = settings.InterfaceMode;
        Load(settings.Copy(), "", "");
        ResetHistory();
        Modified();
    }

    private void Load(UserSettings settings, string weather, string status)
    {
        CancelWeather();
        _loading = true;
        try
        {
            settings.Normalize();
            _draft = settings;
            LoadNotice = "";
            if (HasCustomWallpaper && MediaLoader.TryLoadImageFromFile(settings.CustomWallpaper, 64) == null)
            {
                LoadNotice = "Файл обоев недоступен. Используется фон шаблона.";
                _draft.CustomWallpaper = "";
                _draft.PhotoOnly = false;
            }
            Advanced.ReadFrom(settings);
            WeatherText = weather;
            WeatherStatus = status;
            Preview.Apply(_draft, WeatherText);
            OnPropertyChanged(string.Empty);
        }
        finally { _loading = false; }
    }

    public UserSettings CreateSettingsSnapshot()
    {
        var settings = _draft.Copy();
        settings.InterfaceMode = Layout;
        Advanced.WriteTo(settings);
        WidgetCatalog.Store(settings, Preview.Widgets.Select(w => w.Snapshot()));
        settings.Normalize();
        return settings;
    }

    public void BeginPreview()
    {
        if (InPreview) return;
        FlushPendingSave();
        _save.Stop();
        ResetHistory();
        _checkpoint = new(CreateSettingsSnapshot(), WeatherText, WeatherStatus, Preview.Selected?.Id);
        OnPropertyChanged(nameof(InPreview));
        SaveStatus = "Предпросмотр · автосохранение приостановлено";
    }

    public void Revert()
    {
        if (_checkpoint is not { } before) return;
        Load(before.Settings.Copy(), before.Weather, before.Status);
        Preview.Selected = Preview.Widgets.FirstOrDefault(w => w.Id == before.Selection);
        ResetHistory();
        _checkpoint = null;
        OnPropertyChanged(nameof(InPreview));
        SaveStatus = "Изменения предпросмотра отменены";
        if (Layout != before.Settings.InterfaceMode) _dirty = true;
        if (_dirty && AutoSaveEnabled) _save.Start();
        if (before.Status is "Загрузка…" or "Ожидаем окончания ввода…") _ = RefreshWeatherIfEnabledAsync();
    }

    public void Commit()
    {
        ResetHistory();
        _checkpoint = null;
        OnPropertyChanged(nameof(InPreview));
        if (AutoSaveEnabled) Save(false);
        else SaveStatus = "Изменения приняты в проект. Автосохранение отключено.";
    }

    private void AdvancedChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Advanced.ReduceMotion && Listening) _ = StopAudioAsync();
        if (_loading) return;
        Advanced.WriteTo(_draft);
        Preview.Configure(_draft);
        Modified();
    }

    public bool ImportWallpaper()
    {
        if (_dialogs.PickImageFile() is not { Length: > 0 } source) return false;
        var path = _wallpapers.Import(source, out var error);
        if (path == null) _dialogs.ShowError(error);
        else Wallpaper(path);
        return path != null;
    }

    private void Wallpaper(string path)
    {
        _draft.CustomWallpaper = path;
        _draft.PhotoOnly = false;
        foreach (var item in Preview.Widgets) item.UpdateBackdrop();
        OnPropertyChanged(nameof(PhotoOnly));
        OnPropertyChanged(nameof(HasCustomWallpaper));
        Change(nameof(WallpaperName));
    }

    private void Modified()
    {
        if (_loading || _disposed) return;
        Track();
        OnPropertyChanged(nameof(FrostStatus));
        SceneChanged?.Invoke();
        if (InPreview || !AutoSaveEnabled) return;
        _dirty = true;
        _save.Stop();
        _save.Start();
    }

    private void AutoSave(object? sender, EventArgs e) => FlushPendingSave();
    public void FlushPendingSave()
    {
        _save.Stop();
        if (!InPreview && AutoSaveEnabled && _dirty) Save(false);
    }

    private void Save(bool manual)
    {
        if (InPreview || _disposed) return;
        _save.Stop();
        try
        {
            _store.Save(CreateSettingsSnapshot());
            _dirty = false;
            AutoSaveEnabled = true;
            SaveStatus = "Проект сохранён в " + DateTime.Now.ToString("HH:mm:ss");
            if (manual) _dialogs.ShowInfo("Настройки сохранены в " + _store.SettingsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FutureSettingsException)
        {
            _dirty = true;
            SaveStatus = "Ошибка сохранения. " + ex.Message;
            Trace.TraceError(SaveStatus);
            if (manual) _dialogs.ShowError(SaveStatus);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        FlushPendingSave();
        _disposed = true;
        _ = StopAudioAsync();
        _poll.Stop();
        _typing.Tick -= CitySettled;
        _poll.Tick -= Poll;
        _save.Stop();
        _save.Tick -= AutoSave;
        Advanced.PropertyChanged -= AdvancedChanged;
        Preview.Changed -= WidgetChanged;
        CancelWeather();
        Preview.GestureEnded -= Track;
        Preview.Dispose();
        if (!InPreview && AutoSaveEnabled && !_dirty)
            _wallpapers.CleanupUnused(HasCustomWallpaper ? _draft.CustomWallpaper : null);
    }
}
