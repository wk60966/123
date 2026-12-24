using System.Windows;
using System.Windows.Input;

namespace NovogodniyRabochiyStol.Views;

public partial class CompactWindow : Window
{
    public CompactWindow()
    {
        InitializeComponent();
        var work = SystemParameters.WorkArea;
        MinHeight = Math.Min(MinHeight, work.Height);
        MinWidth = Math.Min(MinWidth, work.Width);
        Height = Math.Min(Height, work.Height);
        Width = Math.Min(Width, work.Width);
        Helpers.ShellLayout.Attach(this, ShellBody, true);
    }

    private void OpenPerformance(object sender, RoutedEventArgs e) => PerformanceWindow.Open(this);

    private void OpenCopies(object sender, RoutedEventArgs e) => RecoveryWindow.Open(this);

    private void OpenReadiness(object sender, RoutedEventArgs e) => ReadinessWindow.Open(this);

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        MainWindow.HandleEscape(this, e);
        if (!e.Handled) base.OnPreviewKeyDown(e);
    }
}
