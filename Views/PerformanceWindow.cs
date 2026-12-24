using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class PerformanceWindow : StudioDialog
{
    private const double MiB = 1048576d;
    private readonly PerformanceSession _session;
    private readonly WrapPanel _starts = new();
    private readonly TextBlock _state = Label("", 14);
    private readonly TextBlock _cpu = Label("—", 22);
    private readonly TextBlock _ram = Label("—", 22);
    private readonly TextBlock _gc = Label("—", 22);
    private readonly TextBlock _compare = Label("", 14);
    private readonly TextBlock _details = Label("", 13);
    private readonly Button _stop, _export;
    private readonly LoadGraph _graph = new() { Height = 96, Margin = new Thickness(5, 6, 8, 6) };

    internal static void Open(DependencyObject sender)
    {
        if ((sender as Window ?? Window.GetWindow(sender)) is not { DataContext: MainViewModel main } owner) return;
        try { new PerformanceWindow(owner, main.Performance).ShowDialog(); }
        catch (Exception ex) { MessageBox.Show(owner, ex.Message, "Нагрузка", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    internal PerformanceWindow(Window owner, PerformanceSession session) : base(owner, "Нагрузка приложения", 760, 718)
    {
        _session = session;
        Docked(Label("Нагрузка приложения", 24), Dock.Top);
        var bottom = new WrapPanel();
        _stop = ActionButton("Завершить замер", _session.Stop);
        _export = ActionButton("Экспорт CSV", Export);
        bottom.Children.Add(_stop);
        bottom.Children.Add(_export);
        bottom.Children.Add(ActionButton("Закрыть окно", Close));
        Docked(bottom, Dock.Bottom);
        var content = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
        Body.Children.Add(new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        content.Children.Add(Label("Запустите замер и закройте это окно. Можно менять сцену или свернуть редактор. Вернитесь сюда за результатом. В памяти остаются два последних замера.", 13));
        foreach (var seconds in new[] { 30, 60, 300 })
        {
            var title = seconds == 30 ? "30 секунд" : seconds == 60 ? "1 минута" : "5 минут";
            _starts.Children.Add(ActionButton(title, () => _session.Start(seconds), seconds == 30));
        }
        content.Children.Add(_starts);
        content.Children.Add(_state);
        var grid = new UniformGrid { Columns = 3 };
        grid.Children.Add(Tile("CPU · среднее", _cpu));
        grid.Children.Add(Tile("RAM · пик", _ram));
        grid.Children.Add(Tile("Сборки GC 2", _gc));
        content.Children.Add(grid);
        content.Children.Add(Label("Загрузка процессора   /   0–100 %", 13));
        content.Children.Add(_graph);
        content.Children.Add(_details);
        content.Children.Add(_compare);
        content.Children.Add(Label("Все окна и слои процесса учитываются вместе. Шаги анимации могут выполняться сразу на нескольких экранах. Для сравнения повторите замер той же длительности. CSV сохраняется только по вашей команде.", 12));
        Loaded += (_, _) => { _session.Changed -= Refresh; _session.Changed += Refresh; Refresh(); };
        Closed += (_, _) => _session.Changed -= Refresh;
        Refresh();
    }

    private static Border Tile(string heading, TextBlock value)
    {
        var stack = new StackPanel();
        var caption = Label(heading, 12);
        caption.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
        stack.Children.Add(caption);
        stack.Children.Add(value);
        var box = new Border { Child = stack, Margin = new Thickness(3), CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1), Padding = new Thickness(9, 6, 9, 6) };
        box.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        box.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return box;
    }

    private void Refresh()
    {
        var run = _session.Current;
        _starts.IsEnabled = !_session.Running;
        _stop.IsEnabled = _session.Running;
        _export.IsEnabled = !_session.Running && run is { Rows.Count: > 0 };
        var elapsed = run?.Elapsed ?? 0;
        _state.Text = _session.Error.Length > 0 ? _session.Error :
            _session.Running ? $"Идёт замер   ·   {elapsed:F0} из {_session.Duration} с" :
            run == null ? "Выберите длительность замера." : $"Замер завершён   ·   {run.Elapsed:F1} с";
        _graph.Display(run);
        if (run is not { Rows.Count: > 0 })
        {
            _cpu.Text = _ram.Text = _gc.Text = "—";
            _details.Text = _compare.Text = "";
            return;
        }
        var result = run.Total;
        _cpu.Text = $"{result.Cpu:F1} %";
        _ram.Text = $"{run.PeakWorking / MiB:F0} МиБ";
        _gc.Text = result.Gen2.ToString();
        var c = result.Counts;
        _details.Text = $"RAM в конце интервала   {result.Working/MiB:F1} МиБ   ·   изменение {run.WorkingChange/MiB:+0.0;-0.0;0.0} МиБ\n" +
            $"Выделено .NET   {result.Allocated / MiB / result.Seconds:F2} МиБ/с   ·   коррекций CPU {c.Colors}\n" +
            $"Шаги снега {c.Snow}   ·   эффекты {c.Effects}   ·   циферблат {c.Dial}   ·   чтения курсора {c.Cursor}";
        if (_session.Previous is not { Rows.Count: > 0 } previous)
        {
            _compare.Text = "Запустите второй замер для сравнения.";
            return;
        }
        var prior = previous.Total;
        _compare.Text = $"Предыдущий замер   ·   {prior.Seconds:F1} с   ·   CPU {prior.Cpu:F1} %   ·   пик {previous.PeakWorking/MiB:F0} МиБ";
        if (!_session.Running && Math.Abs(prior.Seconds - result.Seconds) <= Math.Max(1, prior.Seconds * .05))
            _compare.Text += $"\nРазница CPU {result.Cpu - prior.Cpu:+0.0;-0.0;0.0} п. п.   ·   пик RAM {(run.PeakWorking-previous.PeakWorking)/MiB:+0.0;-0.0;0.0} МиБ";
    }

    private void Export()
    {
        if (_session.Running || _session.Current is not { Rows.Count: > 0 } run) return;
        var dialog = new SaveFileDialog { Filter = "Таблица CSV (*.csv)|*.csv", DefaultExt = ".csv",
            FileName = $"Winter-Load-{DateTime.Now:yyyyMMdd-HHmmss}.csv", OverwritePrompt = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if (!string.Equals(Path.GetExtension(dialog.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Выберите расширение .csv.");
            run.Export(dialog.FileName);
            _state.Text = "Сохранено   ·   " + Path.GetFileName(dialog.FileName);
        }
        catch (Exception ex) { _state.Text = "Не удалось записать CSV. " + ex.Message; }
    }

    private sealed class LoadGraph : FrameworkElement
    {
        private PerformanceRun? _run;
        internal void Display(PerformanceRun? run) { _run = run; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            var grid = new Pen(TryFindResource("LineBrush") as Brush ?? Brushes.Gray, 1);
            for (var i = 0; i <= 4; i++)
            {
                var y = ActualHeight * i / 4;
                dc.DrawLine(grid, new Point(0, y), new Point(ActualWidth, y));
            }
            if (_run is not { Rows.Count: > 0 } run) return;
            var ink = TryFindResource("CranberryBrush") as Brush ?? Brushes.Teal;
            var line = new Pen(ink, 2);
            var prior = new Point(0, ActualHeight * (1 - run.Rows[0].Cpu / 100));
            double elapsed = 0;
            foreach (var item in run.Rows)
            {
                elapsed += item.Seconds;
                var point = new Point(ActualWidth * elapsed / run.Elapsed, ActualHeight * (1 - item.Cpu / 100));
                dc.DrawLine(line, prior, point);
                prior = point;
            }
            dc.DrawEllipse(ink, null, prior, 3, 3);
        }
    }
}
