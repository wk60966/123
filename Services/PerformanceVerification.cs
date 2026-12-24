using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Rendering;
using NovogodniyRabochiyStol.Views.Controls;

namespace NovogodniyRabochiyStol.Services;

internal static class PerformanceVerification
{
    internal static async Task RunAsync(PerformanceSession session, string folder)
    {
        var pixel = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 70, 95, 140, 255 }, 4);
        pixel.Freeze();
        var effects = new EffectsSurface();
        var snow = new SnowCanvas { IsActive = true, Intensity = 1 };
        var body = new Grid();
        body.Children.Add(effects);
        body.Children.Add(snow);
        var host = new Window
        {
            Left = -30000, Top = -30000, Width = 480, Height = 270, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, Opacity = 0, Content = body
        };
        try
        {
            host.Show();
            host.UpdateLayout();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            session.Start(30);
            effects.Plan = new ScenePlan(pixel, new SceneEffects { Garland = true, ColorEnabled = true,
                SoftwareColor = true, Brightness = 10 }, 30, false, false);
            if (!effects.IsProcessing || !effects.IsRendering || !snow.IsRendering)
                throw new InvalidOperationException("Не запущена пробная анимация.");
            body.Visibility = Visibility.Hidden;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            if (effects.IsProcessing || effects.IsRendering || snow.IsRendering)
                throw new InvalidOperationException("Скрытая сцена продолжает работу.");
            body.Visibility = Visibility.Visible;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            if (!effects.IsRendering || !snow.IsRendering)
                throw new InvalidOperationException("Анимация не вернулась после показа.");
            for (int i = 0; i < 80 && effects.IsProcessing; i++) await Task.Delay(50);
            session.Stop();
            if (session.Current is not { Rows.Count: > 0 } run || run.Total.Counts.Colors < 1 || effects.IsProcessing)
                throw new InvalidOperationException("Не завершилась программная коррекция цвета. " + session.Error);
            var file = Path.Combine(folder, "load-check.csv");
            run.Export(file);
            if (File.ReadAllLines(file).Length != run.Rows.Count + 1)
                throw new InvalidDataException("Не совпало число отсчётов нагрузки.");
            snow.IsPaused = effects.IsPaused = true;
            if (effects.IsRendering || snow.IsRendering)
                throw new InvalidOperationException("Осталась подписка на кадры после паузы.");
        }
        finally
        {
            session.Stop();
            host.Close();
        }
    }
}
