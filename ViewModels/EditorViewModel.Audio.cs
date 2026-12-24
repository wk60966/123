using System.Windows.Input;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Modules;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    private CancellationTokenSource? _listen;
    private Task _audioJob = Task.CompletedTask;
    private ICommand? _pulseCommand;
    private string _pulseStatus = "Системный звук · выключен";
    public string PulseStatus { get => _pulseStatus; private set => SetProperty(ref _pulseStatus, value); }
    public bool Listening => _listen != null;
    public string PulseCaption => Listening ? "Отключить WASAPI" : "Пульс музыки · WASAPI";
    public ICommand PulseCommand => _pulseCommand ??= new RelayCommand(TogglePulse,
        () => !_disposed && (Listening || !Advanced.ReduceMotion) && _listen?.IsCancellationRequested != true);

    private void TogglePulse()
    {
        if (Listening) { _ = StopAudioAsync(); return; }
        if (Advanced.ReduceMotion || _disposed || !_dialogs.Confirm(
            "Связать свет часов и гирлянды с громкостью системного звука на текущем устройстве вывода? " +
            "WASAPI получает общий звук приложений, включая уведомления. Микрофон не используется. " +
            "Звук не сохраняется и не передаётся. Только для текущего сеанса.", "Пульс музыки")) return;
        var source = new CancellationTokenSource();
        _listen = source;
        NotifyPulse("Подключаем устройство вывода…");
        _audioJob = MonitorAsync(source);
    }

    private void NotifyPulse(string message)
    {
        PulseStatus = message;
        OnPropertyChanged(nameof(Listening));
        OnPropertyChanged(nameof(PulseCaption));
        CommandManager.InvalidateRequerySuggested();
    }

    private async Task MonitorAsync(CancellationTokenSource source)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var status = "Системный звук · выключен";
        try
        {
            await PlaybackPulse.ListenAsync(source.Token, () => dispatcher.BeginInvoke(new Action(() =>
            {
                if (!_disposed && _listen == source && !source.IsCancellationRequested)
                    PulseStatus = "WASAPI · системный звук включён";
            })));
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("WASAPI: " + ex.Message);
            status = "Нет доступа к выходу. Проверьте устройство и включите ещё раз.";
        }
        finally
        {
            _listen = null;
            source.Dispose();
            if (!_disposed) NotifyPulse(status);
        }
    }

    public Task StopAudioAsync()
    {
        if (_listen != null)
        {
            _listen.Cancel();
            if (!_disposed && _listen != null) NotifyPulse("Отключаем WASAPI…");
        }
        return _audioJob;
    }
}
