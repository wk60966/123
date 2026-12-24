using System.IO;
namespace NovogodniyRabochiyStol.Services;

public sealed partial class DesktopBackgroundService
{
    public DesktopBackgroundService()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NovogodniyRabochiyStol"))
    {
    }

    public DesktopBackgroundService(string rootDirectory)
        : this(rootDirectory, new WindowsWallpaperPlatform())
    {
    }

}
