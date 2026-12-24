using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Rendering;

public sealed class Palette
{
    private const int Width = 160, Height = 90;
    private readonly byte[] _pixels = new byte[Width * Height * 4];
    public string[] Swatches { get; }
    public Palette(BitmapSource source)
    {
        var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Black, null, new Rect(0, 0, Width, Height));
            dc.DrawRectangle(new ImageBrush(source) { Stretch = Stretch.UniformToFill }, null, new Rect(0, 0, Width, Height));
        }
        bitmap.Render(visual);
        bitmap.CopyPixels(_pixels, Width * 4, 0);
        var buckets = new Dictionary<int, (int N, int R, int G, int B)>();
        for (int i = 0; i < _pixels.Length; i += 4)
        {
            int b = _pixels[i], g = _pixels[i+1], r = _pixels[i+2];
            int key = ((r >> 5) << 6) | ((g >> 5) << 3) | (b >> 5);
            var p = buckets.GetValueOrDefault(key);
            buckets[key] = (p.N+1, p.R+r, p.G+g, p.B+b);
        }
        var colors = new List<Color>();
        foreach (var b in buckets.Values.OrderByDescending(c => c.N))
        {
            var next = Color.FromRgb((byte)(b.R/b.N), (byte)(b.G/b.N), (byte)(b.B/b.N));
            if (colors.Any(c => Math.Abs(c.R-next.R)+Math.Abs(c.G-next.G)+Math.Abs(c.B-next.B) < 84)) continue;
            colors.Add(next);
            if (colors.Count == 5) break;
        }
        Swatches = colors.Select(c => $"#{c.R:X2}{c.G:X2}{c.B:X2}").ToArray();
    }

    public static double Luminance(double r, double g, double b)
    {
        static double Linear(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        return .2126 * Linear(r/255) + .7152 * Linear(g/255) + .0722 * Linear(b/255);
    }

    public static double Ratio(double a, double b) => (Math.Max(a,b)+.05)/(Math.Min(a,b)+.05);

    public (string Ink, double Ratio) Analyse(WidgetSpec w, Color tint, Color ink, SceneEffects options)
    {
        var stats = Inspect(w,tint,ink,options);
        return (stats.Ink,stats.Ratio);
    }

    public (string Ink, double Ratio, double Risk) Inspect(WidgetSpec w, Color tint, Color ink, SceneEffects options)
    {
        double sum = 0, squares = 0;
        Span<double> samples = stackalloc double[55];
        var alpha = w.Alpha * tint.A / 255d;
        var light = options.SunDial ? Lighting.Blend(options.SunPosition) : (0d,0d,0d);
        double wash = .19 * light.Item1 + .34 * light.Item2 + .46 * light.Item3;
        for (int y = 0; y < 5; y++)
        for (int x = 0; x < 11; x++)
        {
            var u = Math.Clamp((int)((w.X+w.Width*(x+.5)/11)/8), 0, Width-1);
            var v = Math.Clamp((int)((w.Y+w.Height*(y+.5)/5)/8), 0, Height-1);
            var i = (v*Width+u)*4;
            double Channel(double c, double surface)
            {
                if (options.ColorEnabled) c = Math.Clamp((c-127.5)*options.Contrast/100+127.5+options.Brightness*2.55,0,255);
                c = c*(1-wash)+.19*light.Item1*231+.34*light.Item2*128+.46*light.Item3*35;
                return c*(1-alpha) + surface*alpha;
            }
            var sample = Luminance(Channel(_pixels[i+2],tint.R), Channel(_pixels[i+1],tint.G), Channel(_pixels[i],tint.B));
            samples[y*11+x] = sample;
            sum += sample;
            squares += sample*sample;
        }
        var local = sum/55;
        var target = w.AutoInk ? (Ratio(local,0) > Ratio(local,1) ? 0d : 1d) : Luminance(ink.R, ink.G, ink.B);
        var spread = Math.Sqrt(Math.Max(0,squares/55-local*local));
        var weak = 0;
        foreach (var value in samples) if (Ratio(value,target) < 4.5) weak++;
        var risk = Math.Clamp(weak/55d * 1.4 + Math.Max(0,spread-.12)*1.6,0,1);
        return (Ratio(local,0) > Ratio(local,1) ? "#000000" : "#FFFFFF", Ratio(local,Luminance(ink.R, ink.G, ink.B)), risk);
    }
}
