using System.Diagnostics;
using ShapePath = System.Windows.Shapes.Path;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views.Controls;

namespace NovogodniyRabochiyStol.Views;

internal sealed class PresentationWindow : Window
{
    private readonly SceneViewModel _scene = new();
    private readonly SceneView _stage = new();
    private readonly SoundService _sound = new();
    private readonly CelebrationCanvas _finale = new() { Visibility = Visibility.Collapsed, Meter = true };
    private readonly Stopwatch _clock = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly TextBlock _caption = new() { Foreground = Brushes.White, FontSize = 16, Margin = new Thickness(16, 8, 16, 8) };
    private readonly Border _bar = new() { Background = Brushes.LightGoldenrodYellow, Height = 3,
        VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly bool _still;
    private int _chapter = -1;
    private int _reveal = -1;
    private bool _sounded;

    private readonly ShowPlan? _program;
    private readonly Grid _titleCard = new() { Visibility = Visibility.Collapsed, Background = new SolidColorBrush(Color.FromArgb(215,7,17,31)) };
    private readonly TextBlock _headline = new() { FontSize = 74, Foreground = Brushes.White, FontWeight = FontWeights.Light };
    private readonly TextBlock _credit = new() { FontSize = 25, Foreground = Brushes.Wheat, TextAlignment = TextAlignment.Center };
    private readonly UserSettings? _custom;
    private readonly string _weather;
    private readonly Border _legend;
    public PresentationWindow(bool reduceMotion, int volume, UserSettings? project = null, string weather = "", ShowPlan? program = null)
    {
        _program = program;
        _custom = project?.Copy();
        _weather = weather;
        _still = reduceMotion || !SystemParameters.ClientAreaAnimation;
        _sound.Configure(false, volume, false, false, false);
        Title = "Новогодний рабочий стол · Демонстрация";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowState = WindowState.Maximized;
        Background = Brushes.Black;
        _stage.DataContext = _scene;
        var grid = new Grid { Width = 1280, Height = 720 };
        grid.Children.Add(_stage);
        _legend = new Border
        {
            Child = _caption, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(Color.FromArgb(155,12,24,42)),
            Margin = new Thickness(0,0,0,15), VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center
        };
        grid.Children.Add(_legend);
        grid.Children.Add(_finale);
        if (program != null)
        {
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var emblem = new Grid { Width = 160, Height = 160, Margin = new Thickness(0,0,0,32) };
            for (int i = 0; i < 6; i++)
            {
                var ray = new ShapePath
                {
                    Data = Geometry.Parse("M80,80 L80,6 M80,29 L61,13 M80,29 L99,13 M80,49 L58,31 M80,49 L102,31"),
                    Stroke = Brushes.Wheat, StrokeThickness = 2.8,
                    RenderTransform = new RotateTransform(60*i,80,80)
                };
                if (!_still)
                {
                    var dash = new DoubleAnimation(0,1,TimeSpan.FromSeconds(.8))
                    { BeginTime = TimeSpan.FromSeconds(.15*i), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                    ray.Opacity = 0;
                    ray.BeginAnimation(OpacityProperty,dash);
                }
                emblem.Children.Add(ray);
            }
            stack.Children.Add(emblem);
            stack.Children.Add(new Viewbox { Width = 1080, Height = 116, StretchDirection = StretchDirection.DownOnly, Child = _headline });
            stack.Children.Add(new Viewbox { Width = 1050, Height = 55, StretchDirection = StretchDirection.DownOnly, Child = _credit });
            stack.Children.Add(new TextBlock { Text = "D I A M O N D     /     S T U D I O      •      0 6", Foreground = Brushes.LightSteelBlue,
                HorizontalAlignment = HorizontalAlignment.Center, FontSize = 15, Margin = new Thickness(0,36,0,0) });
            _titleCard.Children.Add(stack);
            grid.Children.Add(_titleCard);
        }
        grid.Children.Add(_bar);
        Content = new Viewbox { Child = grid, Stretch = Stretch.Uniform };
        PreviewKeyDown += Direct;
        MouseRightButtonUp += (_, _) => Close();
        Loaded += (_, _) =>
        {
            if (_custom != null)
            {
                _custom.DrawBackdrop = true;
                _custom.ReduceMotion = _still;
                _custom.PauseOnFullscreen = false;
                _custom.Effects = _custom.Effects with { Playlist = false };
                _caption.Text = "← →   Свет     ·     Пробел   Салют     ·     H   Подсказка     ·     Esc   Выход";
                _scene.Apply(_custom, _weather);
            }
            _clock.Restart();
            Advance(this, EventArgs.Empty);
            _timer.Start();
        };
        _timer.Tick += Advance;
        Closed += (_, _) =>
        {
            _timer.Stop();
            _timer.Tick -= Advance;
            _clock.Stop();
            _stage.DataContext = null;
            _scene.Dispose();
            _sound.Dispose();
        };
    }

    private void Direct(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { e.Handled = true; Close(); return; }
        if (_custom == null || e.IsRepeat) return;
        e.Handled = true;
        switch (e.Key)
        {
            case Key.H:
                _legend.Visibility = _legend.IsVisible ? Visibility.Collapsed : Visibility.Visible;
                _chapter = 1;
                break;
            case Key.Left:
            case Key.Right:
                var sun = _custom.Effects.SunDial ? _custom.Effects.SunPosition : 50;
                sun = Math.Clamp(sun + (e.Key == Key.Left ? -25 : 25), 0, 100);
                _custom.Effects = _custom.Effects with { SunDial = true, SunPosition = sun };
                _scene.Configure(_custom);
                break;
            case Key.Space:
                var show = _finale.Visibility != Visibility.Visible;
                _legend.Visibility = Visibility.Collapsed;
                _chapter = 1;
                _sound.StopDemo();
                _sounded = false;
                _finale.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                _clock.Restart();
                break;
            default:
                e.Handled = false;
                break;
        }
    }

    private void Advance(object? sender, EventArgs e)
    {
        var t = _clock.Elapsed.TotalSeconds;
        if (_program != null) { DirectShow(_program,t); return; }
        if (_custom != null)
        {
            if (_chapter < 0 && t >= 5) { _legend.Visibility = Visibility.Collapsed; _chapter = 0; }
            if (_finale.Visibility == Visibility.Visible)
            {
                if (t >= 15) { _finale.Visibility = Visibility.Collapsed; _sound.StopDemo(); }
                else if (t >= 3 && !_sounded) { _sounded = true; _sound.PlayDemo(); }
            }
            return;
        }
        if (t >= 60) { Close(); return; }
        _bar.Width = t / 60 * 1280;
        var index = t switch { < 5 => 0, < 14 => 1, < 23 => 2, < 33 => 3, < 45 => 4, _ => 5 };
        if (index != _chapter)
        {
            _chapter = index;
            if (index == 5) { _legend.Visibility = Visibility.Collapsed; _finale.Visibility = Visibility.Visible; }
            else ShowScene(index);
        }
        if (t >= 48 && !_sounded) { _sounded = true; _sound.PlayDemo(); }
    }

    private void DirectShow(ShowPlan program,double t)
    {
        var index = program.Chapter(t);
        if (index >= 9) { Close(); return; }
        _bar.Width = Math.Min(1280,t / program.Seconds * 1280);
        if (index == 6 && t >= program.Finale+Math.Clamp(program.BellsDelay,0,8) && !_sounded && program.Sound)
        { _sound.PlayDemo(); _sounded = true; }
        if (index == 2 && !_still)
        {
            var elapsed = t - program.CueTime(15);
            var count = Math.Clamp((int)(elapsed / .72),0,3);
            if (count != _reveal)
            {
                _reveal = count;
                var step = program.Frame(2,false);
                var rows = WidgetCatalog.Build(step);
                foreach (var w in rows)
                {
                    if (w.Kind == WidgetKind.Date) w.Visible = count >= 1;
                    if (w.Kind == WidgetKind.Weather) w.Visible = count >= 2 && program.Weather;
                    if (w.Kind == WidgetKind.Greeting) w.Visible = count >= 3;
                }
                WidgetCatalog.Store(step,rows);
                _scene.Apply(step,program.Weather ? _weather : "");
            }
        }
        if (_chapter == index) return;
        _chapter = index;
        _legend.Visibility = Visibility.Collapsed;
        _finale.Visibility = index == 6 ? Visibility.Visible : Visibility.Collapsed;
        _titleCard.Visibility = index is 0 or 7 or 8 ? Visibility.Visible : Visibility.Collapsed;
        if (index is 0 or 7)
        {
            _sound.StopDemo();
            _headline.Text = index == 0 ? "Зимняя премьера" : program.Greeting;
            _credit.Text = index == 0 ? "Н О В О Г О Д Н И Й    Р А Б О Ч И Й    С Т О Л" : program.Author;
            if (!_still) _titleCard.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(1.2)));
        }
        if (index == 8 && !_still)
            _titleCard.BeginAnimation(OpacityProperty,new DoubleAnimation(1,0,TimeSpan.FromSeconds(4.6))
                { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
        if (index <= 5 && (index != 2 || _still))
        {
            _scene.Apply(program.Frame(index,_still),program.Weather ? _weather : "");
            if (!_still && index == 1) _stage.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(1.1)));
        }
    }

