using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;
using System.Windows.Media;
using System.Windows.Media.Animation;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

public partial class TemplatesView : UserControl
{
    private readonly DispatcherTimer _catalogClock = new(DispatcherPriority.Normal);

    public TemplatesView()
    {
        InitializeComponent();
        _catalogClock.Tick += (_, _) => RefreshCards();
        Loaded += (_, _) => RefreshCards();
        Unloaded += (_, _) => _catalogClock.Stop();
        IsVisibleChanged += (_, _) => RefreshCards();
        DataContextChanged += (_, _) => RefreshCards();
    }

    internal bool ClockRunning => _catalogClock.IsEnabled;

    private void RefreshCards()
    {
        if (!IsLoaded || !IsVisible || DataContext is not TemplatesViewModel catalog)
        {
            _catalogClock.Stop();
            return;
        }
        var now = DateTimeOffset.UtcNow;
        foreach (var card in catalog.Templates) card.Sample.RefreshClock(now);
        _catalogClock.Interval = ClockReading.NextDelay(now);
        _catalogClock.Start();
    }

    private void EnterCard(object sender, MouseEventArgs e) => Highlight(sender, true);
    private void LeaveCard(object sender, MouseEventArgs e) => Highlight(sender, false);
    private void ReleaseCard(object sender, RoutedEventArgs e) => Highlight(sender, false);
    private void CardVisibility(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is false) Highlight(sender, false);
    }

    private void TiltCard(object sender, MouseEventArgs e)
    {
        if (sender is not Border b || b.TryFindResource("MotionEnabled") is not true) return;
        var p = e.GetPosition(b);
        Tilt(b, p.X / Math.Max(1,b.ActualWidth) - .5, p.Y / Math.Max(1,b.ActualHeight) - .5, true);
    }

    private static void Tilt(Border b, double x, double y, bool active)
    {
        if (b.FindName("Artwork") is not Viewbox art) return;
        if (art.RenderTransform is not TransformGroup group || group.Children.Count != 2) return;
        if (group.IsFrozen) art.RenderTransform = group = group.Clone();
        var zoom = (ScaleTransform)group.Children[0];
        var shift = (TranslateTransform)group.Children[1];
        void Ease(Animatable target, DependencyProperty prop, double value)
        {
            if (b.TryFindResource("MotionEnabled") is not true || !b.IsVisible)
            {
                target.BeginAnimation(prop,null);
                target.SetValue(prop,value);
                return;
            }
            target.BeginAnimation(prop,new DoubleAnimation(value,TimeSpan.FromMilliseconds(185))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
        if (!active || zoom.ScaleX < 1.001)
        {
            Ease(zoom,ScaleTransform.ScaleXProperty,active ? 1.046 : 1);
            Ease(zoom,ScaleTransform.ScaleYProperty,active ? 1.046 : 1);
        }
        Ease(shift,TranslateTransform.XProperty,x * art.ActualWidth * .032);
        Ease(shift,TranslateTransform.YProperty,y * art.ActualHeight * .032);
    }

    private static void Highlight(object sender, bool active)
    {
        if (sender is not Border { DataContext: TemplateCard card } border) return;
        var motion = border.TryFindResource("MotionEnabled") is true;
        card.Sample.Showcase(active && motion);
        Tilt(border,0,0,active && motion);
        if (border.RenderTransform is not TranslateTransform offset || offset.IsFrozen)
        {
            offset = new TranslateTransform();
            border.RenderTransform = offset;
        }
        offset.BeginAnimation(TranslateTransform.YProperty, motion && border.IsVisible ?
            new DoubleAnimation(active ? -6 : 0, TimeSpan.FromMilliseconds(245))
            { EasingFunction = new ElasticEase { Springiness = 5, Oscillations = 1, EasingMode = EasingMode.EaseOut } } : null);
    }
}
