using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class AdvancedPreferences : ObservableObject
{
    private bool _soundEnabled;
    private bool _reduceMotion;
    public bool ReduceMotion
    {
        get => _reduceMotion;
        set => SetProperty(ref _reduceMotion, value);
    }
    private double _soundVolume = 60;
    private bool _uiSounds;
    private bool _ambientSound;
    private bool _newYearChime;
    private int _snowFps = 30;
    private double _snowWind;
    private double _snowSize = 100;
    private bool _pauseOnFullscreen = true;
    private string _theme = AppThemes.NightId;
    private bool _appSnow;
    private bool _autoStart;
    private bool _minimizeToTray;
    private bool _startLayerOnLaunch;

    public bool SoundEnabled
    {
        get => _soundEnabled;
        set => SetProperty(ref _soundEnabled, value);
    }

    public double SoundVolume
    {
        get => _soundVolume;
        set
        {
            if (SetProperty(ref _soundVolume, Math.Round(Math.Clamp(value, 0, 100))))
            {
                OnPropertyChanged(nameof(SoundVolumeText));
            }
        }
    }

    public string SoundVolumeText => (int)_soundVolume + " %";

    public bool UiSounds
    {
        get => _uiSounds;
        set => SetProperty(ref _uiSounds, value);
    }

    public bool AmbientSound
    {
        get => _ambientSound;
        set => SetProperty(ref _ambientSound, value);
    }

    public bool NewYearChime
    {
        get => _newYearChime;
        set => SetProperty(ref _newYearChime, value);
    }

    public int SnowFps
    {
        get => _snowFps;
        set => SetProperty(ref _snowFps, value);
    }

    public double SnowWind
    {
        get => _snowWind;
        set
        {
            if (SetProperty(ref _snowWind, Math.Round(Math.Clamp(value, -100, 100))))
            {
                OnPropertyChanged(nameof(SnowWindText));
            }
        }
    }

    public string SnowWindText
    {
        get
        {
            var wind = (int)_snowWind;
            if (wind == 0)
            {
                return "Нет ветра";
            }

            return wind < 0 ? "Влево, " + Math.Abs(wind) + " %" : "Вправо, " + wind + " %";
        }
    }

    public double SnowSize
    {
        get => _snowSize;
        set
        {
            if (SetProperty(ref _snowSize, Math.Round(Math.Clamp(value, 50, 200))))
            {
                OnPropertyChanged(nameof(SnowSizeText));
            }
        }
    }

    public string SnowSizeText => (int)_snowSize + " %";

    public bool PauseOnFullscreen
    {
        get => _pauseOnFullscreen;
        set => SetProperty(ref _pauseOnFullscreen, value);
    }

    private string _accent = "";
    public string Accent
    {
        get => _accent;
        set => SetProperty(ref _accent, WidgetSpec.IsColor(value) ? value.ToUpperInvariant() : "");
    }

    public string Theme
    {
        get => _theme;
        set { if (value != null) SetProperty(ref _theme, AppThemes.Exists(value) ? value : AppThemes.CranberryId); }
    }

    public bool AppSnow
    {
        get => _appSnow;
        set => SetProperty(ref _appSnow, value);
    }

    public bool AutoStart
    {
        get => _autoStart;
        set => SetProperty(ref _autoStart, value);
    }

    public bool MinimizeToTray
    {
        get => _minimizeToTray;
        set => SetProperty(ref _minimizeToTray, value);
    }

    public bool StartLayerOnLaunch
    {
        get => _startLayerOnLaunch;
        set => SetProperty(ref _startLayerOnLaunch, value);
    }

    public void ReadFrom(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ReduceMotion = settings.ReduceMotion;
        SoundEnabled = settings.SoundEnabled;
        SoundVolume = settings.SoundVolume;
        UiSounds = settings.UiSounds;
        AmbientSound = settings.AmbientSound;
        NewYearChime = settings.NewYearChime;
        SnowFps = settings.SnowFps;
        SnowWind = settings.SnowWind;
        SnowSize = settings.SnowSize;
        PauseOnFullscreen = settings.PauseOnFullscreen;
        Accent = settings.Accent;
        Theme = settings.Theme;
        AppSnow = settings.AppSnow;
        AutoStart = settings.AutoStart;
        MinimizeToTray = settings.MinimizeToTray;
        StartLayerOnLaunch = settings.StartLayerOnLaunch;
    }

    public void WriteTo(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        settings.ReduceMotion = ReduceMotion;
        settings.SoundEnabled = SoundEnabled;
        settings.SoundVolume = (int)SoundVolume;
        settings.UiSounds = UiSounds;
        settings.AmbientSound = AmbientSound;
        settings.NewYearChime = NewYearChime;
        settings.SnowFps = SnowFps;
        settings.SnowWind = (int)SnowWind;
        settings.SnowSize = (int)SnowSize;
        settings.PauseOnFullscreen = PauseOnFullscreen;
        settings.Accent = Accent;
        settings.Theme = Theme;
        settings.AppSnow = AppSnow;
        settings.AutoStart = AutoStart;
        settings.MinimizeToTray = MinimizeToTray;
        settings.StartLayerOnLaunch = StartLayerOnLaunch;
    }
}
