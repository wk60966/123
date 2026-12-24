using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

internal sealed class WindowsWallpaperPlatform : IWallpaperPlatform
{
    public WallpaperState Read() => DesktopWallpaper.Read();

    public void Write(WallpaperState state) => DesktopWallpaper.Write(state);

    public void Render(UserSettings settings, string target)
    {
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
        if (width is <= 0 or > 7680 || height is <= 0 or > 7680)
            throw new InvalidOperationException("Не удалось определить допустимый размер экрана.");

        var template = TemplateCatalog.GetById(settings.Template);
        var area = new Rect(0, 0, width, height);
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        if (settings.StaticComposition)
        {
            using var scene = new ViewModels.SceneViewModel();
            settings.DrawBackdrop = true;
            settings.Snow = false;
            scene.Apply(settings, string.Empty);
            if (scene.BackgroundImage == null)
                throw new InvalidDataException("Изображение недоступно для композиции.");
            var view = new Views.SceneView { DataContext = scene, Width = width, Height = height };
            view.Measure(area.Size);
            view.Arrange(area);
            view.UpdateLayout();
            bitmap.Render(view);
            view.DataContext = null;
        }
        else
        {
            if (SceneArtwork.Background(template, settings.CustomWallpaper, width) is not BitmapSource image
                || image.PixelWidth <= 0 || image.PixelHeight <= 0)
                throw new InvalidDataException("Выбранные обои недоступны. Выберите изображение заново.");
            var surface = new Views.Controls.EffectsSurface
            {
                Background = MediaLoader.BrushFromHex(template.BackgroundColor),
                Width = width, Height = height,
                Plan = new Rendering.ScenePlan(image, settings.Effects with { Garland = false, SunDial = false, Frost = false, Cinema = false, Aurora = false, Daylight = false },
                    settings.SnowFps, Still: true, ReduceMotion: true)
            };
            surface.Measure(area.Size);
            surface.Arrange(area);
            surface.UpdateLayout();
            bitmap.Render(surface);
        }
        bitmap.Freeze();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        encoder.Save(stream);
        stream.Flush(true);
    }
}
