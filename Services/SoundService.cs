using System.IO;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Threading;

namespace NovogodniyRabochiyStol.Services;

public sealed class SoundService : ISoundService
{
    private const string AmbientFile = "ambient.wav";

    private readonly Dictionary<SoundEffect, MediaPlayer> _players = new();
    private readonly DispatcherTimer _chimeTimer;
    private MediaPlayer? _ambient;
    private MediaPlayer? _demo;
    private bool _enabled;
    private double _volume = 0.6;
    private bool _uiSounds;
    private bool _ambientEnabled;
    private bool _chimeEnabled;
    private bool _layerRunning;
    private int _lastChimeYear;
    private bool _disposed;

    public SoundService()
    {
        _chimeTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _chimeTimer.Tick += OnChimeTick;
    }

    public void Configure(bool enabled, int volume, bool uiSounds, bool ambient, bool newYearChime)
    {
        if (_disposed)
        {
            return;
        }

        _enabled = enabled;
        _volume = Math.Clamp(volume, 0, 100) / 100.0;
        _uiSounds = uiSounds;
        _ambientEnabled = ambient;
        _chimeEnabled = newYearChime;

        if (_ambient != null)
        {
            _ambient.Volume = _volume * 0.5;
        }

        UpdateAmbient();
        UpdateChimeTimer();
    }

    public void Play(SoundEffect effect)
    {
        if (_disposed || !_enabled || _volume <= 0)
        {
            return;
        }

        if (effect == SoundEffect.Click && !_uiSounds)
        {
            return;
        }

        try
        {
            if (!_players.TryGetValue(effect, out var player))
            {
                player = CreatePlayer(FileFor(effect));
                if (player == null)
                {
                    return;
                }

                _players[effect] = player;
            }

            player.Volume = effect == SoundEffect.Click ? _volume * 0.6 : _volume;
            player.Stop();
            player.Position = TimeSpan.Zero;
            player.Play();
        }
        catch (Exception ex)
        {
            Trace.TraceError("Не удалось воспроизвести звук " + effect + ": " + ex);
        }
    }

    public void PlayDemo()
    {
        StopDemo();
        if (_disposed || _volume <= 0) return;
        try
        {
            _demo = CreatePlayer("newyear.wav");
            if (_demo == null) return;
            _demo.Volume = Math.Min(.70, _volume);
            _demo.Play();
        }
        catch (Exception ex) { Trace.TraceWarning(ex.Message); StopDemo(); }
    }

    public void StopDemo()
    {
        var player = _demo;
        _demo = null;
        try { player?.Close(); }
        catch (Exception ex) { Trace.TraceWarning(ex.Message); }
    }

    public void SetLayerRunning(bool isRunning)
    {
        _layerRunning = isRunning;
        UpdateAmbient();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        StopDemo();
        _chimeTimer.Stop();
        _chimeTimer.Tick -= OnChimeTick;

        StopAmbient();

        foreach (var player in _players.Values)
        {
            player.Close();
        }

        _players.Clear();
    }

    private static string FileFor(SoundEffect effect) => effect switch
    {
        SoundEffect.Click => "click.wav",
        SoundEffect.Apply => "apply.wav",
        SoundEffect.Restore => "restore.wav",
        SoundEffect.Bells => "bells.wav",
        _ => "newyear.wav"
    };

    private static MediaPlayer? CreatePlayer(string fileName)
    {
        var path = SoundAssets.Materialize(fileName);
        if (!File.Exists(path))
        {
            Trace.TraceWarning("Звуковой файл не найден: " + path);
            return null;
        }

        var player = new MediaPlayer();
        try
        {
            player.Open(new Uri(path, UriKind.Absolute));
            return player;
        }
        catch { player.Close(); throw; }
    }

    private void UpdateAmbient()
    {
        if (_disposed)
        {
            return;
        }

        var shouldPlay = _enabled && _ambientEnabled && _layerRunning && _volume > 0;
        if (shouldPlay && _ambient == null)
        {
            try
            {
                _ambient = CreatePlayer(AmbientFile);
                if (_ambient != null)
                {
                    _ambient.MediaEnded += OnAmbientEnded;
                    _ambient.Volume = _volume * 0.5;
                    _ambient.Play();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceError("Не удалось включить фоновый звук: " + ex);
                StopAmbient();
            }
        }
        else if (!shouldPlay && _ambient != null)
        {
            StopAmbient();
        }
    }

    private void StopAmbient()
    {
        if (_ambient == null)
        {
            return;
        }

        _ambient.MediaEnded -= OnAmbientEnded;
        _ambient.Stop();
        _ambient.Close();
        _ambient = null;
    }

    private void OnAmbientEnded(object? sender, EventArgs e)
    {
        if (_ambient == null)
        {
            return;
        }

        _ambient.Position = TimeSpan.Zero;
        _ambient.Play();
    }

    private void UpdateChimeTimer()
    {
        var shouldRun = _enabled && _chimeEnabled;
        if (shouldRun && !_chimeTimer.IsEnabled)
        {
            _chimeTimer.Start();
        }
        else if (!shouldRun && _chimeTimer.IsEnabled)
        {
            _chimeTimer.Stop();
        }
    }

    private void OnChimeTick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        if (now.Month == 1 && now.Day == 1 && now.Hour == 0 && now.Minute == 0 && now.Second < 10
            && _lastChimeYear != now.Year)
        {
            _lastChimeYear = now.Year;
            Play(SoundEffect.NewYear);
        }
    }
}
