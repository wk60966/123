using System.IO;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    public ProjectShelf Shelf => new(Path.Combine(Path.GetDirectoryName(_store.SettingsPath)!, "Projects"));
    internal UserSettings? Before => _checkpoint?.Settings;
    internal string BeforeWeather => _checkpoint?.Weather ?? "";
    private WidgetSpec? _style;
    public void RememberStyle()
    {
        if (Preview.Selected is not { } item) return;
        _style = item.Snapshot();
        SaveStatus = "Стиль скопирован · выберите другой слой";
    }
    public void ApplyStyle()
    {
        if (_style is not { } style || Preview.Selected is not { } item)
        { SaveStatus = "Сначала скопируйте стиль"; return; }
        Preview.BeginGesture();
        try
        {
            item.StyleIndex = (int)style.Background;
            item.GlassRadius = style.GlassRadius;
            item.Opacity = style.Opacity;
            if (item.HasColor) item.ColorEntry = style.Color;
            if (item.IsText)
            {
                item.AutoInk = style.AutoInk;
                item.Font = style.Typeface;
            }
        }
        finally { Preview.EndGesture(); }
    }

    public void MoveLayer(WidgetViewModel from, WidgetViewModel to)
    {
        if (from.Locked || from == to) return;
        var order = Preview.Layers.Cast<WidgetViewModel>().ToList();
        var index = order.IndexOf(to);
        if (index < 0 || !order.Remove(from)) return;
        order.Insert(index,from);
        Preview.BeginGesture();
        try { for (var i = 0; i < order.Count; i++) order[i].Stack = order.Count-1-i; }
        finally { Preview.EndGesture(); }
        Preview.Layers.Refresh();
        Preview.Selected = from;
    }

    public void SelectGroup(bool parent)
    {
        if (Preview.Selected is not { } selected || string.IsNullOrWhiteSpace(selected.Group))
        { SaveStatus = "Укажите группу. Пример — Окно/Огни"; return; }
        string path = parent ? selected.Group.Split('/')[0] : selected.Group;
        foreach (var item in Preview.Widgets)
            item.Marked = item == selected || (item.Rendered && item.CanDrag &&
                (item.Group.Equals(path,StringComparison.OrdinalIgnoreCase) ||
                item.Group.StartsWith(path+"/",StringComparison.OrdinalIgnoreCase)));
        SaveStatus = $"Группа «{path}» · выделено {Preview.Widgets.Count(w => w.Marked)}";
    }
}
