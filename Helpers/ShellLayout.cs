using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace NovogodniyRabochiyStol.Helpers;

public static class ShellLayout
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public ShellNative.RECT Monitor, Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    public static double ContentScale(double width, double height, bool compact)
    {
        if (width <= 0 || height <= 0) return 1;
        double minWidth = compact ? 382 : 924;
        double minHeight = compact ? 420 : 546;
        return Math.Min(1, Math.Min(width / minWidth, height / minHeight));
    }

    public static void Attach(Window window, FrameworkElement body, bool compact)
    {
        var scale = new ScaleTransform();
        body.LayoutTransform = scale;
        var minWidth = window.MinWidth;
        var minHeight = window.MinHeight;
        void Scale()
        {
            double ratio = ContentScale(window.ActualWidth - 2, window.ActualHeight - 58, compact);
            if (Math.Abs(scale.ScaleX - ratio) < 0.00001) return;
            scale.ScaleX = scale.ScaleY = ratio;
        }
        void Fit()
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == 0 || window.WindowState != WindowState.Normal) return;
            var monitor = MonitorFromWindow(handle, 2);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor == 0 || !GetMonitorInfo(monitor, ref info)) return;
            var dpi = VisualTreeHelper.GetDpi(window);
            var w = (info.Work.Right - info.Work.Left) / dpi.DpiScaleX;
            var h = (info.Work.Bottom - info.Work.Top) / dpi.DpiScaleY;
            if (w <= 0 || h <= 0) return;
            window.MinWidth = Math.Min(minWidth, w);
            window.MinHeight = Math.Min(minHeight, h);
            window.Width = Math.Min(window.Width, w);
            window.Height = Math.Min(window.Height, h);
            Scale();
        }
        void SyncBody() => body.Visibility = window.WindowState == WindowState.Minimized
            ? Visibility.Hidden : Visibility.Visible;
        window.StateChanged += (_, _) => SyncBody();
        window.Loaded += (_, _) => { SyncBody(); Fit(); };
        window.DpiChanged += (_, _) => window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Fit));
        window.IsVisibleChanged += (_, args) => { if (args.NewValue is true) Fit(); };
        window.SizeChanged += (_, _) => Scale();
    }
}
