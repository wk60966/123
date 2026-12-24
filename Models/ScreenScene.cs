namespace NovogodniyRabochiyStol.Models;

public sealed record ScreenScene(string Screen, string Template, List<WidgetSpec> Rows, SceneEffects Effects,
    bool Snow, int Intensity, int Fps, int Wind, int FlakeSize, string TimeFormat, string DateFormat, bool Seconds)
{
    public string Photo {get;init;} = "";
    private static string LocalPhoto(string? value)
    {
        if(string.IsNullOrEmpty(value) || value.Length>500 || value.IndexOfAny(System.IO.Path.GetInvalidPathChars())>=0)return "";
        var file=System.IO.Path.GetFileName(value);
        if(!Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(file),"N",out _) ||
            System.IO.Path.GetExtension(file).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".bmp"))return "";
        var allowed=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NovogodniyRabochiyStol","Wallpapers",file);
        return string.Equals(value,allowed,StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(allowed)?allowed:"";
    }
    public static ScreenScene Capture(string screen, UserSettings source) => new(screen, source.Template,
        WidgetCatalog.Build(source), source.Effects with { Video = false, VideoPath = "", Playlist = false },
        source.Snow, source.SnowIntensity, source.SnowFps, source.SnowWind, source.SnowSize,
        source.TimeFormat, source.DateFormat, source.ShowSeconds) {Photo=LocalPhoto(source.CustomWallpaper)};

    public UserSettings Resolve(UserSettings common)
    {
        var scene = new UserSettings
        {
            Template = Template, CustomWallpaper=LocalPhoto(Photo), Snow = Snow, SnowIntensity = Intensity, SnowWind = Wind, SnowFps = Fps,
            SnowSize = FlakeSize, DrawBackdrop = true, TimeFormat = TimeFormat, DateFormat = DateFormat,
            ShowSeconds = Seconds, Effects = Effects with { Video = false, VideoPath = "", Playlist = false },
            City = common.City, Sky = common.Sky, PauseOnFullscreen = common.PauseOnFullscreen,
            ReduceMotion = common.ReduceMotion
        };
        WidgetCatalog.Store(scene, Rows.OfType<WidgetSpec>().Where(w => w.Id is { Length: > 0 and <= 100 } &&
            (w.Kind != WidgetKind.Label || w.Id.StartsWith("label:", StringComparison.Ordinal) && w.Id.Length > 6)).Take(64));
        scene.Normalize();
        if (!common.Weather)
        {
            scene.Weather = false;
            foreach (var w in scene.Widgets.Where(w => w.Id == WidgetLayout.Weather)) w.Visible = false;
        }
        return scene;
    }
}
