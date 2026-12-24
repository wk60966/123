using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public interface IDesktopLayerService : IDisposable
{
    bool IsRunning { get; }

    bool IsHealthy { get; }

    LayerSnapshot? Capture();

    string Description { get; }

    event EventHandler? StateChanged;

    bool Start(UserSettings settings, string weatherText, out string error);

    void UpdateWeather(string weatherText);

    void Stop();
}
