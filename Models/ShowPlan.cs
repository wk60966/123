namespace NovogodniyRabochiyStol.Models;

public sealed record ShowPlan(string First, string Second, int Seconds, string Author, string Greeting, bool Sound, bool Weather)
{
    public int LightsAt { get; init; } = 25;
    public int NightAt { get; init; } = 35;
    public int CutAt { get; init; } = 45;
    public int BellsDelay { get; init; } = 3;
    public int Flakes { get; init; } = 3;
    public bool Diamond { get; init; }
    public bool ValidTimeline => LightsAt is >= 19 and <= 29 && NightAt is >= 30 and <= 39 &&
        CutAt is >= 40 and <= 51 && BellsDelay is >= 0 and <= 8 && Flakes is >= 1 and <= 3;
    public double CueTime(int cue) => cue * Finale / 55;
    public double Finale => Math.Clamp(Seconds,60,120)-25;
    public int Chapter(double time)
    {
        if (time >= Finale+25) return 9;
        if (time >= Finale+20) return 8;
        if (time >= Finale+15) return 7;
        if (time >= Finale) return 6;
        if (time < CueTime(5)) return 0;
        if (time < CueTime(15)) return 1;
        if (time < CueTime(ValidTimeline ? LightsAt : 25)) return 2;
        if (time < CueTime(ValidTimeline ? NightAt : 35)) return 3;
        return time < CueTime(ValidTimeline ? CutAt : 45) ? 4 : 5;
    }

    public UserSettings Frame(int chapter, bool still)
    {
        var scene = new UserSettings
        {
            Template = TemplateCatalog.GetById(chapter >= 5 ? Second : First).Id,
            DrawBackdrop = true, PauseOnFullscreen = false, Snow = chapter >= 1, ShowSeconds = true,
            Weather = Weather && chapter >= 2, SnowIntensity = chapter >= 4 ? Math.Clamp(Flakes,1,3) : 1,
            ReduceMotion = still, Greeting = Greeting, SnowFps = 60,
            Effects = new SceneEffects
            {
                Adaptive = true, Garland = chapter >= 3, ReactiveLights = true,
                SunDial = true, SunPosition = chapter >= 4 ? 90 : chapter >= 3 ? 50 : 8,
                Thaw = true, Frost = chapter >= 4, FrostAmount = 80, Banks = true,
                Trail = chapter >= 2, Gusts = true, Fade = true, FadeMs = 1100, Parallax = true,
                Depth = 16, Glow = 88, Tempo = 92,
                Tree = Diamond && chapter >= 3, Rays = Diamond && chapter is 1 or 2,
                Lens = Diamond && chapter >= 3, Aurora = Diamond && chapter >= 4,
                ContrastGuard = Diamond, TrailStyle = Diamond ? TrailMode.Aurora : TrailMode.Gold
            }
        };
        var rows = WidgetCatalog.Build(scene);
        foreach (var row in rows)
        {
            if (row.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Greeting) row.Visible = chapter >= 2;
            if (row.Kind == WidgetKind.Countdown) row.Visible = chapter == 5;
            if (row.Kind == WidgetKind.Clock) row.Face = chapter >= 5 ? (Diamond ? ClockFace.Neon : ClockFace.Flip) : ClockFace.Minimal;
            if (row.Kind is not (WidgetKind.Decoration or WidgetKind.Salad)) row.AutoInk = true;
        }
        WidgetCatalog.Store(scene,rows);
        return scene;
    }
}
