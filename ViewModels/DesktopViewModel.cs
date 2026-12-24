using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class DesktopViewModel : ObservableObject, IDisposable
{
    private readonly DesktopRuntime _runtime;
    internal Task<ClockReading[]> ReadClocksAsync() => _runtime.ReadClocksAsync();
    private readonly IDialogService _dialogs;
    private readonly IProjectSession _editor;
    private readonly ISoundService _sound;
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly DispatcherTimer _frames = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(42) };
    private bool _busy, _closed, _live, _running, _backup, _sending, _pending;
    private string _status = "Проверка рабочего стола…";
    private int _revision;

    public DesktopViewModel(DesktopRuntime runtime, IDialogService dialogs, IProjectSession editor, ISoundService sound)
    {
        _runtime = runtime;
        _dialogs = dialogs;
        _editor = editor;
        _sound = sound;
        _runtime.Changed += OnChanged;
        _editor.SceneChanged += Schedule;
        _editor.ForecastChanged += Forecast;
        _frames.Tick += SendFrame;

        PreviewCommand = new RelayCommand(() => { editor.BeginPreview(); Notify(); }, () => CanNavigate);
        LiveCommand = Command(Live, () => !_live);
        CancelCommand = Command(() => Finish(false), () => editor.InPreview);
        AcceptCommand = Command(() => Finish(true), () => editor.InPreview);
        ApplyCommand = Command(() => Apply(false));
        StaticCommand = Command(() => Apply(true), () => !Defense);
        DefenseCommand = Command(ToggleDefense, () => !editor.InPreview && !_live);
        RestoreCommand = Command(Restore, () => HasBackup && !editor.InPreview);
        StartLayerCommand = Command(() => Start(false, true), () => !editor.InPreview);
        FullLayerCommand = Command(() => Start(true, true), () => !editor.InPreview);
        StopLayerCommand = Command(async () => { await _runtime.StopAsync(); }, () => IsLayerRunning && !editor.InPreview);
        _ = Refresh();
    }

    public ICommand DefenseCommand { get; }
    private bool _defense;
    public bool Defense
    {
        get => _defense;
        private set
        {
            if (!SetProperty(ref _defense, value)) return;
            OnPropertyChanged(nameof(DefenseCaption));
            OnPropertyChanged(nameof(ApplyCaption));
            Notify();
        }
    }
    public string DefenseCaption => Defense ? "Защита включена" : "Режим защиты";
    public string ApplyCaption => Defense ? "Показать слой" : "Применить";
    private async Task ToggleDefense()
    {
        if (Defense)
        {
            if (!_dialogs.Confirm("Завершить показ и снова разрешить подтверждаемую установку обоев?", "Защита")) return;
            await _runtime.StopAsync();
            Defense = false;
            return;
        }
        var state = await _runtime.ReadAsync();
        if (state.HasBackup)
        {
            _dialogs.ShowWarning("Сначала нажмите «Рабочий стол → Вернуть исходный фон». После возврата включите защиту.");
            return;
        }
        if (_dialogs.Confirm("До выхода показывать оформление только временным слоем? Закрытие окна завершит программу даже при включённом трее. Обои Windows останутся прежними.", "Безопасный режим защиты"))
            Defense = true;
    }

    public ICommand PreviewCommand { get; }
    public ICommand LiveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand AcceptCommand { get; }
    public ICommand ApplyCommand { get; }
    public ICommand StaticCommand { get; }
    public ICommand RestoreCommand { get; }
    public ICommand StartLayerCommand { get; }
    public ICommand FullLayerCommand { get; }
    public ICommand StopLayerCommand { get; }
    public bool CanNavigate => !_busy && !_editor.InPreview && !_closed;
    public bool CanEdit => !_busy && !_closed;
    public bool IsLayerRunning => _running;
    public bool HasBackup => _backup;
    public string StatusText => _status;
    public string StartButtonText => "Только виджеты";
    public string BackupInfo => HasBackup ? "Журнал обоев доступен для проверки и возврата." : "Журнал обоев отсутствует.";
    public string Mode => _busy ? "Подготовка…" : _live ? "В эфире · все экраны" :
        Defense ? "Защита · только временный слой" :
        _editor.InPreview ? "Предпросмотр · Esc для отмены" : "Проект · рабочий стол не меняется";

    private AsyncRelayCommand Command(Func<Task> action, Func<bool>? allowed = null) =>
        new(() => Exclusive(action), () => CanEdit && (allowed?.Invoke() ?? true));

    internal void Notify()
    {
        OnPropertyChanged(nameof(CanNavigate));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(Mode));
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnChanged(DesktopStatus state) => _ui.BeginInvoke(new Action(() => SetState(state)));

    private void SetState(DesktopStatus state)
    {
        if (_closed) return;
        SetProperty(ref _running, state.Running, nameof(IsLayerRunning));
        SetProperty(ref _backup, state.HasBackup, nameof(HasBackup));
        SetProperty(ref _status, state.Description, nameof(StatusText));
        _live = state.Live;
        _sound.SetLayerRunning(state.Running);
        OnPropertyChanged(nameof(BackupInfo));
        Notify();
    }

    private async Task Refresh()
    {
        try { SetState(await _runtime.ReadAsync()); }
        catch (Exception ex) { if (!_closed) Trace.TraceError(ex.ToString()); }
    }

    private async Task Exclusive(Func<Task> action, bool quiet = false)
    {
        if (!CanEdit) return;
        _busy = true;
        _frames.Stop();
        _revision++;
        Notify();
        try { await action(); }
        catch (Exception ex)
        {
            Trace.TraceError(ex.ToString());
            if (!quiet && !_closed) _dialogs.ShowError(ex.Message);
        }
        finally
        {
            if (!_closed) await Refresh();
            _busy = false;
            Notify();
            if (_live && !_closed) Schedule();
        }
    }

    private async Task Live()
    {
        if (!_dialogs.Confirm("Показать временную композицию на всех экранах?\n" +
            "Изменения видны сразу. Системные обои не меняются. Отмена и Esc возвращают исходную сцену.",
            "Живое редактирование")) return;
        _editor.BeginPreview();
        var result = await _runtime.StartAsync(_editor.CreateSettingsSnapshot(), _editor.WeatherText, true, true);
        if (!result.Success && !_closed)
            _dialogs.ShowWarning(result.Message + "\nПредпросмотр остаётся в редакторе.");
    }

    private async Task Finish(bool accept)
    {
        await _runtime.CancelAsync();
        if (accept) _editor.Commit();
        else _editor.Revert();
    }

    private async Task Apply(bool still)
    {
        if (Defense)
        {
            if (still || !_dialogs.Confirm("Показать временную сцену под значками на всех экранах без записи в Windows?", "Режим защиты")) return;
            var shown = await _runtime.PresentAsync(_editor.CreateSettingsSnapshot(), _editor.WeatherText);
            if (_closed) return;
            if (shown.Success) _editor.Commit();
            else _dialogs.ShowWarning(shown.Message);
            return;
        }
        var question = still
            ? "Установить статичный фон со всеми видимыми надписями, декором и салатом? Снег, видео, часы, дата, отсчёт и погода будут исключены."
            : "Применить фон и виджеты ко всем экранам? Исходный фон будет сохранён для возврата.";
        if (!_dialogs.Confirm(question + "\n\nДля разных обоев, слайд-шоу и Windows Spotlight используйте «Сцена без смены обоев».",
            still ? "Статичный фон" : "Применить оформление")) return;
        var result = await _runtime.ApplyAsync(_editor.CreateSettingsSnapshot(), _editor.WeatherText, still);
        if (_closed) return;
        if (!result.Success)
        {
            _dialogs.ShowError(result.Message);
            if (!still && !_closed && result.Message.Contains("подготовить слой", StringComparison.OrdinalIgnoreCase))
                await Apply(true);
            return;
        }
        _editor.Commit();
        _sound.Play(SoundEffect.Apply);
        _dialogs.ShowInfo(result.Message);
    }

    private async Task Restore()
    {
        if (!_dialogs.Confirm("Вернуть исходный фон и остановить все слои?", "Возврат обоев")) return;
        var result = await _runtime.RestoreAsync();
        if (_closed) return;
        if (!result.Success) _dialogs.ShowError(result.Message);
        else { _sound.Play(SoundEffect.Restore); _dialogs.ShowInfo(result.Message); }
    }

    private async Task Start(bool full, bool confirm)
    {
        if (confirm && !_dialogs.Confirm(full ? "Показать сцену на всех экранах без записи в Windows?" :
            "Показать элементы поверх текущих обоев на всех экранах?", "Запуск слоя")) return;
        var result = await _runtime.StartAsync(_editor.CreateSettingsSnapshot(), _editor.WeatherText, false, full);
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }

    public void StartLayerOnLaunch() => _ = Exclusive(() => Start(false, false), true);
    public void ToggleLayerQuiet()
    {
        if (!CanNavigate) return;
        _ = Exclusive(async () =>
        {
            if (_running) await _runtime.StopAsync();
            else await Start(false, false);
        });
    }

    private async void Forecast(string city, string weather)
    {
        if (_closed || _editor.InPreview) return;
        try { await _runtime.WeatherAsync(city, weather, _editor.CreateSettingsSnapshot().Sky); }
        catch (Exception ex) { if (!_closed) Trace.TraceWarning(ex.ToString()); }
    }

    private void Schedule()
    {
        if (!_live || _busy || _closed) return;
        _pending = true;
        if (!_frames.IsEnabled && !_sending) _frames.Start();
    }

    private async void SendFrame(object? sender, EventArgs e)
    {
        _frames.Stop();
        if (_sending || !_live || _busy || _closed) return;
        _sending = true;
        _pending = false;
        int revision = _revision;
        try { await _runtime.UpdateAsync(_editor.CreateSettingsSnapshot(), _editor.WeatherText); }
        catch (Exception ex)
        {
            if (!_closed && revision == _revision)
            {
                SetProperty(ref _status, ex.Message, nameof(StatusText));
                Trace.TraceWarning(ex.ToString());
            }
        }
        finally
        {
            _sending = false;
            if (_pending) Schedule();
        }
    }

    public Task CloseAsync()
    {
        Dispose();
        return _runtime.CloseAsync();
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        _frames.Stop();
        _frames.Tick -= SendFrame;
        _runtime.Changed -= OnChanged;
        _editor.SceneChanged -= Schedule;
        _editor.ForecastChanged -= Forecast;
        _ = _runtime.CloseAsync();
    }
}
