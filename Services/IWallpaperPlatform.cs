using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public interface IWallpaperPlatform
{
    WallpaperState Read();
    void Write(WallpaperState state);
    void Render(UserSettings settings, string target);
}
