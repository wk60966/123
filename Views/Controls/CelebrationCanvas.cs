using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Views.Controls;

public sealed class CelebrationCanvas : FrameworkElement
{
    private sealed record Spark(double X, double Y, double Vx, double Vy, double Start, double Life, Pen Pen);
    public static readonly DependencyProperty MeterProperty = DependencyProperty.Register(
        nameof(Meter), typeof(bool), typeof(CelebrationCanvas), new PropertyMetadata(false));
    public bool Meter { get => (bool)GetValue(MeterProperty); set => SetValue(MeterProperty, value); }

    private readonly Garland _festive = new();
    private readonly Stopwatch _clock = new();
    private readonly FramePacer _pacer = new();
    private readonly List<Spark> _sparks = new(320);
    private readonly List<FormattedText> _words = new();
    private readonly Brush _veil = new SolidColorBrush(Color.FromArgb(174, 4, 12, 32));
    private readonly Brush _reflection = new RadialGradientBrush(Color.FromArgb(92,255,194,88), Color.FromArgb(0,255,160,50));
    private readonly Brush _gold = new SolidColorBrush(Color.FromRgb(255, 222, 154));
    private readonly Pen _ring = new(new SolidColorBrush(Color.FromRgb(255, 226, 169)), 3);
    private bool _still;

    public CelebrationCanvas()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        IsVisibleChanged += (_, _) => Sync();
        Loaded += (_, _) => Sync();
        Unloaded += (_, _) => Release();
    }

    private void Sync()
    {
        if (!IsLoaded || !IsVisible) { Release(); return; }
        if (_clock.IsRunning) return;
        _still = TryFindResource("MotionEnabled") is not true || !SystemParameters.ClientAreaAnimation;
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var face = new Typeface("Segoe UI Semibold");
        FormattedText Text(string text, double size, Brush ink) => new(text, CultureInfo.GetCultureInfo("ru-RU"),
            System.Windows.FlowDirection.LeftToRight, face, size, ink, dpi);
        foreach (var digit in new[] { "3", "2", "1" }) _words.Add(Text(digit, 164, Brushes.White));
        _words.Add(Text("С Новым годом!", 98, Brushes.White));
        _words.Add(Text("П У С Т Ь   Ж Е Л А Н И Я   С Б Ы В А Ю Т С Я", 23, _gold));
        if (!_still)
        {
            BuildSparks();
            _festive.Configure(new Models.SceneEffects { Garland = true, Glow = 100, Tempo = 156 });
            _pacer.Reset();
            CompositionTarget.Rendering += Frame;
        }
        _clock.Restart();
        InvalidateVisual();
    }

    private void BuildSparks()
    {
        var random = new Random(2027);
        var pens = new[] { _gold, Brushes.AliceBlue, Brushes.Aquamarine, Brushes.LightSalmon }
            .Select(b => new Pen(b, 3.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }).ToArray();
        (double x, double y, double t)[] bursts =
            [(190, 188, 3), (1060, 170, 3.28), (626, 146, 3.8), (295, 430, 4.55),
             (993, 406, 4.83), (686, 110, 5.84), (160, 194, 6.3), (1110, 175, 6.85)];
        foreach (var (x, y, start) in bursts)
            for (var i = 0; i < 40; i++)
            {
                double angle = (i + random.NextDouble() * .45) * Math.Tau / 40;
                double speed = 80 + random.NextDouble() * 235;
                _sparks.Add(new(x, y, Math.Cos(angle) * speed, Math.Sin(angle) * speed,
                    start, 1.15 + random.NextDouble() * .88, pens[random.Next(pens.Length)]));
            }
    }

    private void Frame(object? sender, EventArgs e)
    {
        if (e is RenderingEventArgs frame && _pacer.TryAdvance(frame.RenderingTime, 60, out var seconds))
        {
            _festive.Advance(seconds, .7, .5);
            InvalidateVisual();
        }
    }

    private void Release()
    {
        if (!_still && _clock.IsRunning) CompositionTarget.Rendering -= Frame;
        _clock.Reset();
        _sparks.Clear();
        _words.Clear();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (_words.Count < 5 || ActualWidth <= 0 || ActualHeight <= 0) return;
        var t = _clock.Elapsed.TotalSeconds;
        void Center(int index, double y)
        {
            var word = _words[index];
            dc.DrawText(word, new Point((1280 - word.Width) / 2, y - word.Height / 2));
        }
        dc.PushTransform(new ScaleTransform(ActualWidth / 1280, ActualHeight / 720));
        dc.PushOpacity(_still ? 1 : Math.Clamp(Math.Min(t * 5, (15 - t) * 1.6), 0, 1));
        dc.DrawRectangle(_veil, null, new Rect(0, 0, 1280, 720));
        if (!_still) _festive.DrawFestival(dc);
        if (!_still && t >= 3)
        {
            for (int i = 0; i < _sparks.Count; i += 40)
            {
                var burst = _sparks[i];
                var age = t - burst.Start;
                if (age < 0 || age > 1.4) continue;
                dc.PushOpacity(Math.Exp(-age * 3));
                dc.DrawEllipse(_reflection, null, new Point(burst.X, burst.Y), 430, 460);
                dc.DrawEllipse(_reflection, null, new Point(burst.X, 635), 115, 230);
                dc.Pop();
            }
        }
        if (t < 3 && !_still)
        {
            var phase = t - Math.Floor(t);
            dc.PushOpacity(1 - phase * .8);
            dc.DrawEllipse(null, _ring, new Point(640, 360), 148 + phase * 64, 148 + phase * 64);
            dc.Pop();
            Center((int)t, 350);
        }
        else
        {
            foreach (var spark in _sparks)
            {
                var age = t - spark.Start;
                if (age < 0 || age > spark.Life) continue;
                Point At(double time)
                {
                    var drift = (1 - Math.Exp(-1.3 * time)) / 1.3;
                    return new Point(spark.X + spark.Vx * drift, spark.Y + spark.Vy * drift + 73 * time * time);
                }
                dc.PushOpacity(Math.Clamp(1 - age / spark.Life, 0, 1));
                dc.DrawLine(spark.Pen, At(Math.Max(0, age - .058)), At(age));
                dc.Pop();
            }
            dc.PushOpacity(_still ? 1 : Math.Clamp((t - 3) * 3, 0, 1));
            Center(3, 315);
            Center(4, 420);
            if (!_still && Meter)
            {
                for (int i = 0; i < 53; i++)
                {
                    var pulse = Modules.ChimeEnvelope.At(t - 3 - Math.Abs(26 - i) / 30.0);
                    var height = 3 + pulse * 80;
                    dc.DrawRoundedRectangle(_gold, null, new Rect(378 + i * 10, 527 - height / 2, 4, height), 2, 2);
                }
            }
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
}
