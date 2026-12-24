using System.Globalization;
using NovogodniyRabochiyStol.Rendering;

namespace NovogodniyRabochiyStol.Models;

public static class DiamondColors
{
    public static (string Accent, string Foreground) Resolve(AppThemePalette palette, string? custom)
    {
        static int Value(string s) => int.Parse(s.AsSpan(1), NumberStyles.HexNumber,CultureInfo.InvariantCulture);
        static double Y(int color) => Palette.Luminance(color >> 16,(color >> 8) & 255,color & 255);
        var candidate = Value(WidgetSpec.IsColor(custom) ? custom! : palette.Accent);
        var card = Y(Value(palette.Card));
        var window = Y(Value(palette.WindowBackground));
        int end = card > .45 ? 0 : 255;
        static int Blend(int channel, int to, int weight) => ((channel & 255) * (100-weight) + to*weight) / 100;
        for (int w = 0; w <= 100; w += 2)
        {
            var c = (Blend(candidate >> 16,end,w)<<16) | (Blend(candidate >> 8,end,w)<<8) | Blend(candidate,end,w);
            var y = Y(c);
            if (Math.Min(Palette.Ratio(y,card),Palette.Ratio(y,window)) < 4.5) continue;
            return ($"#{c:X6}",Palette.Ratio(y,0) >= Palette.Ratio(y,1) ? "#000000" : "#FFFFFF");
        }
        return end == 0 ? ("#000000","#FFFFFF") : ("#FFFFFF","#000000");
    }
}
