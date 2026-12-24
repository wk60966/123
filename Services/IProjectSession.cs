using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Services;

public interface IProjectSession
{
    event Action? SceneChanged;
    event Action<string, string>? ForecastChanged;
    bool InPreview { get; }
    string WeatherText { get; }
    AdvancedPreferences Advanced { get; }
    UserSettings CreateSettingsSnapshot();
    void BeginPreview();
    void Commit();
    void Revert();
    void LoadFrom(UserSettings settings);
    void FlushPendingSave();
}
