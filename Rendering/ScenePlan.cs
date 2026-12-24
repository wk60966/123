using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Rendering;

public sealed record ScenePlan(BitmapSource? Source, SceneEffects Options, int Fps, bool Still,
    bool ReduceMotion, Action<string>? ColorStatus = null, Action<string>? VideoStatus = null)
{
    public string Artwork { get; init; } = "classic";
    public double? Temperature { get; init; }
    public bool ClearSky { get; init; }
    public bool Classic { get; init; }
    public bool Forest => Options.Tree || Options.Lens || Options.Rays;
    public bool AnimatesSky => CanMove && (Options.Cinema || Options.Aurora || ClearSky || Options.Daylight);
    public bool CanMove => !Still && !ReduceMotion;
    public bool PointerTrail => CanMove && Options.Trail;
    public double FrostLevel => Lighting.Frost(Options, Temperature);
    public bool TracksPointer => CanMove && Options.Parallax && Source != null;
    public bool AnimatesLights => CanMove && Options.Garland;
    public bool PlaysVideo => CanMove && Options.Video && Source != null;
}
