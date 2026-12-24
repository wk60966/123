using System.Windows;
using System.Windows.Media.Animation;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views.Controls;

public static class LayerMotion
{
    public static readonly DependencyProperty ShowProperty = DependencyProperty.RegisterAttached(
        "Show", typeof(bool), typeof(LayerMotion), new PropertyMetadata(true, Transition));
    public static bool GetShow(DependencyObject target) => (bool)target.GetValue(ShowProperty);
    public static void SetShow(DependencyObject target, bool value) => target.SetValue(ShowProperty, value);

    private static void Transition(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement item) return;
        bool show = args.NewValue is true;
        var animate = item.IsLoaded && item.DataContext is WidgetViewModel { FadeEnabled: true } &&
                      SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
        var from = item.Visibility == Visibility.Collapsed ? 0 : item.Opacity;
        item.BeginAnimation(UIElement.OpacityProperty, null);
        item.IsHitTestVisible = show;
        item.Opacity = show ? 1 : 0;
        item.Visibility = show || animate ? Visibility.Visible : Visibility.Collapsed;
        if (!animate) return;
        var fade = new DoubleAnimation(from, item.Opacity, TimeSpan.FromMilliseconds(show ? 260 : 175))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            FillBehavior = FillBehavior.Stop
        };
        if (!show)
            fade.Completed += (_, _) => { if (!GetShow(item)) item.Visibility = Visibility.Collapsed; };
        item.BeginAnimation(UIElement.OpacityProperty, fade, HandoffBehavior.SnapshotAndReplace);
    }

    public static readonly DependencyProperty RevealProperty = DependencyProperty.RegisterAttached(
        "Reveal", typeof(bool), typeof(LayerMotion), new PropertyMetadata(false, Register));
    public static bool GetReveal(DependencyObject target) => (bool)target.GetValue(RevealProperty);
    public static void SetReveal(DependencyObject target, bool value) => target.SetValue(RevealProperty, value);
    private static void Register(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement element) return;
        element.IsVisibleChanged -= Reveal;
        if (args.NewValue is true) element.IsVisibleChanged += Reveal;
    }
    private static void Reveal(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement panel || e.NewValue is not true || panel.TryFindResource("MotionEnabled") is not true) return;
        panel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(.25, 1, TimeSpan.FromMilliseconds(225))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop
        });
    }
}
