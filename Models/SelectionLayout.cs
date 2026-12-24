namespace NovogodniyRabochiyStol.Models;

public enum LayoutTool
{
    Left, MiddleX, Right, Top, MiddleY, Bottom, SpaceX, SpaceY, Center, West, East, North, South
}

public readonly record struct LayerBox(double X, double Y, double Width, double Height);

public static class SelectionLayout
{
    public static LayerBox[] Plan(IReadOnlyList<LayerBox> layers, LayoutTool tool, double step = 1)
    {
        const double width = WidgetLayout.CanvasWidth, height = WidgetLayout.CanvasHeight;
        if (!Enum.IsDefined(tool) || !double.IsFinite(step) || step <= 0)
            throw new ArgumentOutOfRangeException(nameof(tool));
        var boxes = layers.ToArray();
        if (boxes.Length == 0) throw new InvalidOperationException("Выберите видимый незаблокированный слой.");
        if (boxes.Any(b => !double.IsFinite(b.X + b.Y + b.Width + b.Height) ||
            b.Width <= 0 || b.Height <= 0 || b.X < 0 || b.Y < 0 ||
            b.X + b.Width > width + .000001 || b.Y + b.Height > height + .000001))
            throw new ArgumentException("Границы слоя выходят за пределы сцены.", nameof(layers));

        double l = boxes.Min(b => b.X), t = boxes.Min(b => b.Y);
        double r = boxes.Max(b => b.X + b.Width), d = boxes.Max(b => b.Y + b.Height);
        if (tool is LayoutTool.SpaceX or LayoutTool.SpaceY)
        {
            if (boxes.Length < 3) throw new InvalidOperationException("Для одинаковых промежутков нужны три видимых слоя или больше.");
            bool horizontal = tool == LayoutTool.SpaceX;
            double Start(LayerBox b) => horizontal ? b.X : b.Y;
            double Size(LayerBox b) => horizontal ? b.Width : b.Height;
            var order = Enumerable.Range(0, boxes.Length).OrderBy(i => Start(boxes[i])).ToArray();
            var span = horizontal ? r - l : d - t;
            double free = span - boxes.Sum(Size);
            if (free < -0.000001) throw new InvalidOperationException("Недостаточно места. Раздвиньте крайние слои или уменьшите их размер.");
            double cursor = horizontal ? l : t;
            foreach (int i in order)
            {
                var b = boxes[i];
                boxes[i] = horizontal ? b with { X = cursor } : b with { Y = cursor };
                cursor += Size(b) + Math.Max(0, free) / (order.Length - 1);
            }
            return boxes;
        }

        var (left, top, right, bottom) = boxes.Length == 1 ? (0d, 0d, width, height) : (l, t, r, d);
        double dx = tool switch
        {
            LayoutTool.Center => (width - r - l) / 2,
            LayoutTool.West => -Math.Min(l, step),
            LayoutTool.East => Math.Min(width - r, step),
            _ => 0
        };
        double dy = tool switch
        {
            LayoutTool.Center => (height - d - t) / 2,
            LayoutTool.North => -Math.Min(t, step),
            LayoutTool.South => Math.Min(height - d, step),
            _ => 0
        };
        for (int i = 0; i < boxes.Length; i++)
        {
            var b = boxes[i];
            boxes[i] = tool switch
            {
                LayoutTool.Left => b with { X = left },
                LayoutTool.MiddleX => b with { X = (left + right - b.Width) / 2 },
                LayoutTool.Right => b with { X = right - b.Width },
                LayoutTool.Top => b with { Y = top },
                LayoutTool.MiddleY => b with { Y = (top + bottom - b.Height) / 2 },
                LayoutTool.Bottom => b with { Y = bottom - b.Height },
                _ => b with { X = b.X + dx, Y = b.Y + dy }
            };
        }
        return boxes;
    }
}
