using System.Windows;
using System.Windows.Controls;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class ShowOptionsWindow : StudioDialog
{
    public ShowPlan? Program { get; private set; }
    public ShowOptionsWindow(Window owner, EditorViewModel vm) : base(owner,"Премьера",580,710)
    {
        var panel = new StackPanel();
        static ComboBox Scenes(int index) => new() { ItemsSource = TemplateCatalog.All, DisplayMemberPath = "Name", SelectedIndex = index };
        var first = Scenes(0);
        var second = Scenes(1);
        var duration = new ComboBox { ItemsSource = new[] {60,80,100,120}, SelectedIndex = 1 };
        var greeting = new TextBox { Text = "С Новым годом!", MaxLength = 54 };
        var author = new TextBox { Text = "Макаренко Владислав Владимирович", MaxLength = 64 };
        var sound = new CheckBox { Content = "Куранты на громкости приложения", IsEnabled = vm.Advanced.SoundVolume > 0 };
        var weather = new CheckBox { Content = "Показать текущую погоду из проекта", IsEnabled = vm.CreateSettingsSnapshot().Weather && !string.IsNullOrWhiteSpace(vm.WeatherText) };
        panel.Children.Add(Label("Зимняя премьера",26));
        panel.Children.Add(Label("Две сцены, переход от дня к ночи, куранты и финальная подпись. Esc завершает показ. Проект и обои не меняются."));
        foreach (var (label,control) in new (string,Control)[] { ("Первая сцена",first),("После заката",second),
            ("Длительность в секундах",duration),("Поздравление",greeting),("Подпись",author) })
        {
            panel.Children.Add(Label(label));
            panel.Children.Add(control);
        }
        var diamond = new CheckBox { Content = "Diamond · ель, световые лучи, сияние и неон" };
        panel.Children.Add(diamond);
        panel.Children.Add(Label("Монтаж показа",19));
        panel.Children.Add(Label("Передвигайте отметки. При смене длительности время переходов пересчитывается. Последние 25 секунд отведены под салют и титры."));
        var overview = Label("");
        Slider Cue(string title,int min,int max,int value)
        {
            var slider = new Slider { Minimum=min,Maximum=max,TickFrequency=1,IsSnapToTickEnabled=true, Value=value };
            System.Windows.Automation.AutomationProperties.SetName(slider,title);
            panel.Children.Add(Label(title));
            panel.Children.Add(slider);
            return slider;
        }
        var lights = Cue("Зажечь гирлянду",19,29,25);
        var night = Cue("Перейти к ночи",30,39,35);
        var cut = Cue("Сменить сцену",40,51,45);
        var bells = Cue("Задержка курантов после начала салюта, с",0,8,3);
        var flakes = Cue("Интенсивность снега ночью",1,3,3);
        panel.Children.Add(overview);
        void DrawTimeline()
        {
            if (duration.SelectedItem is not int seconds) return;
            double unit = (seconds-25)/55d;
            overview.Text = $"Огни {unit*lights.Value:0.0} с   ·   Ночь {unit*night.Value:0.0} с   ·   Смена {unit*cut.Value:0.0} с\n" +
                $"Салют {seconds-25} с   ·   Куранты при включённом звуке {seconds-25+bells.Value:0} с   ·   Титры {seconds-10} с";
            lights.ToolTip = $"{unit*lights.Value:0.0} с";
            night.ToolTip = $"{unit*night.Value:0.0} с";
            cut.ToolTip = $"{unit*cut.Value:0.0} с";
        }
        foreach (var slider in new[] {lights,night,cut,bells})
        {
            slider.AutoToolTipPlacement = default;
            slider.ValueChanged += (_,_) => DrawTimeline();
        }
        duration.SelectionChanged += (_,_) => DrawTimeline();
        DrawTimeline();
        panel.Children.Add(sound);
        panel.Children.Add(weather);
        Docked(ActionButton("Начать показ",() =>
        {
            if (first.SelectedItem is not TemplateInfo a || second.SelectedItem is not TemplateInfo b || duration.SelectedItem is not int seconds) return;
            Program = new ShowPlan(a.Id,b.Id,seconds,author.Text.Trim(),
                string.IsNullOrWhiteSpace(greeting.Text) ? UserSettings.DefaultGreeting : greeting.Text.Trim(),
                sound.IsChecked == true,weather.IsChecked == true)
            {
                Diamond = diamond.IsChecked == true, LightsAt = (int)lights.Value, NightAt = (int)night.Value,
                CutAt = (int)cut.Value, BellsDelay = (int)bells.Value, Flakes = (int)flakes.Value
            };
            DialogResult = true;
        },true), Dock.Bottom);
        Body.Children.Add(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }
}
