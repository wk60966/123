using System.Runtime.InteropServices;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Helpers;

internal static class DesktopWallpaper
{
    private static readonly Guid ClassId = new("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD");
    private const uint SlideshowConfigured = 2;
    private const uint RemoteSession = 4;
    private const string LayerHint = " Используйте «Сцена без смены обоев» без замены обоев.";

    internal static WallpaperState Read() => WithShell(shell =>
    {
        Check(shell.GetStatus(out var flags));
        if ((flags & (SlideshowConfigured | RemoteSession)) != 0)
            throw new InvalidOperationException("Слайд-шоу или ограничение удалённой сессии." + LayerHint);

        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers");
        if (key?.GetValue("BackgroundType") is int type && type == 3)
            throw new InvalidOperationException("Обнаружен режим «Windows: интересное»." + LayerHint);

        var hr = shell.GetWallpaper(null, out var path);
        if (hr == 1)
            throw new InvalidOperationException("Нет единого статического фона для всех мониторов." + LayerHint);
        Check(hr);
        Check(shell.GetPosition(out var position));
        if (!Enum.IsDefined(position))
            throw new InvalidOperationException("Windows вернула неизвестный способ размещения обоев." + LayerHint);

        if (!string.IsNullOrEmpty(path))
            return new WallpaperState(path, position);

        Check(shell.GetBackgroundColor(out var color));
        return new WallpaperState(string.Empty, position, color);
    });

    internal static void Write(WallpaperState state) => WithShell(shell =>
    {
        Check(shell.SetPosition(state.Position), allowUnchanged: true);
        if (state.SolidColor is uint color)
        {
            if (!NativeMethods.SystemParametersInfoSet(NativeMethods.SPI_SETDESKWALLPAPER, 0,
                    string.Empty, NativeMethods.SPIF_UPDATEINIFILE | NativeMethods.SPIF_SENDCHANGE))
                throw new InvalidOperationException("Windows отклонила удаление фоновой картинки.");
            Check(shell.SetBackgroundColor(color), allowUnchanged: true);
        }
        else
        {
            Check(shell.SetWallpaper(null, state.Path), allowUnchanged: true);
        }
        return true;
    });

    private static T WithShell<T>(Func<IDesktopWallpaper, T> operation)
    {
        var type = Type.GetTypeFromCLSID(ClassId, throwOnError: true)!;
        var instance = Activator.CreateInstance(type)
            ?? throw new InvalidOperationException("Служба обоев Windows недоступна.");
        try
        {
            return operation((IDesktopWallpaper)instance);
        }
        finally
        {
            Marshal.ReleaseComObject(instance);
        }
    }

    private static void Check(int hr, bool allowUnchanged = false)
    {
        if (hr == 0 || (allowUnchanged && hr == 1))
            return;
        throw new COMException($"Ошибка службы обоев Windows (0x{hr:X8}).", hr);
    }

    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        [PreserveSig] int SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? id,
            [MarshalAs(UnmanagedType.LPWStr)] string path);
        [PreserveSig] int GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? id,
            [MarshalAs(UnmanagedType.LPWStr)] out string? path);
        [PreserveSig] int GetMonitorDevicePathAt(uint index, [MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetMonitorDevicePathCount(out uint count);
        [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string id, out ShellNative.RECT rect);
        [PreserveSig] int SetBackgroundColor(uint color);
        [PreserveSig] int GetBackgroundColor(out uint color);
        [PreserveSig] int SetPosition(WallpaperPosition position);
        [PreserveSig] int GetPosition(out WallpaperPosition position);
        [PreserveSig] int SetSlideshow(IntPtr items);
        [PreserveSig] int GetSlideshow(out IntPtr items);
        [PreserveSig] int SetSlideshowOptions(uint options, uint tick);
        [PreserveSig] int GetSlideshowOptions(out uint options, out uint tick);
        [PreserveSig] int AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string? id, uint direction);
        [PreserveSig] int GetStatus(out uint state);
        [PreserveSig] int Enable([MarshalAs(UnmanagedType.Bool)] bool enable);
    }
}
