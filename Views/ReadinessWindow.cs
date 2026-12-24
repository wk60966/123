using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class ReadinessWindow : StudioDialog
{
    private readonly MainViewModel _main;
    private readonly string _root;
    private readonly string _file;
    private readonly StackPanel _form = new();
    private readonly StackPanel _diagnostics = new();
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock _progress = Label("",15);
    private readonly Button _scan;
    private readonly Button _testTime;
    private readonly StackPanel _clocks = new();
    private readonly CancellationTokenSource _lifetime = new();
    private AcceptanceRun _run;
    private ReadinessItem[] _results = [];
    private DateTimeOffset? _time;
    private bool _closed;
    private bool _damaged;

    public static void Open(Window owner, bool rehearsal = false)
    {
        if (owner.DataContext is not MainViewModel vm) return;
        try { new ReadinessWindow(owner,vm,rehearsal).ShowDialog(); }
        catch (Exception ex) { MessageBox.Show(owner,ex.Message,"Центр защиты",MessageBoxButton.OK,MessageBoxImage.Warning); }
    }

    public ReadinessWindow(Window owner, MainViewModel main, bool rehearsal = false) : base(owner,"Центр защиты · 100.0",850,812)
    {
        _main = main;
        _root = Path.GetDirectoryName(Path.GetFullPath(main.Settings.SettingsPath))!;
        _file = AcceptanceRun.Location(_root);
        try { _run = AcceptanceRun.Load(_file); }
        catch (Exception)
        {
            _damaged = true;
            _run = new();
        }

        Docked(Label("Центр защиты",24),Dock.Top);
        Docked(_progress,Dock.Top);
        var tabs = new WrapPanel();
        _scan = ActionButton("Проверить ПК",StartScan,true);
        tabs.Children.Add(_scan);
        _testTime = ActionButton("Проверить часы", CheckTime);
        tabs.Children.Add(_testTime);
        tabs.Children.Add(ActionButton("Диагностика",() => ShowPanel(_diagnostics)));
        tabs.Children.Add(ActionButton("Приёмка · 9",() => ShowPanel(_form)));
        Docked(tabs,Dock.Top);
        var footer = new WrapPanel { Margin = new Thickness(0,8,0,0) };
        footer.Children.Add(ActionButton("Сохранить",() => SaveProtocol(),true));
        footer.Children.Add(ActionButton("Экспорт HTML",ExportProtocol));
        footer.Children.Add(ActionButton("Сбросить оценки",ResetProtocol));
        footer.Children.Add(ActionButton("Закрыть",Close));
        Docked(footer,Dock.Bottom);
        _scroll.Margin = new Thickness(0,8,0,0);
        Body.Children.Add(_scroll);
        _diagnostics.Children.Add(Label("Нажмите «Проверить ПК», чтобы посмотреть параметры экранов, состояние Проводника, ресурсов и копии фона. Проверка не применяет сцену и не запрашивает погоду."));
        _diagnostics.Children.Add(Label("Для показа без замены обоев включите «Режим защиты» в основном окне. Для автономного запуска используйте Start-Defense.cmd из распакованного комплекта."));
        if (rehearsal)
        {
            _diagnostics.Children.Insert(0,Card(Label("Репетиция   /   Погода из кэша. Автозапуск слоя пропущен. Автосохранение проекта отключено до ручного сохранения. Чтобы показать только временный слой, закройте это окно и подтвердите «Режим защиты».")));
        }
        BuildForm();
        ShowPanel(_diagnostics);
        Closing += (_,e) =>
        {
            if (!_run.Dirty) return;
            var choice = MessageBox.Show(this,"Сохранить изменения для следующего запуска? Кнопка «Нет» закроет окно без сохранения.","Протокол приёмки",
                MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.Cancel);
            e.Cancel = choice == MessageBoxResult.Cancel || (choice == MessageBoxResult.Yes && !SaveProtocol());
        };
        Closed += (_,_) =>
        {
            _closed = true;
            _lifetime.Cancel();
            _lifetime.Dispose();
        };
    }

    private async void CheckTime()
    {
        if (_closed || !_testTime.IsEnabled) return;
        var token = _lifetime.Token;
        _testTime.IsEnabled = false;
        _clocks.Children.Clear();
        ShowPanel(_clocks);
        var result = Label("Проверяю отрисовку, секунды и возврат из паузы…");
        _clocks.Children.Add(Card(result));
        _clocks.Children.Add(Label("Проверка использует временную сцену. Для действующего рабочего стола она читает показания слоёв без изменения проекта и обоев."));
        try
        {
            try { result.Text = await ClockVerification.VerifyAsync(token); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result.Text = "Пробная сцена · " + ex.Message;
            }
            token.ThrowIfCancellationRequested();
            var status = Label("Читаю показания рабочего стола…");
            _clocks.Children.Add(status);
            async Task<ClockReading[]> Read() =>
                await _main.Desktop.ReadClocksAsync().WaitAsync(TimeSpan.FromSeconds(4), token);
            var first = await Read();
            if (first.Length == 0)
            {
                status.Text = "Живой слой не запущен. Для проверки включите режим защиты и запустите временный показ. Статичный фон не содержит часов.";
                return;
            }
            await Task.Delay(1650, token);
            var last = await Read();
            token.ThrowIfCancellationRequested();
            status.Text = "Рабочий стол · одна сцена может использоваться на нескольких экранах.";
            if (last.Length != first.Length)
            {
                status.Text = "Набор сцен изменился. Повторите проверку.";
                return;
            }
            for (int i = 0; i < last.Length; i++)
            {
                var current = last[i];
                var issue = current.ProblemSince(first[i]);
                var summary = issue ?? (first[i].Text + " → " + current.Text +
                    (current.Seconds ? "   ·   есть обновления" : "   ·   таймер работает, секунды скрыты"));
                _clocks.Children.Add(Card(Label($"Сцена {i+1}   /   {summary}"), issue != null));
            }
            _clocks.Children.Add(Label("Сверьте видимые цифры или стрелки с системными часами. Эта проверка не видит, перекрывает ли Проводник окно слоя."));
        }
        catch (OperationCanceledException) when (_closed) { }
        catch (Exception ex)
        {
            if (!_closed) _clocks.Children.Add(Card(Label("Не удалось завершить проверку рабочего стола. " + ex.Message), true));
        }
        finally { if (!_closed) _testTime.IsEnabled = true; }
    }

    internal void ShowChecklist() => ShowPanel(_form);

    private void ShowPanel(StackPanel panel)
    {
        _scroll.Content = panel;
        _scroll.ScrollToHome();
    }

    private void UpdateSummary()
    {
        _progress.Text = _run.Summary + (_run.Dirty ? "   ·   Есть изменения" : "") +
            (_damaged ? "\nСтарый протокол недоступен. При сохранении будет предложено создать новый." : "");
    }

    private static Border Card(UIElement content, bool warn = false)
    {
        var card = new Border
        {
            Child = content, CornerRadius = new CornerRadius(10), Margin = new Thickness(3,3,9,6),
            BorderThickness = new Thickness(1), Padding = new Thickness(10,6,10,7)
        };
        card.SetResourceReference(BorderBrushProperty,warn ? "CranberryBrush" : "LineBrush");
        return card;
    }

    private void BuildForm()
    {
        _form.Children.Clear();
        _form.Children.Add(Label("Отмечайте только проверенные действия. Результаты для этой сборки и версии Windows хранятся отдельно от проекта. Для печати откройте экспортированный HTML."));
        foreach (var step in AcceptanceRun.Steps)
        {
            var row = _run[step.Id];
            var content = new StackPanel();
            var heading = Label($"{step.Id:00}   {step.Title}   ·   {step.Requirements}",15);
            heading.FontWeight = FontWeights.SemiBold;
            content.Children.Add(heading);
            content.Children.Add(Label(step.Procedure));
            var status = new ComboBox
            {
                ItemsSource = Enum.GetValues<Verdict>().Select(AcceptanceRun.Caption).ToArray(),
                SelectedIndex = (int)row.Status, MinWidth = 142, HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(4,0,4,4)
            };
            AutomationProperties.SetName(status,"Результат — " + step.Title);
            content.Children.Add(status);
            var note = new TextBox
            {
                Text = row.Note, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, MaxLength = AcceptanceRun.Limit,
                MaxLines = 5, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(4),
                ToolTip = "Что наблюдали на ПК. До 600 символов. Текст будет виден в HTML."
            };
            AutomationProperties.SetName(note,"Наблюдения — " + step.Title);
            content.Children.Add(Label("Наблюдения для протокола",12));
            content.Children.Add(note);
            var card = Card(content,row.Status == Verdict.Failed);
            void Record()
            {
                if (status.SelectedIndex < 0) return;
                _run.Set(step.Id,(Verdict)status.SelectedIndex,note.Text);
                card.SetResourceReference(BorderBrushProperty,status.SelectedIndex == (int)Verdict.Failed ? "CranberryBrush" : "LineBrush");
                UpdateSummary();
            }
            status.SelectionChanged += (_,_) => Record();
            note.TextChanged += (_,_) => Record();
            _form.Children.Add(card);
        }
        UpdateSummary();
    }

    private async void StartScan()
    {
        _scan.IsEnabled = false;
        _scan.Content = "Проверка…";
        _results = [];
        _time = null;
        ShowPanel(_diagnostics);
        _diagnostics.Children.Clear();
        _diagnostics.Children.Add(Label("Чтение параметров и сверка контрольных сумм…"));
        try
        {
            var scale = (int)Math.Round(VisualTreeHelper.GetDpi(this).DpiScaleX * 100);
            int tier = RenderCapability.Tier >> 16;
            bool offline = _main.Editor.OfflineWeather, defense = _main.Desktop.Defense, running = _main.Desktop.IsLayerRunning;
            var rows = await Task.Run(() => Readiness.Scan(_root,tier,scale,offline,defense,running));
            if (_closed) return;
            _results = rows;
            _time = DateTimeOffset.Now;
            _diagnostics.Children.Clear();
            _diagnostics.Children.Add(Label($"Снимок на {_time:HH:mm:ss}   ·   Требуют внимания {rows.Count(x => x.Attention)}. Оценки приёмки не изменены."));
            foreach (var row in rows)
            {
                var panel = new StackPanel();
                var title = Label((row.Attention ? "Проверить   /   " : "") + row.Title,15);
                title.FontWeight = FontWeights.SemiBold;
                panel.Children.Add(title);
                panel.Children.Add(Label(row.Detail));
                _diagnostics.Children.Add(Card(panel,row.Attention));
            }
        }
        catch (Exception ex)
        {
            if (_closed) return;
            _diagnostics.Children.Clear();
            _diagnostics.Children.Add(Label("Проверка прервана. " + ex.Message));
        }
        finally
        {
            if (!_closed) { _scan.Content = "Повторить проверку"; _scan.IsEnabled = true; }
        }
    }

    private bool SaveProtocol()
    {
        try
        {
            if (_damaged && File.Exists(_file))
            {
                if (MessageBox.Show(this,"Сохранить прежний протокол отдельной копией и записать новый?","Протокол",
                    MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No) != MessageBoxResult.Yes) return false;
                File.Copy(_file,_file + "." + Guid.NewGuid().ToString("N") + ".bak");
            }
            _run.Save(_file);
            _damaged = false;
            UpdateSummary();
            _progress.Text += "   ·   Сохранено";
            return true;
        }
        catch (Exception ex) { MessageBox.Show(this,ex.Message,"Сохранение не удалось"); return false; }
    }

    private void ResetProtocol()
    {
        if (MessageBox.Show(this,"Сбросить все оценки и примечания в окне? Файл обновится только после сохранения.","Новая проверка",
            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
        foreach (var step in AcceptanceRun.Steps) _run.Set(step.Id,Verdict.Pending,"");
        BuildForm();
        ShowChecklist();
    }

    private void ExportProtocol()
    {
        try
        {
            var dialog = new SaveFileDialog { Filter = "Протокол HTML|*.html", DefaultExt = ".html",
                FileName = $"Приёмка-100.0-{DateTime.Now:yyyyMMdd-HHmmss}.html", OverwritePrompt = true };
            if (dialog.ShowDialog(this) != true) return;
            _run.Export(dialog.FileName,_results,_time);
            UpdateSummary();
            _progress.Text += "   ·   HTML записан";
        }
        catch (Exception ex) { MessageBox.Show(this,ex.Message,"Экспорт не удался"); }
    }
}
