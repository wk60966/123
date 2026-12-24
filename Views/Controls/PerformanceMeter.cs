using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class PerformanceMeter : FrameworkElement
{
    private readonly FrameSampler _sampler = new();
    private readonly Queue<(double Fps,double Ram)> _samples = new();
    private readonly Brush _panel = new SolidColorBrush(Color.FromArgb(224,9,22,36));
    private readonly Pen _mint = new(Brushes.Aquamarine,2);
    private readonly Pen _amber = new(Brushes.Wheat,2);
    private bool _on;
    private string _summary = "Измерение кадров WPF…";

    public PerformanceMeter()
    {
        Loaded += (_,_) => Toggle(IsVisible);
        IsVisibleChanged += (_,_) => Toggle(IsLoaded && IsVisible);
        Unloaded += (_,_) => Toggle(false);
        IsHitTestVisible = false;
    }
    private void Toggle(bool active)
    {
        if (_on == active) return;
        _on = active;
        _sampler.Reset();
        _samples.Clear();
        _summary = "Измерение кадров WPF…";
        if (active) CompositionTarget.Rendering += Sample;
        else CompositionTarget.Rendering -= Sample;
        InvalidateVisual();
    }
    private void Sample(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs frame || _sampler.Observe(frame.RenderingTime.TotalSeconds) is not { } m) return;
        double ram = Environment.WorkingSet/1048576d;
        _samples.Enqueue((m.Fps,ram));
        if (_samples.Count > 42) _samples.Dequeue();
        _summary = $"WPF   {m.Fps:0} FPS     p95   {m.P95:0.0} мс     RAM   {ram:0} МБ";
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRoundedRectangle(_panel,null,new Rect(RenderSize),14,14);
        var label = new FormattedText(_summary,CultureInfo.CurrentCulture,System.Windows.FlowDirection.LeftToRight,
            new Typeface("Segoe UI"),16,Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(label,new Point(14,8));
        if (_samples.Count < 2) return;
        var peak = Math.Max(1,_samples.Max(x => x.Ram));
        int i = 0;
        Point prevF = default, prevR = default;
        foreach (var s in _samples)
        {
            var x = 14+(ActualWidth-28)*i/41;
            var f = new Point(x,70-33*Math.Min(s.Fps/144,1));
            var r = new Point(x,70-33*s.Ram/peak);
            if (i++ > 0) { dc.DrawLine(_mint,prevF,f); dc.DrawLine(_amber,prevR,r); }
            prevF = f; prevR = r;
        }
    }
}