    private void ShowScene(int index)
    {
        var winter = index >= 3;
        var settings = new UserSettings
        {
            Template = winter ? TemplateCatalog.WinterId : TemplateCatalog.ClassicId,
            DrawBackdrop = true, ReduceMotion = _still, PauseOnFullscreen = false, Snow = index >= 2,
            SnowIntensity = index == 4 ? 3 : 1, SnowFps = 30, ShowSeconds = true,
            Effects = new SceneEffects { Garland = true, Cinema = true, Fade = true, FadeMs = 1000,
                Parallax = true, Depth = 10, Aurora = winter, Glow = 82, Tempo = 75,
                Trail = index >= 2, SunDial = true, SunPosition = index switch { 0 => 10, 1 => 28, 2 => 50, 3 => 76, _ => 100 },
                Frost = winter, FrostAmount = index == 4 ? 76 : 34 }
        };
        var specs = WidgetCatalog.Build(settings);
        foreach (var spec in specs)
        {
            if (spec.Kind == WidgetKind.Countdown) spec.Visible = index is 2 or 4;
            if (spec.Kind == WidgetKind.Clock) spec.Face = winter ? ClockFace.Flip : ClockFace.Minimal;
            if (spec.Kind == WidgetKind.Date && winter) { spec.Background = Backdrop.Glass; spec.Opacity = 40; }
            if (index == 0 && spec.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Greeting) spec.Visible = false;
        }
        WidgetCatalog.Store(settings, specs);
        _scene.Apply(settings, "");
        _caption.Text = (index switch
        {
            0 => "01   Новогодняя классика",
            1 => "Часы и дата   /   системное время",
            2 => "Двигайте мышью   /   параллакс и снег",
            3 => "02   Зимний уют   /   северное сияние",
            _ => "До Нового года   /   обратный отсчёт"
        }) + "     ·     Esc для выхода";
        if (!_still && index == 0)
            _stage.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(1.2)));
    }
}
