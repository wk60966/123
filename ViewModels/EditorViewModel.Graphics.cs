using System.IO;
using System.Windows.Input;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    public void ApplyQuality(string mode)
    {
        if (Preview.Gesturing || _loading || _disposed) return;
        var (fps,adaptive,maxBlur) = mode switch
        {
            "Экономичный" => (30,true,0),
            "Сбалансированный" => (60,true,10),
            "Максимальный" => (144,false,24),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        Preview.BeginGesture();
        try
        {
            Advanced.SnowFps = fps;
            UpdateEffects(_draft.Effects with { Adaptive = adaptive, Blur = Math.Min(Blur,maxBlur) });
        }
        finally { Preview.EndGesture(); }
    }

    public ICommand ChooseVideoCommand { get; }
    public ICommand ClearVideoCommand { get; }
    public ICommand ResetEffectsCommand { get; }
    public ICommand EveningCommand { get; }
    public bool HasVideo => _draft.Effects.VideoPath.Length > 0;
    public string VideoName => HasVideo ? Path.GetFileName(_draft.Effects.VideoPath) : "MP4 или WMV";
    private ICommand? _sun;
    public ICommand SunCommand => _sun ??= new Helpers.RelayCommand(p =>
    {
        if (int.TryParse(p as string, out var value)) SunPosition = value;
    });
    public string FrostStatus => FrostWeather && _draft.Weather && _draft.Sky?.Temperature is double t
        ? $"По погоде · {t:0.#} °C · {Rendering.Lighting.Frost(_draft.Effects, t):P0}"
        : FrostWeather ? "Нет температуры · ручной режим" : "Ручной режим";
    public string[] TrailChoices { get; } = ["Золотые искры","Снежные звёзды","Северное сияние"];
    public int TrailIndex
    {
        get => (int)_draft.Effects.TrailStyle;
        set { if (value is >= 0 and <= 2) UpdateEffects(_draft.Effects with { TrailStyle = (TrailMode)value },nameof(TrailIndex)); }
    }
    public bool ContrastGuard
    {
        get => _draft.Effects.ContrastGuard;
        set => UpdateEffects(_draft.Effects with { ContrastGuard = value }, nameof(ContrastGuard));
    }
    public bool Reflections
    {
        get => _draft.Effects.Reflections;
        set => UpdateEffects(_draft.Effects with { Reflections=value },nameof(Reflections));
    }
    public bool Toys
    {
        get => _draft.Effects.Toys;
        set => UpdateEffects(_draft.Effects with { Toys=value },nameof(Toys));
    }
    public bool Mist
    {
        get => _draft.Effects.Mist;
        set => UpdateEffects(_draft.Effects with { Mist=value },nameof(Mist));
    }
    public bool Tree
    {
        get => _draft.Effects.Tree;
        set => UpdateEffects(_draft.Effects with { Tree = value }, nameof(Tree));
    }
    public bool Rays
    {
        get => _draft.Effects.Rays;
        set => UpdateEffects(_draft.Effects with { Rays = value }, nameof(Rays));
    }
    public bool Lens
    {
        get => _draft.Effects.Lens;
        set => UpdateEffects(_draft.Effects with { Lens = value }, nameof(Lens));
    }
    public bool Adaptive
    {
        get => _draft.Effects.Adaptive;
        set => UpdateEffects(_draft.Effects with { Adaptive = value }, nameof(Adaptive));
    }
    public bool Banks
    {
        get => _draft.Effects.Banks;
        set => UpdateEffects(_draft.Effects with { Banks = value }, nameof(Banks));
    }
    public bool Gusts
    {
        get => _draft.Effects.Gusts;
        set => UpdateEffects(_draft.Effects with { Gusts = value }, nameof(Gusts));
    }
    public bool Thaw
    {
        get => _draft.Effects.Thaw;
        set => UpdateEffects(_draft.Effects with { Thaw = value }, nameof(Thaw));
    }
    public bool ReactiveLights
    {
        get => _draft.Effects.ReactiveLights;
        set => UpdateEffects(_draft.Effects with { ReactiveLights = value }, nameof(ReactiveLights));
    }
    public bool Trail
    {
        get => _draft.Effects.Trail;
        set => UpdateEffects(_draft.Effects with { Trail = value }, nameof(Trail));
    }
    public bool Frost
    {
        get => _draft.Effects.Frost;
        set => UpdateEffects(_draft.Effects with { Frost = value }, nameof(Frost));
    }
    public bool FrostWeather
    {
        get => _draft.Effects.FrostWeather;
        set => UpdateEffects(_draft.Effects with { FrostWeather = value }, nameof(FrostWeather));
    }
    public int FrostAmount
    {
        get => _draft.Effects.FrostAmount;
        set => UpdateEffects(_draft.Effects with { FrostAmount = value }, nameof(FrostAmount));
    }
    public bool SunDial
    {
        get => _draft.Effects.SunDial;
        set => UpdateEffects(_draft.Effects with { SunDial = value }, nameof(SunDial));
    }
    public int SunPosition
    {
        get => _draft.Effects.SunPosition;
        set => UpdateEffects(_draft.Effects with { SunPosition = value }, nameof(SunPosition));
    }
    public bool Cinema
    {
        get => _draft.Effects.Cinema;
        set => UpdateEffects(_draft.Effects with { Cinema = value }, nameof(Cinema));
    }
    public bool WeatherSync
    {
        get => _draft.Effects.WeatherSync;
        set => UpdateEffects(_draft.Effects with { WeatherSync = value }, nameof(WeatherSync));
    }
    public bool Daylight
    {
        get => _draft.Effects.Daylight;
        set => UpdateEffects(_draft.Effects with { Daylight = value }, nameof(Daylight));
    }
    public bool LiveGlass
    {
        get => _draft.Effects.LiveGlass;
        set => UpdateEffects(_draft.Effects with { LiveGlass = value }, nameof(LiveGlass));
    }
    public bool ColorEnabled
    {
        get => _draft.Effects.ColorEnabled;
        set => UpdateEffects(_draft.Effects with { ColorEnabled = value }, nameof(ColorEnabled));
    }
    public bool SoftwareColor
    {
        get => _draft.Effects.SoftwareColor;
        set => UpdateEffects(_draft.Effects with { SoftwareColor = value }, nameof(SoftwareColor));
    }
    public int Brightness
    {
        get => _draft.Effects.Brightness;
        set => UpdateEffects(_draft.Effects with { Brightness = value }, nameof(Brightness));
    }
    public int Contrast
    {
        get => _draft.Effects.Contrast;
        set => UpdateEffects(_draft.Effects with { Contrast = value }, nameof(Contrast));
    }
    public int Saturation
    {
        get => _draft.Effects.Saturation;
        set => UpdateEffects(_draft.Effects with { Saturation = value }, nameof(Saturation));
    }
    public int Blur
    {
        get => _draft.Effects.Blur;
        set => UpdateEffects(_draft.Effects with { Blur = value }, nameof(Blur));
    }
    public bool Fade
    {
        get => _draft.Effects.Fade;
        set => UpdateEffects(_draft.Effects with { Fade = value }, nameof(Fade));
    }
    public int FadeMs
    {
        get => _draft.Effects.FadeMs;
        set => UpdateEffects(_draft.Effects with { FadeMs = value }, nameof(FadeMs));
    }
    public bool Garland
    {
        get => _draft.Effects.Garland;
        set => UpdateEffects(_draft.Effects with { Garland = value }, nameof(Garland));
    }
    public bool Aurora
    {
        get => _draft.Effects.Aurora;
        set => UpdateEffects(_draft.Effects with { Aurora = value }, nameof(Aurora));
    }
    public int Glow
    {
        get => _draft.Effects.Glow;
        set => UpdateEffects(_draft.Effects with { Glow = value }, nameof(Glow));
    }
    public int Tempo
    {
        get => _draft.Effects.Tempo;
        set => UpdateEffects(_draft.Effects with { Tempo = value }, nameof(Tempo));
    }
    public bool Parallax
    {
        get => _draft.Effects.Parallax;
        set => UpdateEffects(_draft.Effects with { Parallax = value }, nameof(Parallax));
    }
    public int Depth
    {
        get => _draft.Effects.Depth;
        set => UpdateEffects(_draft.Effects with { Depth = value }, nameof(Depth));
    }
    public bool PauseOnBattery
    {
        get => _draft.Effects.PauseOnBattery;
        set => UpdateEffects(_draft.Effects with { PauseOnBattery = value }, nameof(PauseOnBattery));
    }
    public bool Playlist
    {
        get => _draft.Effects.Playlist;
        set => UpdateEffects(_draft.Effects with { Playlist = value }, nameof(Playlist));
    }
    public int PlaylistSeconds
    {
        get => _draft.Effects.PlaylistSeconds;
        set => UpdateEffects(_draft.Effects with { PlaylistSeconds = value }, nameof(PlaylistSeconds));
    }
    public bool Shortcuts
    {
        get => _draft.Effects.Shortcuts;
        set => UpdateEffects(_draft.Effects with { Shortcuts = value }, nameof(Shortcuts));
    }
    public bool ChimeMeter
    {
        get => _draft.Effects.ChimeMeter;
        set => UpdateEffects(_draft.Effects with { ChimeMeter = value }, nameof(ChimeMeter));
    }
    public bool Video
    {
        get => _draft.Effects.Video;
        set => UpdateEffects(_draft.Effects with { Video = value }, nameof(Video));
    }

    private void UpdateEffects(SceneEffects options, string property = "")
    {
        var safe = options.Normalize();
        if (safe == _draft.Effects) return;
        _draft.Effects = safe;
        Change(property);
        OnPropertyChanged(nameof(FrostStatus));
    }

    private void ChooseVideo()
    {
        var file = _dialogs.PickVideoFile();
        if (file == null) return;
        if (!SceneEffects.IsVideoPath(file))
        {
            _dialogs.ShowWarning("Выберите локальный файл MP4 или WMV с путём до 260 символов.");
            return;
        }
        UpdateEffects(_draft.Effects with { VideoPath = file, Video = false });
    }

    private void Evening()
    {
        UpdateEffects(_draft.Effects with
        {
            ColorEnabled = true, Brightness = -4, Contrast = 108, Saturation = 112, Blur = 1,
            Garland = true, Aurora = false, Glow = 85, Tempo = 85, Parallax = true,
            Depth = 10, Fade = true, FadeMs = 800
        });
    }
}
