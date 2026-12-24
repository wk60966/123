using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Views;

internal sealed class ScreenMapWindow : Window
{
    private readonly UserSettings _source;
    private readonly DisplayArea[] _screens;
    private readonly Canvas _map = new() { Width = 560, Height = 190 };
    private readonly TextBlock _info = new() { Foreground = Brushes.White, Margin = new Thickness(0,12,0,12), TextWrapping = TextWrapping.Wrap };
    private int _selected;
    private string Key => _screens[_selected].Key;
    public List<ScreenScene> Profiles { get; }

    public ScreenMapWindow(UserSettings source)
    {
        _source = source;
        Profiles = source.Profiles.ToList();
        _screens = DisplayArea.Read();
        Width = 660;
        Height = 500;
        Title = "Карта мониторов";
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(14,24,41));
        var column = new StackPanel { Margin = new Thickness(24) };
        column.Children.Add(new TextBlock { Text = "Выберите экран для сцены без смены обоев",
            Foreground = Brushes.White, FontSize = 21, FontWeight = FontWeights.SemiBold });
        column.Children.Add(_map);
        column.Children.Add(_info);
        var actions = new WrapPanel();
        void Add(string name, Action execute, bool enabled = true)
        {
            var button = new Button { Content = name, Margin = new Thickness(0,4,8,4), Padding = new Thickness(12,7,12,7), IsEnabled = enabled };
            button.Click += (_, _) => execute();
            actions.Children.Add(button);
        }
        Add("Закрепить текущую сцену", () =>
        {
            Profiles.RemoveAll(p => p.Screen == Key);
            Profiles.Add(ScreenScene.Capture(Key, _source));
            Draw();
        }, !source.Effects.Video && !source.Effects.Playlist);
        Add("Снять закрепление", () => { Profiles.RemoveAll(p => p.Screen == Key); Draw(); });
        Add("Сбросить все", () => { Profiles.Clear(); Draw(); });
        Add("Готово", () => DialogResult = true);
        column.Children.Add(actions);
        column.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightSteelBlue,
            Text = "Можно закрепить встроенный фон или импортированную фотографию. При утрате фото используется шаблон. Город общий. После изменения расположения мониторов проверьте карту." });
        Content = new ScrollViewer { Content = column, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        Draw();
    }

    private void Draw()
    {
        _map.Children.Clear();
        var left = _screens.Min(a => a.Left);
        var top = _screens.Min(a => a.Top);
        var width = _screens.Max(a => a.Left + a.Width) - left;
        var height = _screens.Max(a => a.Top + a.Height) - top;
        var scale = Math.Min(550d / width, 170d / height);
        for (int i = 0; i < _screens.Length; i++)
        {
            var index = i;
            var screen = _screens[i];
            var tile = new Button { Content = (i + 1).ToString(), Width = Math.Max(12, screen.Width * scale - 4),
                Height = Math.Max(12, screen.Height * scale - 4), Padding = new Thickness(0), MinWidth = 0, MinHeight = 0,
                Opacity = index == _selected ? 1 : .55, FontSize = 20, ToolTip = screen.Key };
            tile.Click += (_, _) => { _selected = index; Draw(); };
            Canvas.SetLeft(tile, (560 - width * scale) / 2 + (screen.Left - left) * scale);
            Canvas.SetTop(tile, (190 - height * scale) / 2 + (screen.Top - top) * scale);
            _map.Children.Add(tile);
        }
        var active = Profiles.LastOrDefault(p => p.Screen == Key);
        var name = active == null ? "Общая сцена" : (string.IsNullOrEmpty(active.Photo) ? TemplateCatalog.GetById(active.Template).Name : "Своё фото") + " · закреплено";
        _info.Text = $"Экран {_selected + 1}   ·   {_screens[_selected].Width} × {_screens[_selected].Height}   ·   {name}";
    }
}
