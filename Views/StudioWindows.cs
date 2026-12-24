using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal class StudioDialog : Window
{
    protected readonly DockPanel Body = new() { Margin = new Thickness(22) };
    protected StudioDialog(Window owner, string title, int width, int height)
    {
        Owner = owner;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Title = title;
        Width = Math.Min(width,SystemParameters.WorkArea.Width * .93);
        Height = Math.Min(height,SystemParameters.WorkArea.Height * .92);
        MinWidth = Math.Min(450,Width);
        MinHeight = Math.Min(350,Height);
        SetResourceReference(BackgroundProperty,"WindowBackgroundBrush");
        SetResourceReference(ForegroundProperty,"TextBrush");
        Content = Body;
        PreviewKeyDown += (_,e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
    }

    protected static Button ActionButton(string caption, Action action, bool primary = false)
    {
        var b = new Button { Content = caption, Margin = new Thickness(3), FontSize = 13, Padding = new Thickness(12,7,12,7) };
        b.SetResourceReference(StyleProperty,primary ? "PrimaryButtonStyle" : "SecondaryButtonStyle");
        b.Click += (_,_) => action();
        return b;
    }

    protected void Docked(UIElement child, Dock side)
    {
        DockPanel.SetDock(child,side);
        Body.Children.Add(child);
    }

    protected static TextBlock Label(string caption, int size = 14) => new()
    { Text = caption, TextWrapping = TextWrapping.Wrap, FontSize = size, Margin = new Thickness(4,5,4,8) };
}

internal sealed class ComparisonWindow : StudioDialog
{
    public ComparisonWindow(Window owner, EditorViewModel vm) : base(owner,"Сравнение",1120,750)
    {
        var before = vm.Before;
        var current = vm.CreateSettingsSnapshot();
        var original = ScenePrint.Render(before ?? current,vm.BeforeWeather,1600,before == null);
        var edited = ScenePrint.Render(current,vm.WeatherText,1600);
        Docked(Label(before == null ? "Исходное фото    /    Композиция" : "Начало предпросмотра    /    Сейчас",22),Dock.Top);
        Docked(Label("Перетащите линию или двигайте ползунок стрелками. Esc закроет сравнение."),Dock.Bottom);
        var slider = new Slider { Minimum = 0, Maximum = 100, Value = 50, SmallChange = 1, LargeChange = 10, Margin = new Thickness(0,14,0,4) };
        Docked(slider,Dock.Bottom);
        var grid = new Grid { Width = 1280, Height = 720, ClipToBounds = true, Cursor = Cursors.SizeWE };
        var cut = new RectangleGeometry();
        var divider = new Border { Background = Brushes.White, Width = 3, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false };
        grid.Children.Add(new Image { Source = edited });
        grid.Children.Add(new Image { Source = original, Clip = cut });
        grid.Children.Add(divider);
        void Draw()
        {
            var x = 12.8 * slider.Value;
            cut.Rect = new Rect(0,0,x,720);
            divider.Margin = new Thickness(Math.Min(1277,x),0,0,0);
        }
        slider.ValueChanged += (_,_) => Draw();
        grid.MouseLeftButtonDown += (_,e) => { grid.CaptureMouse(); slider.Value = e.GetPosition(grid).X / 12.8; };
        grid.MouseMove += (_,e) => { if (grid.IsMouseCaptured) slider.Value = e.GetPosition(grid).X / 12.8; };
        grid.MouseLeftButtonUp += (_,_) => grid.ReleaseMouseCapture();
        Body.Children.Add(new Viewbox { Child = grid });
        Draw();
        Loaded += (_,_) => slider.Focus();
    }
}

internal sealed class ShelfWindow : StudioDialog
{
    private readonly EditorViewModel _vm;
    private readonly ProjectShelf _shelf;
    private readonly WrapPanel _cards = new();
    private readonly TextBox _search = new() { Width = 200, MaxLength = 64 };
    private readonly CheckBox _favorites = new() { Content = "Только избранные", Margin = new Thickness(12,4,0,4) };
    private readonly TextBlock _status = Label("");
    private readonly TextBox _title = new() { Width = 235, MaxLength = 64 };
    private IReadOnlyList<ShelfItem> _items = Array.Empty<ShelfItem>();
    private int _page;
    private readonly Button _next, _back;
    public ShelfWindow(Window owner, EditorViewModel vm) : base(owner,"Мои проекты",990,720)
    {
        _vm = vm;
        _shelf = vm.Shelf;
        _title.Text = vm.SelectedTemplate.Name;
        Docked(Label("Мои проекты",25), Dock.Top);
        var add = new WrapPanel();
        add.Children.Add(_title);
        add.Children.Add(ActionButton("Сохранить новую версию", Save,true));
        Docked(add,Dock.Top);
        Docked(Label("Хранятся локально. Каждое сохранение создаёт отдельную копию с фотографией, без видео и плейлиста."), Dock.Top);
        var filter = new WrapPanel();
        filter.Children.Add(Label("Поиск"));
        filter.Children.Add(_search);
        filter.Children.Add(_favorites);
        Docked(filter,Dock.Top);
        _back = ActionButton("←",() => { _page--; RefreshCards(); });
        _next = ActionButton("→",() => { _page++; RefreshCards(); });
        var nav = new WrapPanel();
        nav.Children.Add(_back);
        nav.Children.Add(_next);
        nav.Children.Add(_status);
        Docked(nav,Dock.Bottom);
        Body.Children.Add(new ScrollViewer { Content = _cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        _search.TextChanged += (_,_) => LoadShelf();
        _favorites.Click += (_,_) => LoadShelf();
        LoadShelf();
    }

    private void Save()
    {
        try
        {
            var scene = _vm.CreateSettingsSnapshot();
            _shelf.Add(_title.Text,scene,ScenePrint.Render(scene,_vm.WeatherText,480));
            _favorites.IsChecked = false;
            _search.Clear();
            LoadShelf();
        }
        catch (Exception ex) { MessageBox.Show(this,ex.Message,"Не удалось сохранить копию"); }
    }

    private void LoadShelf()
    {
        try
        {
            _items = _shelf.Find(_search.Text,_favorites.IsChecked == true);
            _page = 0;
            RefreshCards();
        }
        catch (Exception ex) { _status.Text = ex.Message; }
    }

    private void RefreshCards()
    {
        _cards.Children.Clear();
        _back.IsEnabled = _page > 0;
        _next.IsEnabled = (_page+1)*12 < _items.Count;
        _status.Text = $"Проектов — {_items.Count}   /   Страница {_page+1}" + (_vm.InPreview ? "   ·   Сначала завершите предпросмотр для открытия" : "");
        if (_items.Count == 0) _cards.Children.Add(Label("Здесь появятся сохранённые версии ваших сцен.",17));
        foreach (var item in _items.Skip(_page*12).Take(12))
        {
            var stack = new StackPanel();
            var card = new Border { Width = 286, CornerRadius = new CornerRadius(14), Padding = new Thickness(10), Margin = new Thickness(5,12,5,3), Child = stack };
            card.SetResourceReference(Border.BackgroundProperty,"CardBrush");
            try
            {
                if (new FileInfo(item.Preview).Length > 4_000_000) throw new InvalidDataException();
                var bitmap = new BitmapImage();
                using var input = File.OpenRead(item.Preview);
                bitmap.BeginInit();
                bitmap.StreamSource = input;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 480;
                bitmap.EndInit();
                bitmap.Freeze();
                stack.Children.Add(new Image { Source = bitmap, Height = 150, Stretch = Stretch.UniformToFill });
            }
            catch (Exception) { stack.Children.Add(Label("Миниатюра недоступна")); }
            stack.Children.Add(Label(item.Title,17));
            stack.Children.Add(Label(item.Created.ToString("dd.MM.yyyy   ·   HH:mm:ss"),12));
            var buttons = new WrapPanel();
            var open = ActionButton("Открыть",() =>
            {
                _vm.OpenFile(item.Archive);
                if (_vm.InPreview) Close();
            },true);
            open.IsEnabled = !_vm.InPreview;
            buttons.Children.Add(open);
            buttons.Children.Add(ActionButton(item.Favorite ? "★ Убрать" : "☆ В избранное",() =>
            {
                try { _shelf.Toggle(item); LoadShelf(); }
                catch (Exception ex) { _status.Text = ex.Message; }
            }));
            stack.Children.Add(buttons);
            stack.Children.Add(ActionButton("Показать в папке",() =>
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe") { ArgumentList = { item.DirectoryName } }); }
                catch (Exception ex) { _status.Text = ex.Message; }
            }));
            _cards.Children.Add(card);
        }
    }
}
