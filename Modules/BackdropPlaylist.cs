using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Modules;

public sealed partial class BackdropPlaylist : IDisposable
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly Action _refresh;
    private string? _first;
    private bool _alternate;
    private bool _disposed;

    public BackdropPlaylist(Action refresh)
    {
        _refresh = refresh;
        _timer.Tick += Next;
    }

    public string Select(UserSettings settings, bool enabled, bool paused)
    {
        if (_disposed || !enabled || !Available(settings))
        {
            _timer.Stop();
            _first = null;
            _alternate = false;
            return settings.Template;
        }
        if (_first != settings.Template)
        {
            _timer.Stop();
            _first = settings.Template;
            _alternate = false;
        }
        var duration = TimeSpan.FromSeconds(Math.Clamp(settings.Effects.PlaylistSeconds, 15, 600));
        if (_timer.Interval != duration) _timer.Interval = duration;
        if (paused) _timer.Stop();
        else if (!_timer.IsEnabled) _timer.Start();
        return !_alternate ? settings.Template : settings.Template == TemplateCatalog.ClassicId
            ? TemplateCatalog.WinterId : TemplateCatalog.ClassicId;
    }

    private void Next(object? sender, EventArgs e)
    {
        if (_disposed) return;
        _alternate = !_alternate;
        _refresh();
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Stop();
        _timer.Tick -= Next;
    }
}
