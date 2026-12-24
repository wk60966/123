using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class SnowCanvas : FrameworkElement
{
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(SnowCanvas),
        new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty IntensityProperty = DependencyProperty.Register(
        nameof(Intensity),
        typeof(int),
        typeof(SnowCanvas),
        new PropertyMetadata(2));

    public static readonly DependencyProperty IsPausedProperty = DependencyProperty.Register(
        nameof(IsPaused),
        typeof(bool),
        typeof(SnowCanvas),
        new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty FrameRateProperty = DependencyProperty.Register(
        nameof(FrameRate),
        typeof(int),
        typeof(SnowCanvas),
        new PropertyMetadata(30));

    public static readonly DependencyProperty WindProperty = DependencyProperty.Register(
        nameof(Wind),
        typeof(double),
        typeof(SnowCanvas),
        new PropertyMetadata(0.0));

    public static readonly DependencyProperty SizeScaleProperty = DependencyProperty.Register(
        nameof(SizeScale),
        typeof(double),
        typeof(SnowCanvas),
        new PropertyMetadata(1.0));

    private const double MaxWindPixelsPerSecond = 90.0;

    private static readonly Brush[] LayerBrushes = CreateBrushes();

    private static readonly Brush Near = FocusBrush();
    private static Brush FocusBrush()
    {
        var brush = new RadialGradientBrush(Color.FromArgb(180, 255, 255, 255), Color.FromArgb(0, 245, 251, 255));
        brush.Freeze();
        return brush;
    }

    private readonly Rendering.AdaptiveRate _adaptive = new();
    private Rendering.SnowDrift? _drift;
    public int Limit { get; private set; }
    private readonly SnowEngine _engine = new();
    private readonly Rendering.FramePacer _pacer = new();
    private bool _subscribed;
    internal bool IsRendering => _subscribed;
    public long Frames { get; private set; }
    public int Count => _engine.Count;

    public SnowCanvas()
    {
        IsHitTestVisible = false;
        IsVisibleChanged += VisibilityChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public int Intensity
    {
        get => (int)GetValue(IntensityProperty);
        set => SetValue(IntensityProperty, value);
    }

    public bool IsPaused
    {
        get => (bool)GetValue(IsPausedProperty);
        set => SetValue(IsPausedProperty, value);
    }

    public int FrameRate
    {
        get => (int)GetValue(FrameRateProperty);
        set => SetValue(FrameRateProperty, value);
    }

    public double Wind
    {
        get => (double)GetValue(WindProperty);
        set => SetValue(WindProperty, value);
    }

    public double SizeScale
    {
        get => (double)GetValue(SizeScaleProperty);
        set => SetValue(SizeScaleProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (!IsActive)
        {
            return;
        }

        _drift?.Paint(drawingContext,LayerBrushes[1]);
        var count = _engine.Count;
        var scale = Math.Clamp(SizeScale, 0.5, 2.0);
        for (var i = 0; i < count; i++)
        {
            ref readonly var flake = ref _engine[i];
            if (flake.Layer == 2 && i % 4 == 0)
            {
                var radius = flake.Radius * scale * 2.5;
                drawingContext.DrawEllipse(Near, null, new Point(flake.X, flake.Y), radius, radius);
                continue;
            }
            drawingContext.DrawEllipse(
                LayerBrushes[flake.Layer],
                null,
                new Point(flake.X, flake.Y),
                flake.Radius * scale,
                flake.Radius * scale);
        }
    }

    internal void Pose()
    {
        if (!IsActive || ActualWidth <= 0 || ActualHeight <= 0) return;
        _engine.SetCount(SnowEngine.ParticleCountFor(Intensity), ActualWidth, ActualHeight);
        InvalidateVisual();
    }

    private static Brush[] CreateBrushes()
    {
        var alphas = new byte[] { 110, 170, 230 };
        var brushes = new Brush[alphas.Length];
        for (var i = 0; i < alphas.Length; i++)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alphas[i], 255, 255, 255));
            brush.Freeze();
            brushes[i] = brush;
        }

        return brushes;
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SnowCanvas)d).UpdateSubscription();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => UpdateSubscription();

    private void OnUnloaded(object sender, RoutedEventArgs e) => UpdateSubscription();

    private void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateSubscription();

    private void UpdateSubscription()
    {
        var shouldRun = IsLoaded && IsVisible && IsActive && !IsPaused;
        if (!shouldRun) Limit = 0;

        if (shouldRun && !_subscribed)
        {
            _pacer.Reset();
            _adaptive.Reset();
            CompositionTarget.Rendering += OnRendering;
            _subscribed = true;
        }
        else if (!shouldRun && _subscribed)
        {
            CompositionTarget.Rendering -= OnRendering;
            _subscribed = false;
        }

        if (!IsActive || !IsLoaded || !IsVisible)
        {
            Limit = 0;
            _engine.Clear();
            _drift = null;
            InvalidateVisual();
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs args)
        {
            return;
        }

        var scene = DataContext as ViewModels.SceneViewModel;
        var options = scene?.Plan?.Options;
        Limit = _adaptive.Sample(args.RenderingTime.TotalSeconds,FrameRate,options?.Adaptive == true);
        if (!_pacer.TryAdvance(args.RenderingTime, Limit, out var elapsed)) return;

        var width = ActualWidth;
        var height = ActualHeight;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        Frames++;
        Rendering.RenderCounters.Snow();
        _engine.SetCount(SnowEngine.ParticleCountFor(Intensity), width, height);
        if (scene != null && options != null && (options.Gusts || options.Banks))
        {
            _drift ??= new Rendering.SnowDrift();
            var p = options.Gusts ? Rendering.FramePointer.Inside(this, args.RenderingTime) : null;
            _drift.Prepare(width,height,scene,elapsed,p);
        }
        else _drift = null;
        _engine.Update(elapsed, width, height, Math.Clamp(Wind, -1.0, 1.0) * MaxWindPixelsPerSecond, _drift);
        InvalidateVisual();
    }
}
