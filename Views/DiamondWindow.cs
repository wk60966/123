using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class DiamondWindow : StudioDialog
{
    private readonly EditorViewModel _vm;
    private readonly TextBox _find = new() { Margin = new Thickness(3,3,3,10), MaxLength = 70 };
    private readonly TextBlock _hint = Label("");
    private readonly StackPanel _content = new();
    private readonly List<(FrameworkElement Item,string Title)> _items = new();
    private readonly TextBox _hex = new() { Width = 118, MaxLength = 7, VerticalContentAlignment = VerticalAlignment.Center };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    public static void Open(Window owner)
    {
        if (owner.DataContext is not MainViewModel main || !main.Desktop.CanEdit) return;
        try { new DiamondWindow(owner,main.Editor).ShowDialog(); }
        catch (Exception ex) { MessageBox.Show(owner,ex.Message,"Студия"); }
    }

    public DiamondWindow(Window owner, EditorViewModel vm) : base(owner,"Diamond · Студия",780,795)
    {
        _vm = vm;
        Docked(Label("DIAMOND    /    Студия",23),Dock.Top);
        Docked(Label("Поиск по командам и эффектам    ·    Ctrl+K",13),Dock.Top);
        AutomationProperties.SetName(_find,"Поиск по командам и эффектам");
        Docked(_find,Dock.Top);
        Docked(ActionButton("Готово",Close,true),Dock.Bottom);
        Docked(_hint,Dock.Bottom);
        _scroll.Content = _content;
        Body.Children.Add(_scroll);

        var themes = new WrapPanel();
        foreach (var theme in AppThemes.All)
        {
            var pick = ActionButton(theme.Name,() => { vm.Advanced.Theme = theme.Id; Describe(); });
            pick.BorderBrush = MediaLoader.BrushFromHex(theme.Accent);
            pick.BorderThickness = new Thickness(3,0,0,0);
            themes.Children.Add(pick);
        }
        Group("Тема окна",themes,string.Join(" ",AppThemes.All.Select(t=>t.Name)));
        var swatches = new WrapPanel();
        AutomationProperties.SetName(_hex,"Акцент в формате #RRGGBB");
        foreach (var rgb in new[] {"#64D5FF","#42F2BD","#FFC569","#FF879E","#CD9EFF","#818CFF","#DEFD8B","#ECEFF6"}
            .Concat(vm.Preview.Swatches).Distinct())
        {
            var button = ActionButton("",() => Choose(rgb));
            button.Content = new Border { Background = MediaLoader.BrushFromHex(rgb), CornerRadius = new CornerRadius(8),Width=23,Height=23 };
            button.ToolTip = rgb;
            button.Padding = new Thickness(5);
            AutomationProperties.SetName(button,"Акцент " + rgb);
            swatches.Children.Add(button);
        }
        var values = new WrapPanel();
        values.Children.Add(_hex);
        values.Children.Add(ActionButton("Применить цвет",() =>
        {
            if (WidgetSpec.IsColor(_hex.Text)) Choose(_hex.Text);
            else _hint.Text = "Введите шесть шестнадцатеричных цифр после #.";
        },true));
        values.Children.Add(ActionButton("Цвет темы",() => Choose("")));
        var palette = new StackPanel();
        palette.Children.Add(swatches);
        palette.Children.Add(values);
        Group("Акцент   /   готовые цвета и оттенки обоев",palette,"палитра hex");
        var presets = new WrapPanel();
        foreach (var mode in new[] { "Экономичный", "Сбалансированный", "Максимальный" })
            presets.Children.Add(ActionButton(mode,() =>
            {
                vm.ApplyQuality(mode);
                _hint.Text = $"Профиль «{mode}»   ·   предел {vm.Advanced.SnowFps} FPS. Шаг назад отменяет настройки графики.";
            }));
        Group("Производительность",presets,"графика fps качество");
        var tools = new WrapPanel();
        tools.Children.Add(ActionButton("Версии проекта",() => OpenShelf()));
        tools.Children.Add(ActionButton("До / после",() => new ComparisonWindow(this,vm).ShowDialog()));
        tools.Children.Add(ActionButton("Центр защиты",() =>
        {
            if (owner.DataContext is MainViewModel current) new ReadinessWindow(this,current).ShowDialog();
        }));
        tools.Children.Add(ActionButton("Во весь экран",() =>
        {
            if (owner.DataContext is MainViewModel main) { Close(); EditorView.OpenStage(owner,main,true); }
        }));
        void OpenShelf()
        {
            bool before = vm.InPreview;
            new ShelfWindow(this,vm).ShowDialog();
            if (!before && vm.InPreview)
            {
                if (owner.DataContext is MainViewModel current && !current.IsCompact)
                    current.SelectedNavigationItem = current.NavigationItems.First(n => ReferenceEquals(n.Page,vm));
                Close();
            }
        }
        Group("Показ и проекты",tools,"история сравнение приёмка диагностика презентация");
        var calendar = new StackPanel();
        var recipient = new TextBox { MaxLength=24,Margin=new Thickness(3),ToolTip="Имя получателя можно оставить пустым" };
        AutomationProperties.SetName(recipient,"Имя для открытки");
        calendar.Children.Add(Label("Имя получателя по желанию. Выберите день декабря для полноэкранной открытки. Пробел запускает салют с курантами при ненулевой громкости. Esc вернёт в студию."));
        calendar.Children.Add(recipient);
        var days = new System.Windows.Controls.Primitives.UniformGrid { Columns=7 };
        for (int i=1;i<=31;i++)
        {
            int day=i;
            var button=ActionButton(day.ToString("00"),() =>
            {
                if (owner.DataContext is not MainViewModel current) return;
                current.Demo.Stop();
                current.UpdatePreviewActivity(false);
                try
                {
                    new PresentationWindow(vm.Advanced.ReduceMotion,(int)vm.Advanced.SoundVolume,
                        DecemberCard.Scene(day,recipient.Text)) { Owner=this }.ShowDialog();
                }
                finally { current.UpdatePreviewActivity(owner.IsVisible); }
            },DateTime.Today.Month==12 && day==DateTime.Today.Day);
            button.ToolTip=DecemberCard.Wish(day,"");
            days.Children.Add(button);
        }
        calendar.Children.Add(days);
        var fold = new Expander { Header="Декабрь   /   31 персональная открытка",Content=calendar,Margin=new Thickness(4,8,4,14) };
        fold.SetResourceReference(ForegroundProperty,"TextBrush");
        _content.Children.Add(fold);
        _items.Add((fold,"календарь декабрь открытки имя праздник сюрприз поздравление"));
        Switch("Отражения гирлянды",()=>vm.Reflections,x=>vm.Reflections=x);
        Switch("Реакция украшений на курсор",()=>vm.Toys,x=>vm.Toys=x);
        Switch("Запотевшее стекло",()=>vm.Mist,x=>vm.Mist=x);
        Switch("Сетка редактора",() => vm.Preview.GridSnap,x => vm.Preview.GridSnap=x);
        Switch("Поля ярлыков и пересечения текста",() => vm.Preview.Warnings,x => vm.Preview.Warnings=x);
        Switch("График FPS WPF и памяти в редакторе",() => vm.Preview.Meter,x=>vm.Preview.Meter=x);
        Switch("Защита контраста текста",()=>vm.ContrastGuard,x=>vm.ContrastGuard=x);
        Switch("Снег",()=>vm.ShowSnow,x=>vm.ShowSnow=x);
        Switch("Параллакс",()=>vm.Parallax,x=>vm.Parallax=x);
        Switch("Передний план · ель",()=>vm.Tree,x=>vm.Tree=x);
        Switch("Световые лучи",()=>vm.Rays,x=>vm.Rays=x);
        Switch("Блики объектива",()=>vm.Lens,x=>vm.Lens=x);
        Switch("Иней по краям",()=>vm.Frost,x=>vm.Frost=x);
        Switch("Шлейф курсора",()=>vm.Trail,x=>vm.Trail=x);
        Switch("Северное сияние",()=>vm.Aurora,x=>vm.Aurora=x);
        Switch("Гирлянда",()=>vm.Garland,x=>vm.Garland=x);
        Switch("Освещение по времени суток",()=>vm.Daylight,x=>vm.Daylight=x);
        Switch("Плавная смена фона",()=>vm.Fade,x=>vm.Fade=x);
        Switch("Погода из кэша до выхода",()=>vm.OfflineWeather,x=>vm.OfflineWeather=x);
        _find.TextChanged += (_,_) =>
        {
            foreach (var (item,title) in _items)
                item.Visibility = title.Contains(_find.Text.Trim(),StringComparison.OrdinalIgnoreCase) ? Visibility.Visible : Visibility.Collapsed;
            _scroll.ScrollToHome();
            if (_items.All(i => i.Item.Visibility == Visibility.Collapsed)) _hint.Text = "Совпадений нет.";
            else Describe();
        };
        Activated += (_,_) =>
        {
            foreach (var (item,_) in _items)
                if (item is CheckBox { Tag: Func<bool> getter } box) box.IsChecked=getter();
        };
        Loaded += (_,_) => _find.Focus();
        Describe();
    }

    private void Group(string title,UIElement actions,string keywords)
    {
        var row = new StackPanel { Margin = new Thickness(0,0,0,10) };
        var heading = Label(title,16);
        heading.FontWeight = FontWeights.SemiBold;
        row.Children.Add(heading);
        row.Children.Add(actions);
        _content.Children.Add(row);
        _items.Add((row,title+" "+keywords));
    }

    private void Switch(string title,Func<bool> get,Action<bool> set)
    {
        var box = new CheckBox { Content=title, Margin=new Thickness(6,7,0,7), IsChecked=get(), Tag=get };
        box.Click += (_,_) => { set(box.IsChecked == true); box.IsChecked=get(); };
        box.IsVisibleChanged += (_,_) => { if (box.IsVisible) box.IsChecked=get(); };
        _content.Children.Add(box);
        _items.Add((box,title));
    }
    private void Choose(string rgb)
    {
        _vm.Advanced.Accent = rgb;
        Describe();
    }
    private void Describe()
    {
        var p = AppThemes.GetById(_vm.Advanced.Theme);
        var accent = _vm.Advanced.Accent;
        _hex.Text = accent.Length == 0 ? p.Accent : accent;
        var resolved = DiamondColors.Resolve(p,accent);
        _hint.Text = $"{p.Name}   ·   {resolved.Accent}" +
            (resolved.Accent == _hex.Text ? "" : "   ·   Яркость скорректирована для контраста.");
    }
}
