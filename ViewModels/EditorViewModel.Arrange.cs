using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    public void ArrangeSelection(LayoutTool tool, bool largeStep = false)
    {
        if (_disposed || _loading || Preview.Gesturing) return;
        var active = Preview.Widgets.Where(w => w.Marked && w.Rendered && w.CanDrag).ToArray();
        var boxes = active.Select(w => new LayerBox(w.X,w.Y,w.Width,w.Height)).ToArray();
        LayerBox[] plan;
        try { plan = SelectionLayout.Plan(boxes,tool,largeStep ? 10 : 1); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            SaveStatus = ex.Message;
            return;
        }
        if (plan.SequenceEqual(boxes)) { SaveStatus = "Слои уже на этих позициях."; return; }
        Preview.BeginGesture();
        try
        {
            for (int i = 0; i < active.Length; i++) active[i].Move(plan[i].X,plan[i].Y);
        }
        finally { Preview.EndGesture(); }
        SaveStatus = $"Обработано слоёв: {active.Length}   ·   «Шаг назад» отменит всю операцию.";
    }
}
