using System.IO;
using System.Windows;
using System.Windows.Controls;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class RecoveryWindow : StudioDialog
{
    private readonly MainViewModel _main;
    private readonly SceneRecovery _files;
    private readonly StackPanel _versions = new();
    private readonly StackPanel _actions = new();
    private readonly TextBlock _status = Label("");
    private readonly TextBlock _stamp = Label("", 13);
    private readonly Button _openPoint;
    private bool _busy, _closed;
    internal Task InitialScan { get; private set; } = Task.CompletedTask;
    internal int Cards => _versions.Children.Count;

    internal static void Open(Window owner)
    {
        if (owner.DataContext is not MainViewModel main || !main.Desktop.CanNavigate) return;
        try { new RecoveryWindow(owner, main).ShowDialog(); }
        catch (Exception ex) { MessageBox.Show(owner, ex.Message, "Копии проекта", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    internal RecoveryWindow(Window owner, MainViewModel main) : base(owner, "Копии проекта", 800, 764)
    {
        _main = main;
        _files = new(Path.GetDirectoryName(Path.GetFullPath(main.Settings.SettingsPath))!);
        Docked(Label("Копии проекта", 24), Dock.Top);
        var close = ActionButton("Закрыть", Close);
        close.HorizontalAlignment = HorizontalAlignment.Right;
        Docked(close, Dock.Bottom);
        _status.MaxHeight = 75;
        _status.TextTrimming = TextTrimming.CharacterEllipsis;
        Docked(_status, Dock.Bottom);
        var body = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _actions };
        Body.Children.Add(body);

        var featured = new StackPanel();
        featured.Children.Add(Label("Точка защиты", 19));
        featured.Children.Add(Label("Сохраните сцену для репетиции. Фотография войдёт в копию. Внешнее видео, плейлист, профили мониторов и параметры Windows в неё не входят."));
        featured.Children.Add(_stamp);
        var buttons = new WrapPanel();
        buttons.Children.Add(ActionButton("Сохранить точку", SavePoint, true));
        _openPoint = ActionButton("Открыть точку", OpenPoint);
        buttons.Children.Add(_openPoint);
        featured.Children.Add(buttons);
        _actions.Children.Add(PanelCard(featured));
        _actions.Children.Add(Label("Автоматические копии", 18));
        _actions.Children.Add(Label("Копия откроется в редакторе. «В проект» примет сцену, Esc вернёт ваш вариант. Для возврата исходных обоев Windows используйте раздел «Рабочий стол».", 13));
        _actions.Children.Add(_versions);
        UpdateStamp();
        Loaded += (_, _) => InitialScan = RunAsync(RefreshCopies);
        Closing += (_, e) => { if (_busy) e.Cancel = true; };
        Closed += (_, _) => _closed = true;
    }

    private static Border PanelCard(UIElement child)
    {
        var card = new Border
        {
            Child = child, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1),
            Margin = new Thickness(2, 4, 9, 6), Padding = new Thickness(13, 9, 13, 9)
        };
        card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        return card;
    }

    private void UpdateStamp()
    {
        var exists = File.Exists(_files.Point);
        _openPoint.IsEnabled = exists;
        _stamp.Text = exists
            ? $"Сохранена {File.GetLastWriteTime(_files.Point):dd.MM.yyyy  HH:mm}     ·     rehearsal.nrst"
            : "Точки пока нет. Обычное сохранение проекта её не заменяет.";
    }

    private async void Run(Func<Task> action) => await RunAsync(action);

    private async Task RunAsync(Func<Task> action)
    {
        if (_busy || _closed) return;
        var wasPreview = _main.Editor.InPreview;
        _busy = true;
        _actions.IsEnabled = false;
        _status.Text = "Проверяю локальные файлы…";
        try { await action(); }
        catch (Exception ex) { _status.Text = "Операция не завершена. " + ex.Message; }
        finally
        {
            _busy = false;
            _actions.IsEnabled = true;
        }
        if (!_closed && !wasPreview && _main.Editor.InPreview)
        {
            _main.SelectedNavigationItem = _main.NavigationItems.Single(n => ReferenceEquals(n.Page, _main.Editor));
            Close();
        }
    }

    private async Task RefreshCopies()
    {
        var copies = await Task.Run(_files.Inspect);
        _versions.Children.Clear();
        foreach (var item in copies)
        {
            var panel = new StackPanel();
            var stamp = item.Saved is { } time ? "    ·    " + time.ToString("dd.MM.yyyy  HH:mm") : "";
            panel.Children.Add(Label(item.Source.Caption + stamp, 15));
            panel.Children.Add(Label(item.Detail, 13));
            if (item.Scene is { } scene)
            {
                var open = ActionButton("Посмотреть в редакторе", () => Run(() =>
                {
                    Preview(scene);
                    return Task.CompletedTask;
                }));
                open.HorizontalAlignment = HorizontalAlignment.Left;
                panel.Children.Add(open);
            }
            var card = PanelCard(panel);
            card.ToolTip = item.Source.FileName;
            _versions.Children.Add(card);
        }
        _status.Text = $"Доступно автоматических копий — {copies.Count(i => i.Scene != null)} из {copies.Count}.";
    }

    private void SavePoint()
    {
        var replace = File.Exists(_files.Point);
        if (replace && MessageBox.Show(this, "Заменить точку защиты текущей сценой? Прежняя точка будет заменена после проверки новой.",
            Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        Run(() => WritePointAsync(replace));
    }

    private async Task WritePointAsync(bool replace)
    {
        var scene = _main.Editor.CreateSettingsSnapshot();
        await Task.Run(() => _files.SavePoint(scene, replace));
        UpdateStamp();
        _status.Text = "Сцена сохранена и повторно открыта для проверки. Рабочий стол остался прежним.";
    }

    internal async Task CheckNewPointAsync()
    {
        if (File.Exists(_files.Point)) throw new InvalidOperationException("Для проверки нужна пустая временная папка.");
        await RunAsync(() => WritePointAsync(false));
        if (!_openPoint.IsEnabled || !_stamp.Text.Contains("rehearsal.nrst", StringComparison.Ordinal))
            throw new InvalidOperationException("Точка защиты недоступна после записи. " + _status.Text);
        var saved = await _main.Editor.ReadPointAsync(_files);
        var before = _main.Editor.CreateSettingsSnapshot();
        _main.Editor.PreviewRecovery(saved);
        try
        {
            if (!_main.Editor.InPreview || _main.Editor.SelectedTemplate.Id != saved.Template)
                throw new InvalidOperationException("Редактор не открыл точку защиты.");
        }
        finally { _main.Editor.Revert(); }
        var restored = _main.Editor.CreateSettingsSnapshot();
        if (restored.Template != before.Template || restored.TimeFormat != before.TimeFormat ||
            restored.ShowSeconds != before.ShowSeconds || !restored.Widgets.SequenceEqual(before.Widgets))
            throw new InvalidOperationException("При отмене изменился исходный проект.");
    }

    private void OpenPoint() => Run(async () => Preview(await _main.Editor.ReadPointAsync(_files)));

    private void Preview(UserSettings scene)
    {
        if (!_main.Desktop.CanNavigate) throw new InvalidOperationException("Завершите операцию с рабочим столом.");
        _main.Editor.PreviewRecovery(scene);
    }
}
