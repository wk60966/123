using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class FrostPane : FrameworkElement
{
    public static readonly DependencyProperty FallbackProperty = DependencyProperty.Register(
        nameof(Fallback), typeof(Brush), typeof(FrostPane),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush? Fallback { get => (Brush?)GetValue(FallbackProperty); set => SetValue(FallbackProperty, value); }

    private SceneView? _view;
    private SceneViewModel? _scene;
    public FrostPane()
    {
        Loaded += (_, _) => Connect();
        Unloaded += (_, _) => Disconnect();
        IsVisibleChanged += (_, _) => { if (IsVisible && IsLoaded) Connect(); else Disconnect(); };
    }

    private void Connect()
    {
        Disconnect();
        if (!IsVisible) return;
        DependencyObject? parent = this;
        while (parent != null && parent is not SceneView) parent = VisualTreeHelper.GetParent(parent);
        if (parent is not SceneView { DataContext: SceneViewModel scene } view) return;
        _view = view;
        _scene = scene;
        _view.SizeChanged += Resized;
        _scene.PropertyChanged += SceneChanged;
        InvalidateVisual();
    }

    private void Resized(object sender, SizeChangedEventArgs e) => InvalidateVisual();
    private void SceneChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SceneViewModel.Plan)) InvalidateVisual();
    }

    private void Disconnect()
    {
        if (_view != null) _view.SizeChanged -= Resized;
        if (_scene != null) _scene.PropertyChanged -= SceneChanged;
        _scene = null;
        _view = null;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        Brush? brush = Fallback;
        if (_scene?.Plan is { Options.LiveGlass: true, Source: not null, CanMove: true } &&
            _view is { ActualWidth: > 0, ActualHeight: > 0 } view && DataContext is WidgetViewModel w)
        {
            var zoom = Math.Min(view.ActualWidth / 1280, view.ActualHeight / 720);
            brush = new VisualBrush(view.BackgroundLayers)
            {
                AutoLayoutContent = false,
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect((view.ActualWidth - zoom * 1280) / 2 + zoom * (w.X + 4),
                    (view.ActualHeight - zoom * 720) / 2 + zoom * (w.Y + 4),
                    zoom * (w.Width - 8), zoom * (w.Height - 8)),
                Stretch = Stretch.Fill
            };
        }
        dc.DrawRoundedRectangle(brush, null, new Rect(RenderSize), 20, 20);
    }
}
