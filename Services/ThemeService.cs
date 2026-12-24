using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class ThemeService : IThemeService, IDisposable
{
    private readonly List<Window> _shells = new();
    private AppThemePalette _palette = AppThemes.GetById(AppThemes.NightId);
    private string _accent = "";
    private bool _ready;
    private bool _allowMotion = true;
    private const int SystemBackdrop = 38;

    public ThemeService() => SystemParameters.StaticPropertyChanged += ParametersChanged;

    public void AttachWindow(Window window)
    {
        _shells.Add(window);
        window.SourceInitialized += SourceReady;
    }

    private void SourceReady(object? sender, EventArgs e)
    {
        if (sender is Window window) Decorate(window);
    }

    private void ParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SystemParameters.HighContrast) or nameof(SystemParameters.ClientAreaAnimation))
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => Apply(_palette.Id, _accent)));
    }

    public void SetMotion(bool enabled)
    {
        _allowMotion = enabled;
        if (Application.Current is { } app)
            app.Resources["MotionEnabled"] = enabled && SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
    }

    public void Apply(string themeId, string accent = "")
    {
        _palette = AppThemes.GetById(themeId);
        _accent = accent;
        var chosen = DiamondColors.Resolve(_palette, accent);
        if (Application.Current is not { } app) return;
        var dark = _palette.Id is not (AppThemes.IceId or "arctic" or "champagne");
        var glass = _palette.Id == AppThemes.NightId;
        var hc = SystemParameters.HighContrast;
        var animate = _ready && !hc && _allowMotion && SystemParameters.ClientAreaAnimation;
        void Set(string key, string hex, Brush system)
        {
            if (hc) { app.Resources[key] = system; return; }
            var destination = MediaLoader.BrushFromHex(hex).Color;
            var brush = new SolidColorBrush(destination);
            if (animate && app.TryFindResource(key) is SolidColorBrush old && old.Color != destination)
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(old.Color, destination,
                    TimeSpan.FromMilliseconds(340))
                {
                    FillBehavior = FillBehavior.Stop,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                });
            }
            else brush.Freeze();
            app.Resources[key] = brush;
        }
        _ready = true;
        Set("CranberryDarkBrush", _palette.AccentDark, SystemColors.HighlightBrush);
        Set("ShellTint", glass ? "#A10B142A" : "#00000000", SystemColors.WindowBrush);
        Set("RibbonBrush", _palette.Id == AppThemes.CranberryId ? "#C76F243F" :
            glass ? "#4C516FA4" : dark ? "#1735EDD1" : "#180F68C9", SystemColors.ControlBrush);

        Set("WindowBackgroundBrush", _palette.WindowBackground, SystemColors.WindowBrush);
        Set("CardBrush", glass ? "#DD18283F" : _palette.Card, SystemColors.ControlBrush);
        Set("TextBrush", _palette.Text, SystemColors.WindowTextBrush);
        Set("MutedTextBrush", _palette.MutedText, SystemColors.WindowTextBrush);
        Set("CranberryBrush", chosen.Accent, SystemColors.HighlightBrush);
        Set("OnAccentBrush", chosen.Foreground, SystemColors.HighlightTextBrush);
        Set("LineBrush", _palette.Id == AppThemes.CyberId ? "#47748F" : glass ? "#888CCAFF" : _palette.Id == AppThemes.CranberryId ? "#715D46" : dark ? "#394350" : "#D6DFEC", SystemColors.WindowTextBrush);
        Set("GoldBrush", _palette.Gold, SystemColors.WindowTextBrush);
        Set("ErrorBrush", dark ? "#FFAFA9" : "#A22932", SystemColors.WindowTextBrush);
        SetMotion(_allowMotion);
        foreach (var window in _shells) Decorate(window);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins { public int Left, Right, Top, Bottom; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref Margins margins);

    private void Decorate(Window shell)
    {
        var handle = new WindowInteropHelper(shell).Handle;
        if (handle == 0) return;
        var dark = _palette.Id is not (AppThemes.IceId or "arctic" or "champagne") && !SystemParameters.HighContrast;
        var glass = dark && _palette.Id == AppThemes.NightId;
        var flag = dark ? 1 : 0;
        var mica = false;
        try
        {
            ShellNative.DwmSetWindowAttribute(handle, ShellNative.DWMWA_USE_IMMERSIVE_DARK_MODE, ref flag, 4);
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
            {
                var mode = glass ? 2 : 1;
                var margins = new Margins { Left = glass ? -1 : 0 };
                var frame = DwmExtendFrameIntoClientArea(handle, ref margins);
                var result = ShellNative.DwmSetWindowAttribute(handle, SystemBackdrop, ref mode, 4);
                mica = glass && frame == 0 && result == 0;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            System.Diagnostics.Trace.TraceWarning(ex.Message);
        }
        if (mica)
        {
            shell.Background = Brushes.Transparent;
            if (HwndSource.FromHwnd(handle)?.CompositionTarget is HwndTarget target) target.BackgroundColor = Colors.Transparent;
        }
        else shell.SetResourceReference(Window.BackgroundProperty, "WindowBackgroundBrush");
    }

    public void Dispose()
    {
        SystemParameters.StaticPropertyChanged -= ParametersChanged;
        foreach (var window in _shells) window.SourceInitialized -= SourceReady;
        _shells.Clear();
    }
}
