using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Helpers;

public static class SceneArtwork
{
    private static readonly Dictionary<(string, int), WeakReference<BitmapImage>> Cache = new();

    public static BitmapImage Load(string path, int width)
    {
        var key = (path, width);
        lock (Cache)
            if (Cache.TryGetValue(key, out var entry) && entry.TryGetTarget(out var existing))
                return existing;

        var name = "NovogodniyRabochiyStol." + path.Replace('/', '.');
        using var stream = typeof(SceneArtwork).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException("Нет изображения " + path);
        var image = new BitmapImage();
        image.BeginInit();
        image.StreamSource = stream;
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.DecodePixelWidth = width;
        image.EndInit();
        image.Freeze();
        lock (Cache) Cache[key] = new(image);
        return image;
    }

    public static ImageSource? Background(TemplateInfo template, string path, int width) =>
        string.IsNullOrEmpty(path) ? Load(template.Wallpaper, Math.Min(width, template.Wallpaper.EndsWith(".png", StringComparison.Ordinal) ? 1672 : 3840))
            : MediaLoader.TryLoadImageFromFile(path, width);
}
