using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Views;

public partial class SceneView : UserControl
{
    private Canvas? _canvas;
    private Point _grab;
    private int _size;
    private SceneViewModel? _session;
    private (WidgetViewModel Item, double X, double Y)[] _group = [];
    public SceneView() => InitializeComponent();

    private void BeginMove(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not SceneViewModel { IsEditable: true } scene ||
            sender is not Grid { DataContext: WidgetViewModel item } element) return;
        scene.Mark(item, Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
        if (!item.Marked || !item.CanDrag) return;
        DependencyObject? parent = element;
        while (parent != null && parent is not Canvas) parent = VisualTreeHelper.GetParent(parent);
        if (parent is not Canvas canvas || !element.CaptureMouse()) return;
        _canvas = canvas;
        _grab = e.GetPosition(canvas);
        _group = scene.Widgets.Where(w => w.Marked && w.CanDrag && w.Rendered)
            .Select(w => (w, w.X, w.Y)).ToArray();
        _session = scene;
        scene.BeginGesture();
        e.Handled = true;
    }

    private void ContinueMove(object sender, MouseEventArgs e)
    {
        if (_canvas == null || _session == null || _group.Length == 0 || sender is not Grid { IsMouseCaptured: true } grid) return;
        if (e.LeftButton != MouseButtonState.Pressed) { grid.ReleaseMouseCapture(); return; }
        var delta = e.GetPosition(_canvas) - _grab;
        if (delta.LengthSquared < 1 && _group.All(w => w.X == w.Item.X && w.Y == w.Item.Y)) return;
        var left = _group.Min(w => w.X);
        var right = _group.Max(w => w.X + w.Item.Width);
        var top = _group.Min(w => w.Y);
        var bottom = _group.Max(w => w.Y + w.Item.Height);
        HideGuides();
        bool bypass = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (_session.GridSnap && !bypass)
        {
            delta.X = StudioGeometry.Snap(left,right,delta.X,1280,_session.GridUnit);
            delta.Y = StudioGeometry.Snap(top,bottom,delta.Y,720,_session.GridUnit);
        }
        if (_session.Snap && !bypass)
        {
            var others = _session.Widgets.Where(w => w.Rendered && !w.Marked).ToArray();
            delta.X = Snap(left, right, delta.X, others.SelectMany(w => new[] { w.X, w.X + w.Width / 2, w.X + w.Width })
                .Prepend(640).Append(0).Append(1280), VerticalGuide, true);
            delta.Y = Snap(top, bottom, delta.Y, others.SelectMany(w => new[] { w.Y, w.Y + w.Height / 2, w.Y + w.Height })
                .Prepend(360).Append(0).Append(720), HorizontalGuide, false);
        }
        delta.X = Math.Clamp(delta.X, -left, Math.Max(-left, 1280 - right));
        delta.Y = Math.Clamp(delta.Y, -top, Math.Max(-top, 720 - bottom));
        Coordinates.Visibility = Visibility.Visible;
        Canvas.SetLeft(Coordinates, Math.Clamp(left + delta.X, 6, 1050));
        Canvas.SetTop(Coordinates, top + delta.Y > 52 ? top + delta.Y - 48 : Math.Min(668, bottom + delta.Y + 10));
        PositionReadout.Text = $"X {left + delta.X:0}   Y {top + delta.Y:0}";
        foreach (var w in _group) w.Item.Move(w.X + delta.X, w.Y + delta.Y);
        e.Handled = true;
    }

    private static double Snap(double start, double end, double offset, IEnumerable<double> targets,
        FrameworkElement guide, bool horizontal)
    {
        var (result, line) = SmartGuides.Align(start, end, offset, horizontal ? 1280 : 720, targets);
        if (line is double position)
        {
            guide.Visibility = Visibility.Visible;
            if (horizontal) Canvas.SetLeft(guide, position); else Canvas.SetTop(guide, position);
        }
        return result;
    }

    private void HideGuides() => Coordinates.Visibility = VerticalGuide.Visibility = HorizontalGuide.Visibility = Visibility.Collapsed;

    private void EndMove(object sender, MouseButtonEventArgs e)
    {
        if (sender is Grid { IsMouseCaptured: true } grid) grid.ReleaseMouseCapture();
    }

    private void LostCapture(object sender, MouseEventArgs e)
    {
        if (_canvas == null) return;
        _canvas = null;
        _group = [];
        HideGuides();
        Finish();
    }

    private void BeginSize(object sender, DragStartedEventArgs e)
    {
        if (sender is not Thumb { DataContext: WidgetViewModel item } || DataContext is not SceneViewModel scene) return;
        _session = scene;
        _grab = Mouse.GetPosition(Design);
        _size = item.Size;
        scene.BeginGesture();
    }

    private void ResizeItem(object sender, DragDeltaEventArgs e)
    {
        if (_session == null || sender is not Thumb { DataContext: WidgetViewModel item }) return;
        var delta = Mouse.GetPosition(Design) - _grab;
        var relative = Math.Abs(delta.X) > Math.Abs(delta.Y) ? delta.X / item.Width : delta.Y / item.Height;
        item.Size = Math.Clamp(_size + (int)Math.Round(relative * item.Size), item.MinSize, item.MaxSize);
    }

    private void FinishSize(object sender, DragCompletedEventArgs e) => Finish();
    private void Finish()
    {
        _session?.EndGesture();
        _session = null;
    }
}
