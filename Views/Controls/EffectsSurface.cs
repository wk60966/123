using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Modules;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class EffectsSurface : Grid
{
    public static readonly DependencyProperty PlanProperty = DependencyProperty.Register(
        nameof(Plan), typeof(ScenePlan), typeof(EffectsSurface),
        new PropertyMetadata(null, (obj, _) => ((EffectsSurface)obj).Rebuild()));
    public static readonly DependencyProperty IsPausedProperty = DependencyProperty.Register(
        nameof(IsPaused), typeof(bool), typeof(EffectsSurface),
        new PropertyMetadata(false, (obj, _) => ((EffectsSurface)obj).Sync()));

    public ScenePlan? Plan { get => (ScenePlan?)GetValue(PlanProperty); set => SetValue(PlanProperty, value); }
    public bool IsPaused { get => (bool)GetValue(IsPausedProperty); set => SetValue(IsPausedProperty, value); }

    private readonly Grid _blur = new();
    private readonly Grid _color = new() { ClipToBounds = true };
    private readonly Image _previous = new() { Stretch = Stretch.UniformToFill };
    private readonly Image _image = new() { Stretch = Stretch.UniformToFill };
    public static readonly DependencyProperty PulseActiveProperty = DependencyProperty.Register(
        nameof(PulseActive), typeof(bool), typeof(EffectsSurface),
        new PropertyMetadata(false, (sender, _) => ((EffectsSurface)sender).SyncPulse()));
    public bool PulseActive { get => (bool)GetValue(PulseActiveProperty); set => SetValue(PulseActiveProperty, value); }

    private readonly Atmosphere _air = new();
    private readonly CrystalFrame _crystals = new();
    private double _pulse;
    private readonly ForestLight _forest = new();
    private readonly TranslateTransform _trees = new();
    private readonly TranslateTransform _distance = new();
    private readonly WinterSky _sky = new();
    private readonly Garland _lights = new();
    private readonly TranslateTransform _back = new();
    private readonly TranslateTransform _front = new();
    private readonly AdaptiveRate _adaptive = new();
    private static bool InteractiveFrost(ScenePlan p) => p.CanMove && (p.Options.Mist || (p.Options.Thaw && p.FrostLevel > 0));
    private readonly FramePacer _pacer = new();
    private readonly VideoWallpaper _video;
    private CancellationTokenSource? _work;
    private BitmapSource? _displayed;
    private (int Brightness, int Contrast, int Saturation, bool Enabled, bool Software, bool Still)? _lastColor;
    private bool _hooked;
    private bool _pendingColor;
    internal bool IsRendering => _hooked;
    internal bool IsProcessing => _work != null;
    private double _fade;
    private double _x, _y;

    public EffectsSurface()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        Children.Add(_blur);
        _blur.RenderTransform = _back;
        _blur.Children.Add(_color);
        _color.Children.Add(_previous);
        _color.Children.Add(_image);
        _video = new VideoWallpaper(_color, text => Plan?.VideoStatus?.Invoke(text));
        Children.Add(_sky);
        _sky.RenderTransform = _distance;
        _forest.RenderTransform = _trees;
        Children.Add(_forest);
        Children.Add(_air);
        Children.Add(_crystals);
        _crystals.SetLevel(0);
        Children.Add(_lights);
        _lights.RenderTransform = _front;
        _lights.Visibility = Visibility.Collapsed;
        Loaded += (_, _) => Rebuild();
        Unloaded += (_, _) => { CancelWork(); Detach(); _video.Dispose(); FinishFade(); };
        IsVisibleChanged += (_, _) => Sync();
        SizeChanged += (_, _) => AdjustBounds();
    }

    private void AdjustBounds()
    {
        if (Plan is not { } p) return;
        var radius = p.Options.ColorEnabled ? p.Options.Blur : 0;
        var distance = p.TracksPointer ? p.Options.Depth * ActualWidth / 1280 : 0;
        _blur.Margin = new Thickness(-Math.Ceiling(distance + radius * 1.5));
    }

    private void CancelWork()
    {
        _work?.Cancel();
        _work = null;
    }

    private void Rebuild()
    {
        CancelWork();
        _pendingColor = false;
        _sky.Configure(Plan);
        _forest.Configure(Plan);
        _air.Configure(Plan);
        _crystals.Mist = Plan?.Options.Mist == true;
        _crystals.SetLevel(_crystals.Mist ? Math.Max(.42,Plan?.FrostLevel ?? 0) : Plan?.FrostLevel ?? 0);
        if (Plan is not { } current || !InteractiveFrost(current)) _crystals.Restore();
        if (Plan is not { } p)
        {
            _lastColor = null;
            _displayed = null;
            _image.Source = null;
            _lights.Visibility = Visibility.Collapsed;
            _video.Dispose();
            FinishFade();
            Detach();
            return;
        }
        var options = p.Options;
        _lights.Configure(options);
        if (!options.Toys && DataContext is ViewModels.SceneViewModel ornaments)
            foreach (var item in ornaments.Widgets) item.Spin.Angle = 0;
        if (!p.TracksPointer)
        {
            ResetDepth();
        }
        AdjustBounds();
        _blur.Effect = options.ColorEnabled && options.Blur > 0
            ? new BlurEffect { Radius = options.Blur, KernelType = KernelType.Gaussian } : null;
        if (!options.Fade || !p.CanMove) FinishFade();
        var color = (options.Brightness, options.Contrast, options.Saturation, options.ColorEnabled, options.SoftwareColor, p.Still);
        if (ReferenceEquals(p.Source, _displayed) && _lastColor is { } cached && cached == color)
        {
            Sync();
            return;
        }
        var correct = ColorProcessor.Required(options) && p.Source != null;
        var shader = correct && !p.Still ? ColorShader.TryCreate(options) : null;
        _color.Effect = shader;
        if (!correct || shader != null)
        {
            Present(p.Source, p);
            p.ColorStatus?.Invoke(shader == null ? "Исходный цвет" : "Шейдер WPF · автоматический режим");
        }
        else if (p.Still)
        {
            Present(ColorProcessor.Apply(p.Source!, options), p);
        }
        else if (IsLoaded)
        {
            p.ColorStatus?.Invoke(p.PlaysVideo ? "CPU · цвет только для фото" : "Цвет · резервный режим CPU");
            if (_image.Source == null) _image.Source = p.Source;
            _pendingColor = true;
        }
        Sync();
    }

    private async Task ProcessAsync(ScenePlan plan, CancellationTokenSource work)
    {
        try
        {
            var token = work.Token;
            await Task.Delay(85, token);
            var result = await ColorProcessor.PreviewAsync(plan.Source!, plan.Options, token);
            if (!token.IsCancellationRequested && ReferenceEquals(plan, Plan)) Present(result, plan);
        }
        catch (OperationCanceledException) when (work.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Trace.TraceWarning("Ошибка обработки фона: " + ex.Message);
            if (ReferenceEquals(work, _work))
            {
                Present(plan.Source, plan);
                plan.ColorStatus?.Invoke("Цвет недоступен. Показан оригинал.");
            }
        }
        finally
        {
            if (ReferenceEquals(work, _work)) _work = null;
            work.Dispose();
        }
    }

    private void Present(BitmapSource? image, ScenePlan plan)
    {
        if (plan.CanMove && plan.Options.Fade && !IsPaused && IsLoaded && IsVisible &&
            _displayed != null && image != null && !ReferenceEquals(_displayed, plan.Source))
        {
            _previous.Source = _image.Source;
            _fade = 0;
            _image.Opacity = 0;
        }
        else if (image == null || !plan.Options.Fade) FinishFade();
        var options = plan.Options;
        _lastColor = (options.Brightness, options.Contrast, options.Saturation, options.ColorEnabled, options.SoftwareColor, plan.Still);
        _displayed = plan.Source;
        _image.Source = image;
        SyncFrames();
    }

    private void FinishFade()
    {
        _previous.Source = null;
        _image.Opacity = 1;
    }

    private void Sync()
    {
        if (Plan is not { } plan || !IsLoaded) { Detach(); return; }
        if ((!IsVisible || IsPaused) && _work != null)
        {
            _pendingColor = true;
            CancelWork();
        }
        if (!IsVisible)
        {
            _video.Dispose();
            FinishFade();
            Detach();
            return;
        }
        if (_pendingColor && !IsPaused && plan.Source != null)
        {
            _pendingColor = false;
            _work = new CancellationTokenSource();
            _ = ProcessAsync(plan, _work);
        }
        _video.Show(plan.PlaysVideo ? plan.Options.VideoPath : "", IsPaused);
        if (!plan.PlaysVideo) plan.VideoStatus?.Invoke(plan.Options.Video ? "Отключено в режиме покоя" : "");
        if (IsPaused) { FinishFade(); _air.ClearTrail(); }
        SyncFrames();
    }

    private void SyncPulse()
    {
        if (!PulseActive)
        {
            _pulse = 0;
            _air.Advance(0, 0);
            if (Plan?.Options.Garland == true) _lights.Advance(0, _air.Warmth);
        }
        SyncFrames();
    }

    private void SyncFrames()
    {
        if (Plan is not { } p || !IsLoaded || !IsVisible || IsPaused ||
            !((p.CanMove && (p.Forest || p.Options.Toys)) || InteractiveFrost(p) || p.PointerTrail || _air.Transitioning || (PulseActive && p.CanMove) || p.AnimatesSky || p.AnimatesLights || p.TracksPointer || _previous.Source != null)) { Detach(); return; }
        if (_hooked) return;
        _hooked = true;
        _pacer.Reset();
        _adaptive.Reset();
        CompositionTarget.Rendering += RenderFrame;
    }

    private void Detach()
    {
        ResetDepth();
        if (DataContext is ViewModels.SceneViewModel scene)
            foreach (var item in scene.Widgets) item.Spin.Angle=0;
        _air.ClearTrail();
        _crystals.Restore();
        if (!_hooked) return;
        CompositionTarget.Rendering -= RenderFrame;
        _hooked = false;
    }

    private void RenderFrame(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs frame || Plan is not { } plan ||
            !_pacer.TryAdvance(frame.RenderingTime, _adaptive.Sample(frame.RenderingTime.TotalSeconds,plan.Fps,plan.Options.Adaptive), out var seconds)) return;
        if (plan.AnimatesSky) _sky.Advance(seconds);
        var changing = _air.Transitioning;
        if (PulseActive)
        {
            var next = PlaybackPulse.Level();
            _pulse += (next - _pulse) * (1 - Math.Exp(-seconds * (next > _pulse ? 23 : 5)));
        }
        RenderCounters.Effect();
        var needsPointer = plan.PointerTrail || plan.TracksPointer || InteractiveFrost(plan) ||
            plan.Options.Toys || (plan.AnimatesLights && plan.Options.ReactiveLights);
        var pointer = needsPointer ? FramePointer.Inside(this, frame.RenderingTime) : null;
        if (changing || plan.PointerTrail || PulseActive) _air.Advance(seconds, _pulse, pointer);
        if (InteractiveFrost(plan)) _crystals.Thaw(pointer,seconds);
        if (plan.CanMove && plan.Options.Toys && DataContext is ViewModels.SceneViewModel vm)
        {
            var zoom = Math.Min(ActualWidth/1280,ActualHeight/720);
            var position = pointer ?? new Point(-5000,-5000);
            if (zoom > 0)
                foreach (var w in vm.Widgets)
                    if (w.IsOrnament && w.Rendered)
                        w.Swing((position.X-ActualWidth/2)/zoom+640,(position.Y-ActualHeight/2)/zoom+360,seconds);
        }
        if (plan.Forest && plan.CanMove) _forest.Tick(seconds,_pulse,_air.Warmth);
        if (plan.AnimatesLights) _lights.Advance(seconds, _air.Warmth, _pulse,plan.Options.ReactiveLights ? pointer : null);
        if (changing && !_air.Transitioning) SyncFrames();
        if (plan.TracksPointer) Move(plan.Options.Depth, seconds, pointer);
        if (_previous.Source == null) return;
        _fade = Math.Min(1, _fade + seconds * 1000 / plan.Options.FadeMs);
        _image.Opacity = .5 - .5 * Math.Cos(Math.PI * _fade);
        if (_fade >= 1) { FinishFade(); SyncFrames(); }
    }

    private void ResetDepth()
    {
        _x = _y = _back.X = _back.Y = _front.X = _front.Y = 0;
        _distance.X = _distance.Y = _trees.X = _trees.Y = 0;
        if (DataContext is ViewModels.SceneViewModel vm)
            foreach (var w in vm.Widgets) w.SetDepth(0,0);
    }

    private void Move(int depth, double seconds, Point? pointer)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var local = pointer.GetValueOrDefault();
        var distance = depth * ActualWidth / 1280;
        var smoothing = 1 - Math.Exp(-7 * seconds);
        var inside = pointer.HasValue;
        var dx = inside ? (2 * local.X / ActualWidth - 1) * distance : 0;
        var dy = inside ? (2 * local.Y / ActualHeight - 1) * distance * .65 : 0;
        _x = Math.Abs(dx - _x) < .01 ? dx : _x + (dx - _x) * smoothing;
        _y = Math.Abs(dy - _y) < .01 ? dy : _y + (dy - _y) * smoothing;
        _back.X = -_x;
        _back.Y = -_y;
        _front.X = _x * .45;
        _front.Y = _y * .35;
        _distance.X = -_x*.54;
        _distance.Y = -_y*.54;
        _trees.X = _x*.58;
        _trees.Y = _y*.31;
        if (DataContext is not ViewModels.SceneViewModel scene) return;
        double scale = Math.Min(ActualWidth / 1280,ActualHeight / 720);
        if (scale <= 0) return;
        foreach (var widget in scene.Widgets)
        {
            if (scene.Gesturing || !widget.Rendered || (scene.IsEditable && widget.Marked))
                widget.SetDepth(0,0);
            else widget.SetDepth(_x / scale,_y / scale);
        }
    }
}
