using System.Buffers;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Rendering;

public static class ColorProcessor
{
    internal const int StripBudget = 256 * 1024;
    private static readonly SemaphoreSlim Worker = new(1, 1);

    public static bool Required(SceneEffects options) => options.ColorEnabled &&
        (options.Brightness != 0 || options.Contrast != 100 || options.Saturation != 100);

    internal static int RowsPerStrip(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        return Math.Clamp(StripBudget / checked(width * 4), 1, height);
    }

    internal static async Task<BitmapSource> PreviewAsync(BitmapSource source, SceneEffects options, CancellationToken token)
    {
        await Worker.WaitAsync(token).ConfigureAwait(false);
        try { return await Task.Run(() => Apply(source, options, token), token).ConfigureAwait(false); }
        finally { Worker.Release(); }
    }

    public static BitmapSource Apply(BitmapSource source, SceneEffects options, CancellationToken token = default)
    {
        if (!Required(options)) return source;
        token.ThrowIfCancellationRequested();
        var image = source.Format == PixelFormats.Bgra32 ? source :
            new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int width = image.PixelWidth, height = image.PixelHeight;
        int stride = checked(width * 4);
        int rows = RowsPerStrip(width, height);
        var result = new WriteableBitmap(width, height, image.DpiX, image.DpiY, PixelFormats.Bgra32, null);
        var pixels = ArrayPool<byte>.Shared.Rent(checked(rows * stride));
        try
        {
            for (int top = 0; top < height; top += rows)
            {
                token.ThrowIfCancellationRequested();
                int count = Math.Min(rows, height - top);
                image.CopyPixels(new Int32Rect(0, top, width, count), pixels, stride, 0);
                Adjust(pixels.AsSpan(0, stride * count), options);
                token.ThrowIfCancellationRequested();
                result.WritePixels(new Int32Rect(0, 0, width, count), pixels, stride, 0, top);
            }
            result.Freeze();
            RenderCounters.ColorPass();
            return result;
        }
        finally { ArrayPool<byte>.Shared.Return(pixels, clearArray: true); }
    }

    internal static void Adjust(Span<byte> pixels, SceneEffects options)
    {
        if (pixels.Length % 4 != 0) throw new ArgumentException("Ожидались пиксели BGRA.", nameof(pixels));
        var lift = 255 * options.Brightness / 100.0;
        var gain = options.Contrast / 100.0;
        var chroma = options.Saturation / 100.0;
        byte Channel(byte value, double luma) => (byte)Math.Clamp(Math.Round(
            (luma + (value - luma) * chroma - 127.5) * gain + 127.5 + lift), 0, 255);
        for (int i = 0; i < pixels.Length; i += 4)
        {
            double y = pixels[i] * .0722 + pixels[i + 1] * .7152 + pixels[i + 2] * .2126;
            var blue = Channel(pixels[i], y);
            pixels[i] = blue;
            pixels[i + 1] = chroma == 0 ? blue : Channel(pixels[i + 1], y);
            pixels[i + 2] = chroma == 0 ? blue : Channel(pixels[i + 2], y);
        }
    }
}
