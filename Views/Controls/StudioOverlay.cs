using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class StudioOverlay : FrameworkElement
{
    private readonly Pen _grid = new(new SolidColorBrush(Color.FromArgb(83,188,230,255)),.85);
    private readonly Pen _line = new(new SolidColorBrush(Color.FromArgb(212,255,194,112)),1.6) { DashStyle = DashStyles.Dash };
    private readonly Brush _zone = new SolidColorBrush(Color.FromArgb(48,255,177,76));
    private readonly Brush _problem = new SolidColorBrush(Color.FromArgb(36,255,80,89));
    private SceneViewModel? _vm;
    public StudioOverlay()
    {
        IsHitTestVisible = false;
        Loaded += (_,_) => Attach(DataContext as SceneViewModel);
        Unloaded += (_,_) => Attach(null);
        DataContextChanged += (_,e) => { if (IsLoaded) Attach(e.NewValue as SceneViewModel); };
    }
    private void Attach(SceneViewModel? scene)
    {
        if (_vm != null)
        {
            _vm.PropertyChanged -= Changes;
            _vm.Changed -= Repaint;
            _vm.Widgets.CollectionChanged -= Collection;
        }
        _vm = scene?.IsEditable == true ? scene : null;
        if (_vm != null)
        {
            _vm.PropertyChanged += Changes;
            _vm.Changed += Repaint;
            _vm.Widgets.CollectionChanged += Collection;
        }
        InvalidateVisual();
    }
    private void Collection(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => Repaint();
    private void Repaint(WidgetViewModel? item = null) { if (_vm?.Warnings == true) InvalidateVisual(); }
    private void Changes(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(SceneViewModel.GridSnap) or nameof(SceneViewModel.GridIndex) or nameof(SceneViewModel.Warnings))
            InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if (_vm is not { } vm) return;
        if (vm.GridSnap)
        {
            for (int x=vm.GridUnit;x<1280;x+=vm.GridUnit) dc.DrawLine(_grid,new Point(x,0),new Point(x,720));
            for (int y=vm.GridUnit;y<720;y+=vm.GridUnit) dc.DrawLine(_grid,new Point(0,y),new Point(1280,y));
        }
        if (!vm.Warnings) return;
        dc.DrawRectangle(_zone,null,new Rect(0,0,96,668));
        dc.DrawRectangle(_zone,null,new Rect(0,668,1280,52));
        dc.DrawLine(_line,new Point(96,0),new Point(96,668));
        dc.DrawLine(_line,new Point(0,668),new Point(1280,668));
        var boxes = vm.Widgets.Where(w => w.Rendered && w.IsText)
            .Select(w => new LayerBox(w.X,w.Y,w.Width,w.Height)).ToArray();
        for (int i=0;i<boxes.Length;i++)
        {
            var a = boxes[i];
            bool warn = StudioGeometry.InMargin(a);
            for (int j=0;j<boxes.Length && !warn;j++)
                if (i!=j && StudioGeometry.Intersects(a,boxes[j])) warn=true;
            if (warn) dc.DrawRoundedRectangle(_problem,_line,new Rect(a.X,a.Y,a.Width,a.Height),10,10);
        }
    }
}
