namespace NovogodniyRabochiyStol.Models;

public static class StudioGeometry
{
    public static double Snap(double start, double end, double delta, double extent, int step)
    {
        if (step is not (8 or 16 or 24 or 32)) step = 16;
        var edge = Math.Round((start+delta)/step,MidpointRounding.AwayFromZero)*step;
        return Math.Clamp(edge-start,-start,Math.Max(-start,extent-end));
    }

    public static bool Intersects(LayerBox a, LayerBox b) =>
        a.X < b.X+b.Width && b.X < a.X+a.Width && a.Y < b.Y+b.Height && b.Y < a.Y+a.Height;

    public static bool InMargin(LayerBox a) => a.X < 96 || a.Y+a.Height > 668;
}
