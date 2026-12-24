using System.Windows.Input;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    private ICommand? _restoreClock;
    public ICommand RestoreClockCommand => _restoreClock ??= new RelayCommand(RestoreClock,
        () => !Preview.Gesturing && Preview.Widgets.Any(w => w.IsClock && !w.Locked));

    private void RestoreClock()
    {
        if (Preview.Gesturing || Preview.Widgets.FirstOrDefault(w => w.IsClock) is not { Locked: false } clock)
            return;

        var seed = WidgetCatalog.Build(new UserSettings { Template = _draft.Template }).Single(w => w.Kind == WidgetKind.Clock);
        seed.AutoInk = true;
        seed.Alias = clock.Alias;
        seed.Group = clock.Group;
        seed.Stack = Math.Min(128, Preview.Widgets.Where(w => !w.IsClock).Select(w => w.Stack).DefaultIfEmpty().Max() + 1);
        seed.Clamp();
        _draft.ShowSeconds = true;
        _draft.TimeFormat = DisplayOptions.Time24;
        clock.UpdateFrom(seed);
        Preview.Selected = clock;
        Preview.Layers.Refresh();
        Preview.RefreshClock(DateTimeOffset.UtcNow);
        OnPropertyChanged(nameof(ShowSeconds));
        OnPropertyChanged(nameof(TimeFormat));
        Modified();
        SaveStatus = "Часы восстановлены · 24 ч с секундами. Отменить — Ctrl+Z";
    }
}
