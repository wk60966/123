using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.Services;

public sealed class TrayService : ITrayService
{
    private const uint CallbackMessage = ShellNative.WM_APP + 1;
    private const uint IconId = 1;
    private const int CommandShow = 1;
    private const int CommandToggleLayer = 2;
    private const int CommandRestore = 3;
    private const int CommandExit = 4;
    private const string IconUri = "pack://application:,,,/Assets/app_icon.png";
    private const string Tooltip = "Новогодний рабочий стол";

    private HwndSource? _source;
    private IntPtr _icon = IntPtr.Zero;
    private uint _taskbarCreatedMessage;
    private bool _layerRunning;
    private bool _hasBackup;
    private bool _iconAdded;
    private bool _disposed;

    public event EventHandler? ShowWindowRequested;

    public event EventHandler? ToggleLayerRequested;

    public event EventHandler? RestoreBackgroundRequested;

    public event EventHandler? ExitRequested;

    public bool IsAvailable => _iconAdded;

    public bool Initialize()
    {
        if (_disposed || _source != null)
        {
            return _iconAdded;
        }

        try
        {
            var parameters = new HwndSourceParameters("NovogodniyRabochiyStol.TrayWindow")
            {
                WindowStyle = 0,
                Width = 0,
                Height = 0
            };

            _source = new HwndSource(parameters);
            _source.AddHook(WndProc);
            _taskbarCreatedMessage = ShellNative.RegisterWindowMessage("TaskbarCreated");
            _icon = CreateTrayIcon();

            _iconAdded = AddIcon();
            return _iconAdded;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException
                                       or System.IO.IOException or NotSupportedException)
        {
            Trace.TraceError("Не удалось создать значок в трее: " + ex);
            ReleaseResources();
            return false;
        }
    }

    public void UpdateState(bool layerRunning, bool hasBackup)
    {
        _layerRunning = layerRunning;
        _hasBackup = hasBackup;
    }

    public void ShowBalloon(string title, string text)
    {
        if (!_iconAdded || _source == null)
        {
            return;
        }

        var data = CreateData(ShellNative.NIF_INFO);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(text, 255);
        data.dwInfoFlags = ShellNative.NIIF_INFO;
        ShellNative.Shell_NotifyIcon(ShellNative.NIM_MODIFY, ref data);
    }

    public void Disable() => ReleaseResources();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReleaseResources();
        ShowWindowRequested = null;
        ToggleLayerRequested = null;
        RestoreBackgroundRequested = null;
        ExitRequested = null;
    }

    private void ReleaseResources()
    {
        if (_iconAdded && _source != null)
        {
            var data = CreateData(0);
            ShellNative.Shell_NotifyIcon(ShellNative.NIM_DELETE, ref data);
            _iconAdded = false;
        }

        if (_source != null)
        {
            _source.RemoveHook(WndProc);
            _source.Dispose();
            _source = null;
        }

        if (_icon != IntPtr.Zero)
        {
            ShellNative.DestroyIcon(_icon);
            _icon = IntPtr.Zero;
        }
    }

    private bool AddIcon()
    {
        var data = CreateData(ShellNative.NIF_MESSAGE | ShellNative.NIF_ICON | ShellNative.NIF_TIP);
        data.uCallbackMessage = CallbackMessage;
        data.hIcon = _icon;
        data.szTip = Tooltip;
        return ShellNative.Shell_NotifyIcon(ShellNative.NIM_ADD, ref data);
    }

    private ShellNative.NOTIFYICONDATA CreateData(uint flags)
    {
        return new ShellNative.NOTIFYICONDATA
        {
            cbSize = Marshal.SizeOf<ShellNative.NOTIFYICONDATA>(),
            hWnd = _source?.Handle ?? IntPtr.Zero,
            uID = IconId,
            uFlags = flags,
            szTip = string.Empty,
            szInfo = string.Empty,
            szInfoTitle = string.Empty
        };
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_disposed)
        {
            return IntPtr.Zero;
        }

        if (msg == CallbackMessage)
        {
            handled = true;
            var mouseMessage = (int)(lParam.ToInt64() & 0xFFFF);
            switch (mouseMessage)
            {
                case ShellNative.WM_LBUTTONUP:
                case ShellNative.WM_LBUTTONDBLCLK:
                    ShowWindowRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case ShellNative.WM_RBUTTONUP:
                case ShellNative.WM_CONTEXTMENU:
                    ShowMenu(hwnd);
                    break;
            }
        }
        else if (_taskbarCreatedMessage != 0 && (uint)msg == _taskbarCreatedMessage)
        {
            _iconAdded = AddIcon();
        }

        return IntPtr.Zero;
    }

    private void ShowMenu(IntPtr hwnd)
    {
        var menu = ShellNative.CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return;
        }

        try
        {
            ShellNative.AppendMenu(menu, ShellNative.MF_STRING, new UIntPtr(CommandShow), "Открыть окно");
            ShellNative.AppendMenu(
                menu,
                ShellNative.MF_STRING,
                new UIntPtr(CommandToggleLayer),
                _layerRunning ? "Остановить слой на рабочем столе" : "Запустить слой на рабочем столе");
            ShellNative.AppendMenu(
                menu,
                ShellNative.MF_STRING | (_hasBackup ? 0u : ShellNative.MF_GRAYED),
                new UIntPtr(CommandRestore),
                "Вернуть исходный фон");
            ShellNative.AppendMenu(menu, ShellNative.MF_SEPARATOR, UIntPtr.Zero, null);
            ShellNative.AppendMenu(menu, ShellNative.MF_STRING, new UIntPtr(CommandExit), "Выход");

            ShellNative.GetCursorPos(out var point);

            ShellNative.SetForegroundWindow(hwnd);
            var command = ShellNative.TrackPopupMenu(
                menu,
                ShellNative.TPM_RETURNCMD | ShellNative.TPM_RIGHTBUTTON,
                point.X,
                point.Y,
                0,
                hwnd,
                IntPtr.Zero);
            ShellNative.PostMessage(hwnd, ShellNative.WM_NULL, IntPtr.Zero, IntPtr.Zero);

            switch (command)
            {
                case CommandShow:
                    ShowWindowRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case CommandToggleLayer:
                    ToggleLayerRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case CommandRestore:
                    RestoreBackgroundRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case CommandExit:
                    ExitRequested?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }
        finally
        {
            ShellNative.DestroyMenu(menu);
        }
    }

    private static IntPtr CreateTrayIcon()
    {
        var decoder = new PngBitmapDecoder(new Uri(IconUri, UriKind.Absolute), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        BitmapSource frame = decoder.Frames[0];

        var size = 32;
        var scaled = new TransformedBitmap(frame, new ScaleTransform(size / (double)frame.PixelWidth, size / (double)frame.PixelHeight));
        var converted = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);

        var stride = size * 4;
        var pixels = new byte[stride * size];
        converted.CopyPixels(pixels, stride, 0);

        var color = ShellNative.CreateBitmap(size, size, 1, 32, pixels);
        var mask = ShellNative.CreateBitmap(size, size, 1, 1, null);
        try
        {
            var info = new ShellNative.ICONINFO { fIcon = true, hbmColor = color, hbmMask = mask };
            return ShellNative.CreateIconIndirect(ref info);
        }
        finally
        {
            ShellNative.DeleteObject(color);
            ShellNative.DeleteObject(mask);
        }
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
