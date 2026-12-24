using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NovogodniyRabochiyStol.Views.Controls;

public static class SwitchMotion
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(SwitchMotion), new PropertyMetadata(false, Changed));
    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);

    private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is not CheckBox box) return;
        box.Checked -= Toggle;
        box.Unchecked -= Toggle;
        if (args.NewValue is true)
        {
            box.Checked += Toggle;
            box.Unchecked += Toggle;
        }
    }

    private static void Toggle(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox box || !box.IsLoaded || !box.IsVisible ||
            box.TryFindResource("MotionEnabled") is not true ||
            box.Template?.FindName("Thumb", box) is not FrameworkElement thumb) return;
        var motion = new TranslateTransform();
        thumb.RenderTransform = motion;
        motion.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(e.RoutedEvent == ToggleButton.CheckedEvent ? -20 : 20, 0,
                TimeSpan.FromMilliseconds(145))
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
    }
}
