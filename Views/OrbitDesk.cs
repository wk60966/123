using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class OrbitDesk : StudioDialog
{
    private static readonly string[] Names=["Заметка","До события","Мировое время","Календарь","С памятной даты","Неделя","Фокус 25 / 5","Мысль дня","Луна","Расписание","Задачи","Год в процентах"];
    private readonly TextBox _name=new(){MaxLength=40}, _value=new(){MaxLength=96}, _hex=new(){MaxLength=7};
    private readonly ComboBox _mode=new(),_items=new();
    private readonly Slider _x=new(){Minimum=192,Maximum=1088},_y=new(){Minimum=60,Maximum=660},_size=new(){Minimum=14,Maximum=48};
    private readonly Slider _period=new(){Minimum=4,Maximum=90};
    private readonly TextBlock _hint=Label(""),_status=Label("");
    private readonly Image _preview=new(){Stretch=Stretch.Uniform};
    private readonly List<OrbitPanel> _panels;
    private readonly OrbitScore _original;
    private readonly EditorViewModel _vm;
    private readonly UserSettings _scene;
    private bool _updating;
    internal OrbitDesk(Window owner,EditorViewModel vm):base(owner,"Полярис · Карточки",1050,760)
    {
        _vm=vm;
        _scene=vm.CreateSettingsSnapshot();
        _original=_scene.Effects.Orbit??new OrbitScore();
        _panels=_original.Panels.ToList();
        _period.Value=_original.Period;
        var bottom=new WrapPanel();
        Docked(bottom,Dock.Bottom);
        bottom.Children.Add(ActionButton("В редактор",Commit,true));
        bottom.Children.Add(ActionButton("Предпросмотр",Draw));
        bottom.Children.Add(ActionButton("Закрыть без изменений",Close));
        Docked(_status,Dock.Bottom);
        var control=new StackPanel{Margin=new Thickness(4)};
        Docked(new ScrollViewer{Width=Math.Min(325,Width*.48),Content=control,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},Dock.Right);
        var left=new DockPanel{Margin=new Thickness(8)};
        Body.Children.Add(left);
        var title=Label("Полярис   /   Карточки",22);
        DockPanel.SetDock(title,Dock.Top);left.Children.Add(title);
        var guide=Label("Щёлкните по кадру, чтобы разместить карточку. Время обновляется при построении кадра. После добавления к сцене значения обновляются автоматически.",13);
        DockPanel.SetDock(guide,Dock.Bottom);left.Children.Add(guide);
        left.Children.Add(_preview);
        _preview.MouseLeftButtonDown+=(_,e)=>{
            if(_items.SelectedIndex<0||_preview.Source==null)return;
            var p=e.GetPosition(_preview);
            double f=Math.Min(_preview.ActualWidth/1280,_preview.ActualHeight/720);
            if(f<=0)return;
            _x.Value=640+(p.X-_preview.ActualWidth/2)/f;
            _y.Value=360+(p.Y-_preview.ActualHeight/2)/f;
            Draw();
        };
        void Add(string name,Control c){control.Children.Add(Label(name));control.Children.Add(c);}
        Add("Слой",_items);
        var row=new WrapPanel();control.Children.Add(row);
        row.Children.Add(ActionButton("Добавить",()=>{
            if(_panels.Count>=16){_status.Text="Не больше 16 карточек.";return;}
            if(!Store())return;
            _panels.Add(new OrbitPanel("note","Моя заметка","Загадай желание",1000,595-_panels.Count%4*130,26,"#FDF5D9"));
            Bind(_panels.Count-1);Draw();
        }));
        row.Children.Add(ActionButton("Удалить",()=>{
            var i=_items.SelectedIndex;if(i<0)return;
            _panels.RemoveAt(i); Bind(Math.Min(i,_panels.Count-1));Draw();
        }));
        _items.SelectionChanged+=(_,_)=>{if(!_updating)SelectCurrent();};
        Add("Вид",_mode);_mode.ItemsSource=Names;
        _mode.SelectionChanged+=(_,_)=>{
            if(_updating||_mode.SelectedIndex<0)return;
            var idx=_mode.SelectedIndex;
            _name.Text=Names[idx];
            _value.Text=idx switch {
                1=>new DateTime(DateTime.Today.Year+1,1,1).ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture),
                4=>DateTime.Today.ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture),
                2=>"180",9=>"09:00 Учёба | 16:00 Прогулка",0 or 10=>"Мои планы",_=>""};
            Hint();
        };
        Add("Заголовок",_name);control.Children.Add(_hint);control.Children.Add(_value);
        Add("Цвет  #RRGGBB",_hex);Add("Размер текста",_size);Add("По горизонтали",_x);Add("По вертикали",_y);
        control.Children.Add(ActionButton("Запомнить карточку",Draw));
        Add("Цикл созвездия, 4–90 с",_period);
        Bind(_panels.Count-1);Draw();
    }
    private void Hint()
    {
        _hint.Text=_mode.SelectedIndex switch{
            1 or 4=>"Местная дата и время  ДД.ММ.ГГГГ ЧЧ:ММ",2=>"Сдвиг от UTC в минутах от −720 до 840",
            9=>"Время и текст через |",0 or 10=>"Текст",_=>"Значение рассчитывается автоматически"};
        _value.IsEnabled=_mode.SelectedIndex is 0 or 1 or 2 or 4 or 9 or 10;
    }
    private void Bind(int i)
    {
        _updating=true;
        _items.ItemsSource=_panels.Select((p,n)=>$"{n+1}. {p.Title}").ToList();
        _items.SelectedIndex=i;
        _updating=false;SelectCurrent();
    }
    private void SelectCurrent()
    {
        _updating=true;
        int i=_items.SelectedIndex;
        _mode.IsEnabled=_name.IsEnabled=_value.IsEnabled=_hex.IsEnabled=i>=0;
        if(i>=0)
        {
            var p=_panels[i];
            _mode.SelectedIndex=Array.IndexOf(OrbitPanel.Modes,p.Mode);
            _name.Text=p.Title;_value.Text=p.Value;_hex.Text=p.Color;_size.Value=p.Size;_x.Value=p.X;_y.Value=p.Y;
            if((p.Mode is "event" or "days") && DateTimeOffset.TryParse(p.Value,CultureInfo.InvariantCulture,DateTimeStyles.None,out var date))
                _value.Text=date.ToLocalTime().ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture);
            Hint();
        }
        else {_mode.SelectedIndex=-1;_name.Clear();_value.Clear();_hex.Clear();_hint.Text="Нажмите «Добавить».";}
        _updating=false;
    }
    private bool Store()
    {
        int i=_items.SelectedIndex;if(i<0)return true;
        string mode=OrbitPanel.Modes[_mode.SelectedIndex],val=_value.Text;
        if(!WidgetSpec.IsColor(_hex.Text)){_status.Text="Введите цвет вида #FFF2CA.";return false;}
        if(mode is "event" or "days")
        {
            if(!DateTime.TryParseExact(val,"dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out var dt)||
                TimeZoneInfo.Local.IsInvalidTime(dt)||TimeZoneInfo.Local.IsAmbiguousTime(dt))
            {_status.Text="Проверьте местную дату и время.";return false;}
            val=dt.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture);
        }
        if(mode=="world"&&(!int.TryParse(val,out int minutes)||minutes is < -720 or > 840))
        {_status.Text="Укажите смещение в минутах.";return false;}
        _panels[i]=new OrbitPanel(mode,_name.Text,val,_x.Value,_y.Value,Math.Round(_size.Value),_hex.Text).Clean();
        return true;
    }
    private OrbitScore Current() => (_original with {Enabled=true,Panels=_panels.ToArray(),Period=(int)_period.Value}).Clean();
    private void Draw()
    {
        if(!Store())return;
        try
        {
            _scene.Effects=_scene.Effects with {Orbit=Current()};
            _preview.Source=ScenePrint.Render(_scene,_vm.WeatherText,1152);
            _status.Text=$"Карточек  {_panels.Count} / 16    ·    Перед выбором другой карточки нажмите «Запомнить карточку».";
            Bind(_items.SelectedIndex);
        }
        catch(Exception ex){_status.Text=ex.Message;}
    }
    private void Commit()
    {
        if(!Store())return;
        _vm.SetStarMap(Current());Close();
    }
}
