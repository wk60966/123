namespace NovogodniyRabochiyStol.Models;

public sealed class UserSettings
{
    public const int CurrentSchema = 4;
    public List<ScreenScene> Profiles { get; set; } = new();
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UseProfiles { get; set; }
    public SceneEffects Effects { get; set; } = new();
    public int SchemaVersion { get; set; } = CurrentSchema;
    public WorkspaceMode InterfaceMode { get; set; } = WorkspaceMode.Standard;
    public bool PhotoOnly { get; set; }
    public bool ReduceMotion { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UseTemplateForGlass { get; set; }
    public List<WidgetSpec> Widgets { get; set; } = new();
    [System.Text.Json.Serialization.JsonIgnore]
    public bool StaticComposition { get; internal set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DrawBackdrop { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string GlassSource { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public Conditions? Sky { get; set; }
    public UserSettings Copy()
    {
        static SceneEffects CloneEffects(SceneEffects settings)
        {
            var fx=settings.Movie==null?settings:settings with {Movie=settings.Movie.Clean()};
            return fx.Orbit is not { } map ? fx :
            fx with { Orbit = map with { Keys = [..map.Keys], Panels = [..map.Panels],
                Paths = map.Paths.Select(path => path.ToArray()).ToArray() } };
        }
        static List<WidgetSpec> Rows(List<WidgetSpec> list) => list.Select(w=>w with {InkOpacity=1}).ToList();
        var clone = (UserSettings)MemberwiseClone();
        clone.Widgets=Rows(Widgets);
        clone.Labels=Labels.Select(l=>l.Clone()).ToList();
        clone.Placements=Placements.Select(p=>new WidgetPlacement { Id=p.Id, X=p.X, Y=p.Y }).ToList();
        clone.Effects=CloneEffects(Effects);
        clone.Profiles=Profiles.Select(p=>p with {Rows=Rows(p.Rows),Effects=CloneEffects(p.Effects)}).ToList();
        clone.UseProfiles=clone.UseTemplateForGlass=clone.StaticComposition=clone.DrawBackdrop=false;
        clone.GlassSource="";
        return clone;
    }

    public const int MaxGreetingLength = 120;
    public const int MaxCityLength = 80;
    public const string DefaultCity = "Москва";
    public const string DefaultGreeting = "С Новым годом!";

    public string Template { get; set; } = TemplateCatalog.ClassicId;
    public bool Clock { get; set; } = true;
    public bool Date { get; set; } = true;
    public bool Snow { get; set; } = true;

    public int SnowIntensity { get; set; } = 2;

    public bool Weather { get; set; }
    public string City { get; set; } = DefaultCity;
    public string Greeting { get; set; } = DefaultGreeting;

    public string TimeFormat { get; set; } = DisplayOptions.Time24;

    public bool ShowSeconds { get; set; }

    public string DateFormat { get; set; } = DisplayOptions.DateLong;

    public int ClockFontSize { get; set; } = DisplayOptions.DefaultClockFontSize;

    public string TextColor { get; set; } = DisplayOptions.DefaultTextColor;

    public string CustomWallpaper { get; set; } = string.Empty;

    public bool ShowLabels { get; set; } = true;

    public List<WidgetPlacement> Placements { get; set; } = new();

    public List<LabelItem> Labels { get; set; } = new();


    public bool SoundEnabled { get; set; }

    public int SoundVolume { get; set; } = 60;

    public bool UiSounds { get; set; }

    public bool AmbientSound { get; set; }

    public bool NewYearChime { get; set; }

    public int SnowFps { get; set; } = 30;

    public int SnowWind { get; set; }

    public int SnowSize { get; set; } = 100;

    public bool PauseOnFullscreen { get; set; } = true;

    public string Accent { get; set; } = "";
    public string Theme { get; set; } = AppThemes.NightId;

    public bool AppSnow { get; set; }

    public bool AutoStart { get; set; }

    public bool MinimizeToTray { get; set; }

    public bool StartLayerOnLaunch { get; set; }

    public void Normalize()
    {
        if (!Enum.IsDefined(InterfaceMode)) InterfaceMode = WorkspaceMode.Standard;
        if (!TemplateCatalog.Exists(Template))
        {
            Template = TemplateCatalog.ClassicId;
        }

        Profiles = (Profiles ?? new()).OfType<ScreenScene>()
            .Where(p => p.Screen is { Length: > 0 and <= 100 } && p.Rows is { Count: <= 64 } &&
                p.Effects != null && TemplateCatalog.Exists(p.Template)).TakeLast(12)
            .Select(p=>p with {Effects=p.Effects.Normalize(),Rows=p.Rows.OfType<WidgetSpec>().Take(64).ToList()}).ToList();
        Widgets = (Widgets ?? new()).OfType<WidgetSpec>()
            .Where(w => !string.IsNullOrWhiteSpace(w.Id)).Take(64).ToList();
        SnowIntensity = Math.Clamp(SnowIntensity, 1, 3);

        var greeting = Greeting ?? string.Empty;
        Greeting = greeting.Length > MaxGreetingLength ? greeting[..MaxGreetingLength] : greeting;

        var city = (City ?? string.Empty).Trim();
        if (city.Length == 0)
        {
            city = DefaultCity;
        }

        City = city.Length > MaxCityLength ? city[..MaxCityLength] : city;

        if (!DisplayOptions.IsTimeFormat(TimeFormat))
        {
            TimeFormat = DisplayOptions.Time24;
        }

        if (!DisplayOptions.IsDateFormat(DateFormat))
        {
            DateFormat = DisplayOptions.DateLong;
        }

        if (!DisplayOptions.IsTextColor(TextColor))
        {
            TextColor = DisplayOptions.DefaultTextColor;
        }

        ClockFontSize = Math.Clamp(ClockFontSize, DisplayOptions.MinClockFontSize, DisplayOptions.MaxClockFontSize);

        SoundVolume = Math.Clamp(SoundVolume, 0, 100);
        Effects = (Effects ?? new()).Normalize();
        SnowFps = SnowFps is 15 or 30 or 60 or 144 ? SnowFps : 30;
        SnowWind = Math.Clamp(SnowWind, -100, 100);
        SnowSize = Math.Clamp(SnowSize, 50, 200);
        if (!WidgetSpec.IsColor(Accent)) Accent = "";
        if (!AppThemes.Exists(Theme))
        {
            Theme = AppThemes.CranberryId;
        }

        var wallpaper = (CustomWallpaper ?? string.Empty).Trim();
        CustomWallpaper = wallpaper.Length > 260 ? string.Empty : wallpaper;

        if (CustomWallpaper.Length == 0) PhotoOnly = false;

        Placements = (Placements ?? new List<WidgetPlacement>())
            .Where(placement => placement != null && WidgetLayout.IsKnown(placement.Id))
            .GroupBy(placement => placement.Id)
            .Select(group => group.Last())
            .ToList();
        foreach (var placement in Placements)
        {
            placement.Normalize();
        }

        Labels = (Labels ?? new List<LabelItem>())
            .Where(label => label != null)
            .Take(LabelItem.MaxCount)
            .ToList();
        foreach (var label in Labels)
        {
            label.Normalize();
        }
    }
}

public enum WorkspaceMode { Standard, Expanded, Compact }
