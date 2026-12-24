using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.Views;

internal sealed class ReportWindow : StudioDialog
{
    private readonly BitmapSource _frame;
    private readonly ComboBox _picker = new() { Margin = new Thickness(3,6,3,2) };
    private readonly Image _preview = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock _count = Label("",14), _hint = Label("",13), _status = Label("",13);
    private readonly Button _review, _export, _save;
    private readonly ProgressBar _progress = new() { Minimum = 0, Maximum = 9, Height = 4, Margin = new Thickness(4) };
    private bool _busy;
    private bool _reviewing;
    private int _revision;
    internal string? DirectoryName { get; private set; }
    private ReportFigure SelectedFigure => ReportAlbum.Figures[_picker.SelectedIndex];
    private string? CurrentPath => DirectoryName is { } dir ? Path.Combine(dir,SelectedFigure.Name) : null;

    internal static BitmapSource Capture(Window owner)
    {
        if (owner.Content is not FrameworkElement surface || surface.ActualWidth <= 0 || surface.ActualHeight <= 0)
            throw new InvalidOperationException("Сначала откройте нужную страницу.");
        double scale = Math.Min(2,Math.Min(2560/surface.ActualWidth,1600/surface.ActualHeight));
        int width = Math.Max(1,(int)Math.Round(surface.ActualWidth*scale));
        int height = Math.Max(1,(int)Math.Round(surface.ActualHeight*scale));
        var drawing = new DrawingVisual();
        using (var ctx = drawing.RenderOpen())
        {
            var area = new Rect(0,0,width,height);
            ctx.DrawRectangle(Brushes.White,null,area);
            ctx.DrawRectangle(owner.Background,null,area);
            ctx.DrawRectangle(new VisualBrush(surface) { Stretch = Stretch.Fill, AutoLayoutContent = false,
                ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(surface.RenderSize) },null,area);
        }
        var bitmap = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }

    internal ReportWindow(Window owner, string? directory) : base(owner,"Снимки для отчёта",930,758)
    {
        _frame = Capture(owner);
        DirectoryName = directory;
        var title = Label("Снимки для отчёта",23);
        title.FontWeight = FontWeights.SemiBold;
        var header = new DockPanel();
        DockPanel.SetDock(_count,Dock.Right);
        _count.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(_count);
        header.Children.Add(title);
        Docked(header,Dock.Top);
        _progress.SetResourceReference(ForegroundProperty,"CranberryBrush");
        Docked(_progress,Dock.Top);
        Docked(_picker,Dock.Top);
        Docked(_hint,Dock.Top);
        var buttons = new WrapPanel();
        buttons.Children.Add(ActionButton("Папка снимков",ChooseFolder));
        buttons.Children.Add(_review = ActionButton("Сверить с файлом",Review));
        buttons.Children.Add(_save = ActionButton("Сохранить кадр",SaveFrame,true));
        buttons.Children.Add(_export = ActionButton("Собрать DOCX",Export));
        buttons.Children.Add(ActionButton("Вернуться",Close));
        Docked(buttons,Dock.Bottom);
        _status.MaxHeight = 65;
        _status.TextTrimming = TextTrimming.CharacterEllipsis;
        Docked(_status,Dock.Bottom);
        var surround = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(6),
            BorderThickness = new Thickness(1), Child = _preview };
        surround.SetResourceReference(BorderBrushProperty,"LineBrush");
        surround.SetResourceReference(BackgroundProperty,"CardBrush");
        Body.Children.Add(surround);
        _picker.SelectionChanged += (_,_) => { if (_picker.SelectedIndex >= 0) Display(); };
        Reload();
    }

    private void Reload(int? keep = null)
    {
        _picker.Items.Clear();
        int count = 0, next = -1;
        foreach (var f in ReportAlbum.Figures)
        {
            bool exists = DirectoryName is { } dir && File.Exists(Path.Combine(dir,f.Name));
            if (exists) count++;
            else if (next == -1) next = f.Number - 1;
            _picker.Items.Add((exists ? "✓   " : "○   ") + f.Title);
        }
        _count.Text = $"{count} из 9 файлов";
        _progress.Value = count;
        _export.IsEnabled = count == 9;
        _picker.SelectedIndex = keep ?? (next < 0 ? 0 : next);
        Display();
    }

    private void Status(string message)
    {
        _status.Text = message;
        _status.ToolTip = message;
    }

    private void Display()
    {
        _revision++;
        _reviewing = false;
        _preview.Source = _frame;
        _hint.Text = SelectedFigure.Hint;
        _review.IsEnabled = File.Exists(CurrentPath);
        _review.Content = "Сверить с файлом";
        _save.IsEnabled = true;
        Status($"Новый кадр окна   ·   {_frame.PixelWidth} × {_frame.PixelHeight}   ·   {SelectedFigure.Name}\n" +
            (DirectoryName ?? "Выберите папку. В кадре останется только окно приложения."));
    }

    private void ChooseFolder()
    {
        int selected = _picker.SelectedIndex;
        var dialog = new OpenFolderDialog { Title = "Папка для девяти снимков" };
        if (dialog.ShowDialog(this) != true) return;
        DirectoryName = dialog.FolderName;
        Reload(selected);
    }

    private async void Review()
    {
        if (_reviewing) { Display(); return; }
        if (CurrentPath is not { } path) return;
        int revision = ++_revision;
        try
        {
            var saved = await Task.Run(() => ReportAlbum.Read(path));
            if (revision != _revision || !IsVisible) return;
            _preview.Source = saved;
            _reviewing = true;
            _save.IsEnabled = false;
            _review.Content = "К новому кадру";
            Status($"Сохранённый снимок   ·   {saved.PixelWidth} × {saved.PixelHeight}\n{path}");
        }
        catch (Exception ex) { if (revision == _revision && IsVisible) Status("Снимок не прочитан. " + ex.Message); }
    }

    private async void SaveFrame()
    {
        if (_busy || _reviewing) return;
        if (DirectoryName == null) ChooseFolder();
        if (CurrentPath is not { } path) return;
        bool exists = File.Exists(path);
        if (exists && MessageBox.Show(this,"Заменить " + SelectedFigure.Name + " текущим кадром окна?",
            "Снимки",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (await Run(() => ScenePrint.Write(_frame,path,exists),"Записываю PNG…")) Close();
    }

    private async void Export()
    {
        if (_busy || DirectoryName is not { } folder) return;
        var source = new OpenFileDialog { Title = "Отчёт с девятью рамками или макетами", Filter = "Документ Word|*.docx" };
        if (source.ShowDialog(this) != true) return;
        var destination = new SaveFileDialog { Title = "Новая копия с рисунками", Filter = "Документ Word|*.docx",
            DefaultExt = ".docx", FileName = Path.GetFileNameWithoutExtension(source.FileName) + "_с_рисунками.docx" };
        if (destination.ShowDialog(this) != true) return;
        var input = source.FileName;
        var output = destination.FileName;
        if (await Run(() => ReportAlbum.Build(input,folder,output),"Проверяю рамки и вставляю снимки…"))
            Status("Копия сохранена. Проверьте подписи и обновите поля в Word.\n" + output);
    }

    private async Task<bool> Run(Action action,string message)
    {
        _busy = true;
        _revision++;
        Body.IsEnabled = false;
        Status(message);
        try { await Task.Run(action); return true; }
        catch (Exception ex) { Status("Не удалось завершить операцию. " + ex.Message); return false; }
        finally { Body.IsEnabled = true; _busy = false; }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_busy) e.Cancel = true;
        else _revision++;
        base.OnClosing(e);
    }
}
