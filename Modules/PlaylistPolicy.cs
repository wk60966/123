using NovogodniyRabochiyStol.Models;
namespace NovogodniyRabochiyStol.Modules;
public sealed partial class BackdropPlaylist
{
    public static bool Available(UserSettings settings) =>
        settings.Effects.Playlist && !settings.ReduceMotion && !settings.Effects.Video &&
        !settings.StaticComposition && settings.CustomWallpaper.Length == 0 && settings.GlassSource.Length == 0;

}
