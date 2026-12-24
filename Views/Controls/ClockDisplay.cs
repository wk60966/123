using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class ClockDisplay : FrameworkElement
{
    public static readonly DependencyProperty ReadingProperty = DependencyProperty.Register(
        nameof(Reading), typeof(string), typeof(ClockDisplay),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));
    public string Reading
    {
        get => (string)GetValue(ReadingProperty);
        set => SetValue(ReadingProperty, value);
    }

    private static readonly DependencyProperty TurnProperty = DependencyProperty.Register(
        "Turn", typeof(double), typeof(ClockDisplay), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    private readonly Rendering.FramePacer _pacer = new();
    private bool _subscribed;
    private Rendering.DialArtwork? _dial;
    private void SyncSweep()
    {
        bool run = IsLoaded && IsVisible && _widget is { AnimateClock: true, WithSeconds: true } item &&
            item.FaceIndex == (int)ClockFace.Dial && SystemParameters.ClientAreaAnimation;
        if (_subscribed == run) return;
        _subscribed = run;
        _pacer.Reset();
        if (run) CompositionTarget.Rendering += Sweep;
        else CompositionTarget.Rendering -= Sweep;
    }
    private void Sweep(object? sender, EventArgs e)
    {
        if (_widget is not { AnimateClock: true } item) { SyncSweep(); return; }
        if (e is RenderingEventArgs frame && _pacer.TryAdvance(frame.RenderingTime,item.ClockRate,out _)) InvalidateVisual();
    }
    private string _last = "";
    private string[] _previous = [];
    private WidgetViewModel? _widget;
    public ClockDisplay()
    {
        IsVisibleChanged += (_,_) => SyncSweep();
        Loaded += (_, _) => Connect(DataContext as WidgetViewModel);
        DataContextChanged += (_, e) => { _dial = null; if (IsLoaded) Connect(e.NewValue as WidgetViewModel); };
        Unloaded += (_, _) => Connect(null);
    }
    private void Connect(WidgetViewModel? item)
    {
        _dial = null;
        _previous = [];
        if (_widget != null) _widget.PropertyChanged -= Changed;
        BeginAnimation(TurnProperty, null);
        _last = item?.DisplayText ?? "";
        _widget = item?.IsClock == true ? item : null;
        if (_widget != null) _widget.PropertyChanged += Changed;
        SyncSweep();
        InvalidateVisual();
    }
    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName is nameof(WidgetViewModel.Ink) or nameof(WidgetViewModel.FaceIndex))
            _dial = null;
        if (_widget is { } w && _last != w.DisplayText)
        {
            if (_last.Length > 0 && w.AnimateClock && IsVisible && w.FaceIndex == (int)ClockFace.Flip &&
                SystemParameters.ClientAreaAnimation)
            {
                _previous = _last.Split(':');
                BeginAnimation(TurnProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
                {
                    FillBehavior = FillBehavior.Stop
                });
            }
            _last = w.DisplayText;
        }
        SyncSweep();
        InvalidateVisual();
    }
    private void PaintDigits(DrawingContext dc, WidgetViewModel widget, string reading)
    {
        var ink = widget.Ink;
        var face = new Typeface(new FontFamily(widget.Font), FontStyles.Normal,
            FontWeights.SemiBold, FontStretches.Normal, new FontFamily("Segoe UI"));
        var line = new FormattedText(reading, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            face, widget.Size, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        var digits = line.BuildGeometry(new Point());
        var bounds = digits.Bounds;
        var extent = new Rect(0, 0, line.Width, line.Height);
        extent.Union(bounds);
        if (extent.Width <= 0 || extent.Height <= 0) return;
        var scale = Math.Min(1, Math.Min((ActualWidth - 4) / extent.Width, (ActualHeight - 4) / extent.Height));
        var origin = new Point((ActualWidth - extent.Width * scale) / 2 - extent.X * scale,
            (ActualHeight - extent.Height * scale) / 2 - extent.Y * scale);
        dc.PushTransform(new TranslateTransform(origin.X, origin.Y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        if (bounds.IsEmpty)
        {
            dc.DrawText(line, new Point());
        }
        else
        {
            if (widget.Halo is { } halo)
            {
                var shade = new SolidColorBrush(halo.Color);
                shade.Freeze();
                dc.PushTransform(new TranslateTransform(0, halo.ShadowDepth));
                for (int i = 3; i >= 1; i--)
                {
                    var pen = new Pen(shade, halo.BlurRadius * i / 3) { LineJoin = PenLineJoin.Round };
                    dc.PushOpacity(halo.Opacity * (4 - i) / 7);
                    dc.DrawGeometry(shade, pen, digits);
                    dc.Pop();
                }
                dc.Pop();
            }
            dc.DrawGeometry(ink, null, digits);
        }
        dc.Pop();
        dc.Pop();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if ((_widget ?? DataContext as WidgetViewModel) is not { IsClock: true } w || ActualHeight < 6 || ActualWidth < 16) return;
        var reading = string.IsNullOrEmpty(Reading) ? w.DisplayText : Reading;
        if (string.IsNullOrWhiteSpace(reading)) return;
        if (w.FaceIndex == (int)ClockFace.Digital)
        {
            PaintDigits(dc, w, reading);
            return;
        }
        if (w.FaceIndex == (int)ClockFace.Dial)
        {
            if (_dial == null || _dial.Size != RenderSize)
                _dial = new Rendering.DialArtwork(RenderSize, w.Ink);
            _dial.Draw(dc, _subscribed ? DateTime.Now : w.Instant, w.WithSeconds);
            Rendering.RenderCounters.Dial();
            return;
        }
        var ink = w.Ink;
        var flip = w.FaceIndex == (int)ClockFace.Flip;
        var face = new Typeface(new FontFamily(w.Font), FontStyles.Normal,
            flip ? FontWeights.SemiBold : FontWeights.Light, FontStretches.Normal);
        var words = flip ? reading.Split(':') : new[] { reading };
        var cell = ActualWidth / words.Length;
        for (int i = 0; i < words.Length; i++)
        {
            var phase = (double)GetValue(TurnProperty);
            var turning = flip && phase < 1 && i < _previous.Length && _previous[i] != words[i];
            var displayed = turning && phase < .5 ? _previous[i] : words[i];
            var text = new FormattedText(displayed, CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight,
                face, w.Size, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var scale = Math.Min(1, Math.Min((cell * .92) / Math.Max(1, text.Width), ActualHeight * .93 / text.Height));
            var cx = cell * (i + .5);
            var cy = ActualHeight / 2;
            if (flip)
            {
                dc.PushOpacity(.16);
                dc.DrawRoundedRectangle(ink, null, new Rect(cell * i + 2, 2, cell - 4, ActualHeight - 4), 12, 12);
                dc.Pop();
            }
            dc.PushTransform(new TranslateTransform(cx, cy));
            dc.PushTransform(new ScaleTransform(scale, scale * (turning ? Math.Abs(Math.Cos(phase * Math.PI)) : 1)));
            var origin = new Point(-text.Width / 2, -text.Height / 2);
            if (w.FaceIndex == (int)ClockFace.Neon)
            {
                var outline = text.BuildGeometry(origin);
                dc.PushOpacity(.20);
                dc.DrawGeometry(null,new Pen(ink,Math.Max(2,w.Size*.065)),outline);
                dc.Pop();
                dc.DrawGeometry(ink,new Pen(Brushes.White,Math.Max(.45,w.Size*.009)),outline);
            }
            else dc.DrawText(text, origin);
            dc.Pop();
            dc.Pop();
            if (flip) dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(150, 15, 23, 38)), 2),
                new Point(cell * i + 2, cy), new Point(cell * (i + 1) - 2, cy));
        }
    }
}
