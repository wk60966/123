using System.Windows;
using System.Windows.Controls;

namespace NovogodniyRabochiyStol.Views;

public partial class SettingsView : UserControl
{
    private void OpenPerformance(object sender, RoutedEventArgs e) => PerformanceWindow.Open(this);

    private void OpenCopies(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } owner) RecoveryWindow.Open(owner);
    }

    public SettingsView()
    {
        InitializeComponent();
    }
}
