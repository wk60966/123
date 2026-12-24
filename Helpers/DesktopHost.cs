using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace NovogodniyRabochiyStol.Helpers;

internal readonly record struct DisplayArea(int Left, int Top, int Width, int Height)
{
    public string Key => FormattableString.Invariant($"{Left},{Top}/{Width}x{Height}");
    private delegate bool MonitorCallback(nint monitor, nint dc, ref ShellNative.RECT rect, nint data);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint dc, nint clip, MonitorCallback callback, nint data);

    public static DisplayArea[] Read()
    {
        var areas = new List<DisplayArea>();
        bool Add(nint monitor, nint dc, ref ShellNative.RECT rect, nint data)
        {
            if (rect.Right > rect.Left && rect.Bottom > rect.Top)
                areas.Add(new(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top));
            return true;
        }
        if (!EnumDisplayMonitors(0, 0, Add, 0) || areas.Count == 0)
            throw new InvalidOperationException("Windows не вернула список экранов.");
        return areas.Distinct().OrderBy(a => a.Left).ThenBy(a => a.Top).ToArray();
    }
}

internal sealed record HostPlan(nint Parent, nint Icons, nint Worker, DisplayArea[] Screens)
{
    public bool Raised => Parent != Worker;
    public string Name => Raised ? "Progman · под значками" : "WorkerW";

    public bool Valid => NativeMethods.IsWindow(Parent) && NativeMethods.IsWindow(Icons)
        && NativeMethods.IsWindow(Worker) && (Raised
            ? NativeMethods.GetParent(Icons) == Parent && NativeMethods.GetParent(Worker) == Parent
            : NativeMethods.FindWindowEx(Worker, 0, "SHELLDLL_DefView", null) == 0);

    public static HostPlan? Inspect()
    {
        var root = NativeMethods.FindWindow("Progman", null);
        return root == 0 ? null : Find(root);
    }

    public static Task<HostPlan?> DiscoverAsync(CancellationToken token) =>
        Task.Run<HostPlan?>(async () =>
        {
            nint requested = 0;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                token.ThrowIfCancellationRequested();
                var root = NativeMethods.FindWindow("Progman", null);
                if (root != 0)
                {
                    var plan = Find(root);
                    if (plan?.Valid == true) return plan;
                    if (requested != root)
                    {
                        requested = root;
                        ShellNative.PostMessage(root, NativeMethods.WM_SPAWN_WORKERW, 0xD, 1);
                    }
                }
                await Task.Delay(100, token).ConfigureAwait(false);
            }
            return null;
        }, token);

    public static bool Below(nint upper, nint lower)
    {
        if (upper == 0 || lower == 0) return false;
        for (int i = 0; i < 256; i++)
        {
            upper = NativeMethods.GetWindow(upper, NativeMethods.GW_HWNDNEXT);
            if (upper == 0) break;
            if (upper == lower) return true;
        }
        return false;
    }

    private static HostPlan? Find(nint root)
    {
        ShellNative.GetWindowThreadProcessId(root, out var pid);
        bool Owned(nint handle) => handle != 0 && pid != 0 &&
            ShellNative.GetWindowThreadProcessId(handle, out var owner) != 0 && owner == pid;
        var icons = NativeMethods.FindWindowEx(root, 0, "SHELLDLL_DefView", null);
        var child = NativeMethods.FindWindowEx(root, 0, "WorkerW", null);
        if (Owned(icons) && Owned(child) && Below(icons, child))
            return new(root, icons, child, DisplayArea.Read());

        nint parent = 0, view = 0;
        NativeMethods.EnumWindows((top, data) =>
        {
            if (!Owned(top) || (top == root && child != 0)) return true;
            var def = NativeMethods.FindWindowEx(top, 0, "SHELLDLL_DefView", null);
            if (!Owned(def)) return true;
            var next = NativeMethods.FindWindowEx(0, top, "WorkerW", null);
            if (!Owned(next) || !Below(top, next) || NativeMethods.FindWindowEx(next, 0, "SHELLDLL_DefView", null) != 0)
                return true;
            parent = next;
            view = def;
            return false;
        }, 0);
        return parent == 0 ? null : new(parent, view, parent, DisplayArea.Read());
    }
}

internal sealed class DesktopHost(Window window, HostPlan plan, DisplayArea screen) : IDisposable
{
    private nint _handle;
    private const long Required = NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE
        | NativeMethods.WS_EX_TOOLWINDOW | ShellNative.WS_EX_LAYERED;

    public bool TryAttach(out string error)
    {
        error = "Не удалось безопасно разместить слой под значками.";
        if (!plan.Valid) return false;
        _handle = new WindowInteropHelper(window).EnsureHandle();
        var style = NativeMethods.GetWindowStyle(_handle, NativeMethods.GWL_STYLE);
        NativeMethods.SetWindowStyle(_handle, NativeMethods.GWL_STYLE,
            (style & ~NativeMethods.WS_POPUP) | NativeMethods.WS_CHILD);
        var extended = NativeMethods.GetWindowStyle(_handle, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowStyle(_handle, NativeMethods.GWL_EXSTYLE,
            (extended | Required) & ~NativeMethods.WS_EX_APPWINDOW);
        if (!StylesOk()) return false;
        NativeMethods.SetParent(_handle, plan.Parent);
        if (!Attached() || !Position(NativeMethods.SWP_FRAMECHANGED)) return false;
        error = string.Empty;
        return true;
    }

    private bool StylesOk() =>
        (NativeMethods.GetWindowStyle(_handle, NativeMethods.GWL_EXSTYLE) & Required) == Required
        && (NativeMethods.GetWindowStyle(_handle, NativeMethods.GWL_STYLE) & NativeMethods.WS_CHILD) != 0;

    private bool Attached() => _handle != 0 && NativeMethods.IsWindow(_handle)
        && plan.Valid && NativeMethods.GetParent(_handle) == plan.Parent && StylesOk();

    private bool Position(uint flags)
    {
        var point = new NativeMethods.POINT { X = screen.Left, Y = screen.Top };
        return NativeMethods.ScreenToClient(plan.Parent, ref point)
            && NativeMethods.SetWindowPos(_handle, plan.Raised ? plan.Icons : NativeMethods.HWND_TOP,
                point.X, point.Y, screen.Width, screen.Height, flags | NativeMethods.SWP_NOACTIVATE);
    }

    public void UpdateBounds()
    {
        if (Attached()) Position(0);
    }

    public bool EnsureHealthy()
    {
        if (!Attached()) return false;
        if (!ShellNative.IsWindowVisible(_handle) || !Fits())
            if (!Position(NativeMethods.SWP_SHOWWINDOW)) return false;
        if (plan.Raised && !Ordered() && (!Position(0) || !Ordered())) return false;
        return ShellNative.IsWindowVisible(_handle) && Fits();
    }

    private bool Ordered() => HostPlan.Below(plan.Icons, _handle) && HostPlan.Below(_handle, plan.Worker);

    private bool Fits() => ShellNative.GetWindowRect(_handle, out var rect)
        && rect.Left == screen.Left && rect.Top == screen.Top
        && rect.Right - rect.Left == screen.Width && rect.Bottom - rect.Top == screen.Height;

    public void Dispose() => _handle = 0;
}
