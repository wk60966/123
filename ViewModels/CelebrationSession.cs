using System.Windows.Input;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class CelebrationSession : ObservableObject, IDisposable
{
    private readonly ISoundService _audio;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Normal);
    private bool _active, _sounded, _disposed;

    public CelebrationSession(ISoundService audio)
    {
        _audio = audio;
        _timer.Tick += Advance;
        ToggleCommand = new RelayCommand(() =>
        {
            if (Active) Stop();
            else Start();
        });
    }

    public ICommand ToggleCommand { get; }
    public string Caption => Active ? "Остановить демо" : "Демо Нового года";
    public bool Active
    {
        get => _active;
        private set
        {
            if (SetProperty(ref _active, value)) OnPropertyChanged(nameof(Caption));
        }
    }

    public void Start()
    {
        if (_disposed) return;
        Stop();
        Active = true;
        _timer.Interval = TimeSpan.FromSeconds(3);
        _timer.Start();
    }

    private void Advance(object? sender, EventArgs args)
    {
        if (_sounded) { Stop(); return; }
        _sounded = true;
        _audio.PlayDemo();
        _timer.Interval = TimeSpan.FromSeconds(12);
    }

    public void Stop()
    {
        _timer.Stop();
        if (_sounded) _audio.StopDemo();
        _sounded = false;
        Active = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _timer.Tick -= Advance;
    }
}
