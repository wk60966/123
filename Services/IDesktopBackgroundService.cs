using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public interface IDesktopBackgroundService
{
    bool HasBackup { get; }
    DesktopBackgroundResult Apply(UserSettings settings, Action prepareLayer, Func<bool> layerReady);
    DesktopBackgroundResult RestoreOriginal(Action stopLayer);
}
