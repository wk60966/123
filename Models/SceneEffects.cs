namespace NovogodniyRabochiyStol.Models;

public enum TrailMode { Gold, Snow, Aurora }

public sealed record SceneEffects
{
    public global::Polaris.Atlas.Film? Movie {get;init;}
    public OrbitScore? Orbit { get; init; }
    public bool ContrastGuard { get; init; }
    public TrailMode TrailStyle { get; init; }
    public bool Rays { get; init; }
    public bool Reflections { get; init; }
    public bool Toys { get; init; }
    public bool Mist { get; init; }
    public bool Tree { get; init; }
    public bool Lens { get; init; }
    public bool Adaptive { get; init; }
    public bool Banks { get; init; }
    public bool Gusts { get; init; }
    public bool Thaw { get; init; }
    public bool ReactiveLights { get; init; }
    public bool Trail { get; init; }
    public bool Frost { get; init; }
    public bool FrostWeather { get; init; }
    public int FrostAmount { get; init; } = 42;
    public bool SunDial { get; init; }
    public int SunPosition { get; init; } = 50;
    public bool Cinema { get; init; }
    public bool WeatherSync { get; init; }
    public bool Daylight { get; init; }
    public bool LiveGlass { get; init; }
    public bool ColorEnabled { get; init; }
    public bool SoftwareColor { get; init; }
    public int Brightness { get; init; }
    public int Contrast { get; init; } = 100;
    public int Saturation { get; init; } = 100;
    public int Blur { get; init; }
    public bool Fade { get; init; }
    public int FadeMs { get; init; } = 650;
    public bool Garland { get; init; }
    public bool Aurora { get; init; }
    public int Glow { get; init; } = 75;
    public int Tempo { get; init; } = 100;
    public bool Parallax { get; init; }
    public int Depth { get; init; } = 12;
    public bool PauseOnBattery { get; init; }
    public bool Playlist { get; init; }
    public int PlaylistSeconds { get; init; } = 60;
    public bool Shortcuts { get; init; }
    public bool ChimeMeter { get; init; }
    public bool Video { get; init; }
    public string VideoPath { get; init; } = "";

    public SceneEffects Normalize() => this with
    {
        Movie = Movie?.Clean(), Orbit = Orbit?.Clean(),
        TrailStyle = Enum.IsDefined(TrailStyle) ? TrailStyle : TrailMode.Gold,
        FrostAmount = Math.Clamp(FrostAmount, 0, 100),
        SunPosition = Math.Clamp(SunPosition, 0, 100),
        PlaylistSeconds = Math.Clamp(PlaylistSeconds, 15, 600),
        Brightness = Math.Clamp(Brightness, -100, 100),
        Contrast = Math.Clamp(Contrast, 0, 200),
        Saturation = Math.Clamp(Saturation, 0, 200),
        Blur = Math.Clamp(Blur, 0, 24),
        FadeMs = Math.Clamp(FadeMs, 100, 2500),
        Glow = Math.Clamp(Glow, 0, 100),
        Tempo = Math.Clamp(Tempo, 20, 200),
        Depth = Math.Clamp(Depth, 1, 36),
        VideoPath = IsVideoPath(VideoPath) ? VideoPath : "",
        Video = Video && IsVideoPath(VideoPath)
    };

    public static bool IsVideoPath(string? path) =>
        path is { Length: > 6 and <= 260 } && char.IsAsciiLetter(path[0]) &&
        path[1] == ':' && path[2] == '\\' && !path.AsSpan(3).Contains(':') &&
        path.IndexOfAny(System.IO.Path.GetInvalidPathChars()) < 0 &&
        (path.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
         path.EndsWith(".wmv", StringComparison.OrdinalIgnoreCase));
}
