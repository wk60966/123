using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    private void ResetLayout()
    {
        var current = CreateSettingsSnapshot();
        var defaults = WidgetCatalog.Build(new UserSettings { Template = current.Template });
        foreach (var spec in current.Widgets)
        {
            var seed = defaults.FirstOrDefault(s => s.Id == spec.Id);
            if (seed == null || spec.Locked) continue;
            spec.X = seed.X;
            spec.Y = seed.Y;
        }
        _draft = current;
        Preview.Apply(current, WeatherText);
        Modified();
    }

    private void AddLabel()
    {
        var count = Preview.Widgets.Count(w => w.IsLabel);
        if (count >= LabelItem.MaxCount) return;
        var widget = new WidgetViewModel(new WidgetSpec { Id = "label:" + Guid.NewGuid().ToString("N"),
            Stack = Math.Min(128,Preview.Widgets.Max(w => w.Stack)+1), Kind = WidgetKind.Label, Text = "Новая надпись", Size = 40, X = 380, Y = 200 + count % 6 * 64 }, Preview);
        Preview.Widgets.Add(widget);
        Preview.Selected = widget;
        Modified();
    }

    private void Remove()
    {
        if (Preview.Selected is not { Locked: false } item) return;
        if (!item.Removed && !_dialogs.Confirm("Удалить элемент «" + item.Name + "» со сцены?", "Редактор")) return;
        if (item.IsLabel)
        {
            Preview.Widgets.Remove(item);
            Preview.Selected = Preview.Widgets.First(w => w.Kind == WidgetKind.Clock);
            Modified();
        }
        else item.ToggleRemoval();
    }

    private void WidgetChanged(WidgetViewModel item)
    {
        if (item.Kind == WidgetKind.Weather && item.Visible != _draft.Weather)
        {
            _draft.Weather = item.Visible;
            Preview.SetConditions(item.Visible ? _draft.Sky : null);
            if (item.Visible) _ = RefreshWeatherIfEnabledAsync();
            else
            {
                CancelWeather();
                if (WeatherStatus is "Загрузка…" or "Ожидаем окончания ввода…") WeatherStatus = "";
            }
        }
        Modified();
    }
}
