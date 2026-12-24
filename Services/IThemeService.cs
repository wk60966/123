using System.Windows;

namespace NovogodniyRabochiyStol.Services;

public interface IThemeService
{
    void Apply(string themeId, string accent = "");
    void SetMotion(bool enabled);

    void AttachWindow(Window window);
}
