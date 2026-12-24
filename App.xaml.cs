using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol;

public partial class App : Application
{
    private ServiceProvider? _services;
    private Views.CompactWindow? _compact;
    private Window? CurrentShell => _mainViewModel?.IsCompact == true ? _compact : _window;
    private MainViewModel? _mainViewModel;
    private ITrayService? _tray;
    private SingleInstance? _singleInstance;
    private Views.MainWindow? _window;
    private bool _exiting;
    private bool _trayHintShown;
    private WorkspaceMode? _lastMode;
    private SessionHealth? _health;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args is ["--verify-views"])
        {
            VerifyViews();
            return;
        }

        FileLog.Initialize();
        RegisterGlobalHandlers();

        bool rehearsal = e.Args.Contains("--rehearsal", StringComparer.OrdinalIgnoreCase);
        _singleInstance = new SingleInstance();
        if (!_singleInstance.TryAcquire())
        {
            if (rehearsal || e.Args is ["--restore-only"] || e.Args.Contains("--offline", StringComparer.OrdinalIgnoreCase))
                MessageBox.Show("Уже открыто другое окно программы. Параметры нового запуска не применены. Выйдите из программы, включая значок в трее, и запустите её снова.",
                    "Программа уже запущена",MessageBoxButton.OK,MessageBoxImage.Information);
            Shutdown();
            return;
        }

        if (e.Args is ["--restore-only"])
        {
            var exitCode=0;
            try
            {
                const string title="Возврат обоев без запуска редактора";
                var background=new DesktopBackgroundService();
                if(!background.HasBackup) MessageBox.Show("Журнал возврата отсутствует. Фон не изменён.",title);
                else if (MessageBox.Show("Вернуть фон из локального журнала? Это заменит текущие обои Windows.",title,
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                {
                    var result=background.RestoreOriginal(()=>System.Diagnostics.Trace.TraceInformation("Редактор не запущен. Временных слоёв нет."));
                    MessageBox.Show(result.Message,title);
                    if(!result.Success)exitCode=1;
                }
            }
            catch(Exception err){MessageBox.Show(err.Message,"Возврат обоев");exitCode=1;}
            Shutdown(exitCode);
            return;
        }
        var options = StartupOptions.Parse(e.Args);

        _health = new SessionHealth();
        var safeMode = _health.Begin(e.Args.Contains("--safe", StringComparer.OrdinalIgnoreCase));
        if (safeMode)
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        _services = Composition.Create();
        var sound = _services.GetRequiredService<ISoundService>();
        var theme = _services.GetRequiredService<IThemeService>();
        _tray = _services.GetRequiredService<ITrayService>();

        EventManager.RegisterClassHandler(
            typeof(ButtonBase),
            ButtonBase.ClickEvent,
            new RoutedEventHandler((_, _) => sound.Play(SoundEffect.Click)));

        _mainViewModel = _services.GetRequiredService<MainViewModel>();
        _window = new Views.MainWindow { DataContext = _mainViewModel };
        _compact = new Views.CompactWindow { DataContext = _mainViewModel };
        MainWindow = _window;
        foreach (var shell in new Window[] { _window, _compact })
        {
            theme.AttachWindow(shell);
            shell.Closing += OnMainWindowClosing;
            shell.StateChanged += OnMainWindowStateChanged;
            shell.Closed += OnMainWindowClosed;
        }

        try { _mainViewModel.Initialize(safeMode, e.Args.Contains("--offline", StringComparer.OrdinalIgnoreCase), rehearsal); }
        catch (FutureSettingsException ex)
        {
            MessageBox.Show(ex.Message, "Версия проекта", MessageBoxButton.OK, MessageBoxImage.Warning);
            ExitApplication();
            return;
        }

        _health.Report(safeMode);
        if (safeMode)
            MessageBox.Show("Запущен безопасный режим. Автосохранение отключено. Для сохранения копии используйте экспорт .nrst. Для возврата обоев откройте «Рабочий стол».",
                "Восстановление", MessageBoxButton.OK, MessageBoxImage.Information);
        _mainViewModel.LayoutChanged += OnLayoutChanged;
        _lastMode = _mainViewModel.Editor.Layout;
        var trayReady = !safeMode && !rehearsal && (_mainViewModel.Editor.Advanced.MinimizeToTray ||
            (options.StartHidden && _mainViewModel.Editor.Advanced.AutoStart)) && _tray.Initialize();
        _tray.ShowWindowRequested += (_, _) => ShowMainWindow();
        _tray.ExitRequested += (_, _) => ExitApplication();
        _singleInstance.ListenForActivation(() =>
        {
            if (!Dispatcher.HasShutdownStarted)
            {
                Dispatcher.BeginInvoke(new Action(ShowMainWindow));
            }
        });

        if (options.StartHidden && trayReady)
        {
            _mainViewModel.UpdatePreviewActivity(false);
            ShowTrayHint();
        }
        else
        {
            ShowMainWindow();
            if (rehearsal && CurrentShell is { } owner)
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(() =>
                {
                    if (!_exiting && owner.IsVisible) Views.ReadinessWindow.Open(owner,true);
                }));
        }
    }

    private async void VerifyViews()
    {
        int code;
        try { code = await ViewVerification.RunAsync(); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError(ex.ToString()); code = 2; }
        Shutdown(code);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_mainViewModel != null) _mainViewModel.LayoutChanged -= OnLayoutChanged;
        _services?.Dispose();
        _services = null;
        _tray = null;
        _mainViewModel = null;

        _health?.End();
        _singleInstance?.Dispose();
        _singleInstance = null;

        FileLog.Shutdown();
        base.OnExit(e);
    }

    private void RegisterGlobalHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        SessionEnding += (_, _) =>
        {
            _exiting = true;
            _mainViewModel?.Editor.FlushPendingSave();
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Trace.TraceError("Критическое необработанное исключение: " + args.ExceptionObject);

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Trace.TraceError("Необработанное исключение задачи: " + args.Exception);
            args.SetObserved();
        };
    }

    private void OnLayoutChanged()
    {
        if (_exiting || _mainViewModel == null || _lastMode == _mainViewModel.Editor.Layout) return;
        _lastMode = _mainViewModel.Editor.Layout;
        ShowMainWindow();
    }

    private bool UseTray => _tray?.IsAvailable == true && _mainViewModel?.Editor.Advanced.MinimizeToTray == true;

    private void OnMainWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_exiting || _mainViewModel?.Desktop.Defense == true || !UseTray || sender is not Window shell) return;
        e.Cancel = true;
        HideInTray(shell);
    }

    private void HideInTray(Window shell)
    {
        shell.Hide();
        shell.WindowState = WindowState.Normal;
        _mainViewModel?.UpdatePreviewActivity(false);
        _mainViewModel?.Editor.FlushPendingSave();
        ShowTrayHint();
    }

    private void OnMainWindowStateChanged(object? sender, EventArgs e)
    {
        if (_exiting || sender is not Window shell || shell != CurrentShell) return;
        var minimized = shell.WindowState == WindowState.Minimized;
        _mainViewModel?.UpdatePreviewActivity(!minimized && shell.IsVisible);
        if (!minimized || !UseTray) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_exiting && shell == CurrentShell && shell.WindowState == WindowState.Minimized && UseTray)
                HideInTray(shell);
        }));
    }

    private void OnMainWindowClosed(object? sender, EventArgs e)
    {
        if (!_exiting) ExitApplication();
    }

    private void ShowMainWindow()
    {
        if (_exiting || CurrentShell is not { } shell || _mainViewModel == null) return;
        var other = _mainViewModel.IsCompact ? (Window?)_window : _compact;
        if (other?.IsVisible == true) other.Hide();
        MainWindow = shell;
        if (shell.WindowState == WindowState.Minimized) shell.WindowState = WindowState.Normal;
        if (!shell.IsVisible) shell.Show();
        shell.Activate();
        _mainViewModel.UpdatePreviewActivity();
    }

    private async void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        _mainViewModel?.Editor.FlushPendingSave();
        _mainViewModel?.Demo.Stop();
        try
        {
            if (_mainViewModel != null)
                await Task.WhenAll(_mainViewModel.Editor.StopAudioAsync(), _mainViewModel.Desktop.CloseAsync());
        }
        catch (Exception ex) { Trace.TraceError("Завершение слоя: " + ex); }
        finally { Shutdown(); }
    }

    private void ShowTrayHint()
    {
        if (_trayHintShown || _tray == null)
        {
            return;
        }

        _trayHintShown = true;
        _tray.ShowBalloon(
            "Новогодний рабочий стол",
            "Приложение работает в системном трее. Щёлкните по значку, чтобы открыть окно; полный выход — в меню значка.");
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Trace.TraceError("Ошибка интерфейса: " + e.Exception);
        if (_exiting) return;
        e.Handled = true;
        MessageBox.Show("Работа приложения будет завершена. " + e.Exception.Message +
            "\nЖурнал обоев сохранён, если он был создан.", "Новогодний рабочий стол",
            MessageBoxButton.OK, MessageBoxImage.Error);
        ExitApplication();
    }
}
