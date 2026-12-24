namespace NovogodniyRabochiyStol.Services;

public enum SoundEffect
{
    Click,
    Apply,
    Restore,
    Bells,
    NewYear
}

public interface ISoundService : IDisposable
{
    void Configure(bool enabled, int volume, bool uiSounds, bool ambient, bool newYearChime);

    void Play(SoundEffect effect);
    void PlayDemo();
    void StopDemo();

    void SetLayerRunning(bool isRunning);
}
