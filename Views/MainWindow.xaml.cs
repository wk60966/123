using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Animation;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var area = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, area.Width);
        MinHeight = Math.Min(MinHeight, area.Height);
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Helpers.ShellLayout.Attach(this, ShellBody, false);
    }

    private void OpenReadiness(object sender, RoutedEventArgs e) => ReadinessWindow.Open(this);

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        HandleEscape(this, e);
        if (!e.Handled) base.OnPreviewKeyDown(e);
    }

    internal static void HandleEscape(Window shell, KeyEventArgs e)
    {
        if (shell.DataContext is not MainViewModel main) return;
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control && !e.IsRepeat && main.Desktop.CanEdit)
        {
            e.Handled = true;
            DiamondWindow.Open(shell);
            return;
        }
        if (e.Key == Key.F11 && !e.IsRepeat && main.Editor.Shortcuts && main.Desktop.CanEdit &&
            (main.IsCompact || ReferenceEquals(main.CurrentPage, main.Editor)))
        {
            e.Handled = true;
            EditorView.OpenStage(shell, main, true);
            return;
        }
        if (e.Key != Key.Escape)
        {
            if (!e.IsRepeat && Modules.EditorShortcuts.Run(main, e.Key, Keyboard.Modifiers)) e.Handled = true;
            return;
        }
        if (main.Demo.Active) { main.Demo.Stop(); e.Handled = true; return; }
        if (e.IsRepeat) { e.Handled = true; return; }
        if (!main.Desktop.CancelCommand.CanExecute(null)) return;
        e.Handled = true;
        Mouse.Capture(null);
        main.Desktop.CancelCommand.Execute(null);
    }

    private void PageChanged(object sender, DataTransferEventArgs e)
    {
        if (e.Property != ContentControl.ContentProperty || sender is not ContentControl page ||
            TryFindResource("MotionEnabled") is not true) return;
        var duration = TimeSpan.FromMilliseconds(215);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        page.BeginAnimation(OpacityProperty, new DoubleAnimation(.55, 1, duration)
            { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        var slide = new System.Windows.Media.TranslateTransform();
        page.RenderTransform = slide;
        slide.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            new DoubleAnimation(9, 0, duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
    }
}
