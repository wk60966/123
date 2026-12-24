namespace NovogodniyRabochiyStol.Services;

public interface ITrayService : IDisposable
{
    event EventHandler? ShowWindowRequested;

    event EventHandler? ToggleLayerRequested;

    event EventHandler? RestoreBackgroundRequested;

    event EventHandler? ExitRequested;

    bool IsAvailable { get; }

    bool Initialize();
    void Disable();

    void UpdateState(bool layerRunning, bool hasBackup);

    void ShowBalloon(string title, string text);
}
