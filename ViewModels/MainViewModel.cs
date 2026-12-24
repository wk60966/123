using System.IO;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IDialogService _dialogs;
    private readonly ISoundService _sound;
    private readonly IThemeService _theme;
    private readonly ITrayService _tray;
    private readonly IAutoStartService _autoStart;
    private readonly NavigationItem _editorItem;
    private bool _initialized;
    private bool _revertingAutoStart;
    private NavigationItem _selectedNavigationItem;

    public MainViewModel(
        ISettingsService settingsService,
        EditorViewModel editor,
        DesktopViewModel desktop,
        TemplatesViewModel templates,
        SettingsViewModel preferences,
        IDialogService dialogs,
        ISoundService sound,
        IThemeService theme,
        ITrayService tray,
        IAutoStartService autoStart)
    {
        _tray = tray ?? throw new ArgumentNullException(nameof(tray));
        _autoStart = autoStart ?? throw new ArgumentNullException(nameof(autoStart));
        _sound = sound ?? throw new ArgumentNullException(nameof(sound));
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

        Demo = new CelebrationSession(sound);
        Editor = editor;
        Desktop = desktop;
        Settings = preferences;
        Templates = templates;
        ModeCommand = new CommunityToolkit.Mvvm.Input.RelayCommand<string>(SwitchMode);
        Templates.OpenEditor += OpenEditor;
        Editor.PropertyChanged += EditorChanged;
        Editor.Advanced.PropertyChanged += OnAdvancedChanged;
        Desktop.PropertyChanged += OnDesktopChanged;
        _tray.ToggleLayerRequested += OnTrayToggleLayer;
        _tray.RestoreBackgroundRequested += OnTrayRestoreBackground;

        var templatesItem = new NavigationItem("\uE8B9", "Шаблоны", Templates);
        _editorItem = new NavigationItem("\uE70F", "Редактор", Editor);
        var desktopItem = new NavigationItem("\uE7F4", "Рабочий стол", Desktop);
        var settingsItem = new NavigationItem("\uE713", "Настройки", Settings);

        NavigationItems = new[] { templatesItem, _editorItem, desktopItem, settingsItem };
        _selectedNavigationItem = templatesItem;
    }

    internal string? ReportDirectory { get; set; }
    internal PerformanceSession Performance { get; } = new();
    public CelebrationSession Demo { get; }
    public System.Windows.Input.ICommand ModeCommand { get; }
    public bool IsCompact => Editor.Layout == WorkspaceMode.Compact;
    public bool IsExpanded => Editor.Layout == WorkspaceMode.Expanded;
    public bool IsStandard => Editor.Layout == WorkspaceMode.Standard;
    public bool ShowSidebarSnow => Editor.Advanced.AppSnow && !Editor.Advanced.ReduceMotion;
    public event Action? LayoutChanged;

    private void OpenEditor() => SelectedNavigationItem = _editorItem;

    private void SwitchMode(string? mode)
    {
        if (!Desktop.CanEdit || !Enum.TryParse<WorkspaceMode>(mode, out var value) ||
            !Enum.IsDefined(value) || Editor.Layout == value) return;
        Demo.Stop();
        if (value == WorkspaceMode.Expanded || IsCompact) OpenEditor();
        Editor.Layout = value;
    }

    private void EditorChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorViewModel.InPreview))
        {
            Demo.Stop();
            Desktop.Notify();
        }
        if (e.PropertyName != nameof(EditorViewModel.Layout) && !string.IsNullOrEmpty(e.PropertyName)) return;
        OnPropertyChanged(nameof(IsCompact));
        OnPropertyChanged(nameof(IsExpanded));
        OnPropertyChanged(nameof(IsStandard));
        LayoutChanged?.Invoke();
        UpdatePreviewActivity();
    }

    public void UpdatePreviewActivity(bool visible = true)
    {
        bool editing = visible && (IsCompact || SelectedNavigationItem == _editorItem);
        if (!editing) Demo.Stop();
        Editor.Preview.SetPreviewActive(editing);
    }

    public EditorViewModel Editor { get; }

    public DesktopViewModel Desktop { get; }

    public SettingsViewModel Settings { get; }

    public TemplatesViewModel Templates { get; }

    public IReadOnlyList<NavigationItem> NavigationItems { get; }

    public NavigationItem SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (value != null && SetProperty(ref _selectedNavigationItem, value))
            {
                OnPropertyChanged(nameof(CurrentPage));
                UpdatePreviewActivity();
            }
        }
    }

    public ObservableObject CurrentPage => _selectedNavigationItem.Page;

    public void Initialize(bool safeMode = false, bool offline = false, bool rehearsal = false)
    {
        var result = _settingsService.Load();
        var settings = result.Settings;
        var autoSave = true;

        if (result.HasError)
        {
            autoSave = false;

            if (result.BackupSettings != null
                && _dialogs.Confirm(
                    "Файл настроек повреждён или недоступен:\n" + result.ErrorMessage +
                    "\n\nВосстановить настройки из указанной копии?",
                    "Восстановление настроек"))
            {
                settings = result.BackupSettings;
                autoSave = TrySave(settings);
            }
            else if (_dialogs.Confirm(
                         "Файл настроек повреждён или недоступен:\n" + result.ErrorMessage +
                         "\n\nСоздать настройки заново? Повреждённый файл будет сохранён под другим именем.",
                         "Настройки"))
            {
                autoSave = TrySave(settings);
            }
        }

        if (safeMode)
        {
            settings.ReduceMotion = true;
            settings.InterfaceMode = WorkspaceMode.Standard;
            settings.AppSnow = settings.StartLayerOnLaunch = settings.MinimizeToTray = false;
            settings.Effects = new();
            settings.SoundEnabled = false;
            autoSave = false;
        }
        settings.AutoStart = _autoStart.IsEnabled();
        if (safeMode || offline || rehearsal) Editor.OfflineWeather = true;
        Editor.LoadFrom(settings);
        Editor.AutoSaveEnabled = autoSave && !rehearsal;
        ApplyAppearanceAndSound();

        UpdateTrayState();
        _initialized = true;

        if (Editor.LoadNotice.Length > 0)
        {
            _dialogs.ShowWarning(Editor.LoadNotice);
        }

        if (!rehearsal && Editor.Advanced.StartLayerOnLaunch && !result.HasError)
        {
            Desktop.StartLayerOnLaunch();
        }

        _ = Editor.RefreshWeatherIfEnabledAsync();
    }

    private void OnAdvancedChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(AdvancedPreferences.MinimizeToTray):
                if (_initialized)
                {
                    if (Editor.Advanced.MinimizeToTray) _tray.Initialize();
                    else _tray.Disable();
                }
                break;
            case nameof(AdvancedPreferences.ReduceMotion):
            case nameof(AdvancedPreferences.AppSnow):
                OnPropertyChanged(nameof(ShowSidebarSnow));
                _theme.SetMotion(!Editor.Advanced.ReduceMotion);
                break;
            case nameof(AdvancedPreferences.Accent):
            case nameof(AdvancedPreferences.Theme):
                _theme.Apply(Editor.Advanced.Theme,Editor.Advanced.Accent);
                break;
            case nameof(AdvancedPreferences.SoundEnabled):
            case nameof(AdvancedPreferences.SoundVolume):
            case nameof(AdvancedPreferences.UiSounds):
            case nameof(AdvancedPreferences.AmbientSound):
            case nameof(AdvancedPreferences.NewYearChime):
                ConfigureSound();
                break;
            case nameof(AdvancedPreferences.AutoStart):
                if (_initialized && !_revertingAutoStart)
                {
                    ApplyAutoStart(Editor.Advanced.AutoStart);
                }

                break;
        }
    }

    private void OnDesktopChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DesktopViewModel.CanEdit) && !Desktop.CanEdit) Demo.Stop();
        if (e.PropertyName is nameof(DesktopViewModel.IsLayerRunning) or nameof(DesktopViewModel.HasBackup))
        {
            UpdateTrayState();
        }
    }

    private void OnTrayToggleLayer(object? sender, EventArgs e) => Desktop.ToggleLayerQuiet();

    private void OnTrayRestoreBackground(object? sender, EventArgs e)
    {
        if (Desktop.RestoreCommand.CanExecute(null))
        {
            Desktop.RestoreCommand.Execute(null);
        }
    }

    private void UpdateTrayState() => _tray.UpdateState(Desktop.IsLayerRunning, Desktop.HasBackup);

    private void ApplyAppearanceAndSound()
    {
        _theme.SetMotion(!Editor.Advanced.ReduceMotion);
        _theme.Apply(Editor.Advanced.Theme,Editor.Advanced.Accent);
        ConfigureSound();
    }

    private void ConfigureSound()
    {
        var prefs = Editor.Advanced;
        _sound.Configure(prefs.SoundEnabled, (int)prefs.SoundVolume, prefs.UiSounds, prefs.AmbientSound, prefs.NewYearChime);
    }

    private void ApplyAutoStart(bool enabled)
    {
        var error = "";
        var consent = _dialogs.Confirm(enabled ? "Добавить приложение в автозагрузку текущего пользователя Windows?" :
            "Убрать приложение из автозагрузки текущего пользователя Windows?", "Автозагрузка");
        if (consent && _autoStart.SetEnabled(enabled, out error))
        {
            return;
        }

        _revertingAutoStart = true;
        try
        {
            Editor.Advanced.AutoStart = !enabled;
        }
        finally
        {
            _revertingAutoStart = false;
        }

        if (consent) _dialogs.ShowWarning(error);
    }

    private bool TrySave(UserSettings settings)
    {
        try
        {
            _settingsService.Save(settings);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError("Не удалось записать файл настроек: " + ex.Message);
            return false;
        }
    }

    public void Dispose()
    {
        Performance.Dispose();
        Demo.Dispose();
        Templates.OpenEditor -= OpenEditor;
        Editor.PropertyChanged -= EditorChanged;
        Editor.Advanced.PropertyChanged -= OnAdvancedChanged;
        Desktop.PropertyChanged -= OnDesktopChanged;
        _tray.ToggleLayerRequested -= OnTrayToggleLayer;
        _tray.RestoreBackgroundRequested -= OnTrayRestoreBackground;
        Editor.FlushPendingSave();
        LayoutChanged = null;
    }
}
