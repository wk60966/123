using System.Windows;
using System.Windows.Controls;

namespace NovogodniyRabochiyStol.Views;

public partial class ShellBar : UserControl
{
    public ShellBar() => InitializeComponent();
    private void OpenDiamond(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } owner) DiamondWindow.Open(owner);
    }
    private void Report(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not { } owner || DataContext is not ViewModels.MainViewModel main) return;
        try
        {
            var album = new ReportWindow(owner,main.ReportDirectory);
            album.ShowDialog();
            main.ReportDirectory = album.DirectoryName;
        }
        catch (Exception ex) { MessageBox.Show(owner,ex.Message,"Снимки для отчёта"); }
    }

    private void CloseShell(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
    private void Minimize(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } host) host.WindowState = WindowState.Minimized;
    }
    private void Maximize(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } host)
            host.WindowState = host.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
}
