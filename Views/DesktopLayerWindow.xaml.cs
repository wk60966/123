using System.Windows;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

public partial class DesktopLayerWindow : Window
{
    private readonly DesktopHost _host;

    internal DesktopLayerWindow(SceneViewModel scene, HostPlan plan, DisplayArea screen)
    {
        InitializeComponent();
        DataContext = scene;
        _host = new DesktopHost(this, plan, screen);
    }



    public bool TryAttachToDesktop(out string error) => _host.TryAttach(out error);

    public void RefreshBounds() => _host.UpdateBounds();

    public bool EnsureHealthy() => _host.EnsureHealthy();

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        _host.UpdateBounds();
    }

    protected override void OnClosed(EventArgs e)
    {
        _host.Dispose();

        DataContext = null;
        base.OnClosed(e);
    }
}
