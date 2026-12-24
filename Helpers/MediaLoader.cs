using System.IO;
using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NovogodniyRabochiyStol.Helpers;

public static class MediaLoader
{
    private static readonly Color FallbackColor = Color.FromRgb(0x18, 0x32, 0x47);

    public static ImageSource? TryLoadImage(string? uri, int maxPixelWidth = 0)
    {
        if (string.IsNullOrWhiteSpace(uri))
        {
            return null;
        }

        try
        {
            var parsed = new Uri(uri, UriKind.RelativeOrAbsolute);

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = parsed;
            if (maxPixelWidth > 0 && parsed.IsAbsoluteUri && parsed.IsFile && ReadPixelWidth(parsed.LocalPath) > maxPixelWidth)
            {
                image.DecodePixelWidth = maxPixelWidth;
            }

            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Изображение не загружено (" + uri + "): " + ex.Message);
            return null;
        }
    }

    public static ImageSource? TryLoadImageFromFile(string? path, int maxPixelWidth = 0)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            if (!Uri.TryCreate(Path.GetFullPath(path), UriKind.Absolute, out var uri) || !uri.IsFile || uri.IsUnc || !File.Exists(uri.LocalPath))
                return null;
            return TryLoadImage(uri.AbsoluteUri, maxPixelWidth);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
        {
            Trace.TraceWarning(ex.Message);
            return null;
        }
    }

    private static int ReadPixelWidth(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        var frame = decoder.Frames[0];
        if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0 || frame.PixelWidth > 16384 ||
            frame.PixelHeight > 16384 || (long)frame.PixelWidth * frame.PixelHeight > 64000000)
            throw new InvalidDataException("Слишком большое разрешение изображения.");
        return frame.PixelWidth;
    }

    public static SolidColorBrush BrushFromHex(string? hex)
    {
        var color = FallbackColor;
        if (!string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                if (ColorConverter.ConvertFromString(hex) is Color parsed)
                {
                    color = parsed;
                }
            }
            catch (FormatException)
            {
            }
        }

        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
