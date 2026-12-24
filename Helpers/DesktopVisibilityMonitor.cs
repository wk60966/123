using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;
using Microsoft.Win32;

namespace NovogodniyRabochiyStol.Helpers;

public sealed class DesktopVisibilityMonitor : IDisposable
{
    private const int CoverTolerancePixels = 8;

    private static readonly HashSet<string> ShellClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "SHELLDLL_DefView", "Windows.UI.Core.CoreWindow"
    };

    private readonly DispatcherTimer _timer;
    private readonly NativeMethods.EnumWindowsProc _enumProc;
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;
    private readonly StringBuilder _classBuffer = new(128);
    private ShellNative.RECT _workArea;
    private volatile bool _sessionLocked;
    private bool _isHidden;
    private bool _foundCover;
    private bool _disposed;

    private readonly bool _fullscreen;
    private readonly bool _battery;
    private readonly bool _desktop;

    [StructLayout(LayoutKind.Sequential)]
    private struct Power
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag;
        public uint BatteryLifeTime, BatteryFullLifeTime;
    }
    [DllImport("kernel32.dll")]
    private static extern bool GetSystemPowerStatus(out Power status);

    public static bool RunningOnBattery(byte ac, byte flags) =>
        ac == 0 && flags != 255 && (flags & 128) == 0;

    public DesktopVisibilityMonitor(bool fullscreen = true, bool battery = false, bool desktop = true)
    {
        _fullscreen = fullscreen;
        _battery = battery;
        _desktop = desktop;
        _enumProc = OnEnumWindow;
        SystemEvents.SessionSwitch += OnSessionSwitch;

        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1500) };
        _timer.Tick += OnTick;
        _timer.Start();

        _isHidden = Evaluate();
    }

    public event Action<bool>? Changed;

    public bool IsHidden => _isHidden;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        Changed = null;
    }

    private void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        _sessionLocked = e.Reason is SessionSwitchReason.SessionLock
            or SessionSwitchReason.ConsoleDisconnect
            or SessionSwitchReason.RemoteDisconnect;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var hidden = Evaluate();
        if (hidden != _isHidden)
        {
            _isHidden = hidden;
            Changed?.Invoke(hidden);
        }
    }

    private bool Evaluate()
    {
        try
        {
            return _sessionLocked ||
                (_battery && GetSystemPowerStatus(out var power) && RunningOnBattery(power.ACLineStatus, power.BatteryFlag)) ||
                (_fullscreen && (IsFullscreenAppActive() || (_desktop &&
                    NativeMethods.GetSystemMetrics(NativeMethods.SM_CMONITORS) == 1 && IsWorkAreaCovered())));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Trace.TraceWarning("Проверка видимости рабочего стола недоступна: " + ex.Message);
            return false;
        }
    }

    private static bool IsFullscreenAppActive()
    {
        return NativeMethods.SHQueryUserNotificationState(out var state) == 0 && (state is 2 or 3 or 4);
    }

    private bool IsWorkAreaCovered()
    {
        _workArea = default;
        if (!ShellNative.SystemParametersInfoRect(ShellNative.SPI_GETWORKAREA, 0, ref _workArea, 0))
        {
            return false;
        }

        _foundCover = false;
        NativeMethods.EnumWindows(_enumProc, IntPtr.Zero);
        return _foundCover;
    }

    private bool OnEnumWindow(IntPtr hwnd, IntPtr lParam)
    {
        if (!ShellNative.IsWindowVisible(hwnd) || ShellNative.IsIconic(hwnd))
        {
            return true;
        }

        ShellNative.GetWindowThreadProcessId(hwnd, out var processId);
        if (processId == _ownProcessId)
        {
            return true;
        }

        var exStyle = NativeMethods.GetWindowStyle(hwnd, NativeMethods.GWL_EXSTYLE);
        const long ignoredStyles = NativeMethods.WS_EX_TOOLWINDOW
                                   | NativeMethods.WS_EX_NOACTIVATE
                                   | NativeMethods.WS_EX_TRANSPARENT
                                   | ShellNative.WS_EX_LAYERED;
        if ((exStyle & ignoredStyles) != 0)
        {
            return true;
        }

        if (ShellNative.DwmGetWindowAttributeInt(hwnd, ShellNative.DWMWA_CLOAKED, out var cloaked, sizeof(int)) == 0
            && cloaked != 0)
        {
            return true;
        }

        _classBuffer.Clear();
        ShellNative.GetClassName(hwnd, _classBuffer, _classBuffer.Capacity);
        if (ShellClasses.Contains(_classBuffer.ToString()))
        {
            return true;
        }

        if (ShellNative.DwmGetWindowAttribute(hwnd, ShellNative.DWMWA_EXTENDED_FRAME_BOUNDS, out var rect, 16) != 0
            && !ShellNative.GetWindowRect(hwnd, out rect))
        {
            return true;
        }

        if (rect.Left <= _workArea.Left + CoverTolerancePixels
            && rect.Top <= _workArea.Top + CoverTolerancePixels
            && rect.Right >= _workArea.Right - CoverTolerancePixels
            && rect.Bottom >= _workArea.Bottom - CoverTolerancePixels)
        {
            _foundCover = true;
            return false;
        }

        return true;
    }
}
