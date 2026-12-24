using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using global::Polaris.Atlas;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views.Controls;
using Mark=global::Polaris.Atlas.Key;
using Track=global::Polaris.Atlas.Track;

namespace NovogodniyRabochiyStol.Views;

internal sealed class DirectorWindow:StudioDialog
{
    readonly AtlasSurface _canvas=new(){Width=1280,Height=720,Inspect=true};
    readonly List<Track> _items;
    readonly StackPanel _panel=new();
    readonly ComboBox _layers=new(),_art=new(),_keys=new(),_curve=new();
    readonly CheckBox _snap=new(){Content="Сетка 16 px",Margin=new Thickness(5)};
    readonly Slider _timeline=new(){Maximum=1000,Margin=new Thickness(10)};
    readonly TextBlock _note=Label(""),_position=Label(""),_scene=Label("");
    readonly TextBox _caption=new(){MaxLength=64},_ink=new(){MaxLength=7},_rim=new(){MaxLength=7},
        _from=new(){MaxLength=5},_until=new(){MaxLength=5};
    readonly List<Action<Track>> _reads=[];
    readonly List<Track[]> _undo=[];
    int _cursor=-1,_recipe;
    bool _mute;
    int Index=>_layers.SelectedIndex;
    Track? Active=>Index>=0&&Index<_items.Count?_items[Index]:null;
    int K=>_keys.SelectedIndex;
    readonly EditorViewModel _vm;

    public DirectorWindow(Window owner,EditorViewModel vm):base(owner,"Атлас  /  Режиссёр",1350,880)
    {
        _vm=vm;
        var source=vm.CreateSettingsSnapshot();
        var movie=source.Effects.Movie?.Clean();
        _items=movie?.Tracks.ToList()??[];
        source.Effects=source.Effects with {Movie=null};
        var toolbar=new WrapPanel();
        Docked(toolbar,Dock.Bottom);
        void Cmd(string s,Action click,bool primary=false)=>toolbar.Children.Add(ActionButton(s,click,primary));
        Cmd("В редактор",Apply,true);Cmd("Отменить шаг",()=>Restore(-1));Cmd("Повторить",()=>Restore(1));
        Cmd("Слои в SVG",ExportFrame);Cmd("Отключить все",()=>{vm.SetMovie(null);Close();});Cmd("Закрыть без изменений",Close);
        Docked(_note,Dock.Bottom);
        var sc=new ScrollViewer{Width=Math.Clamp(Width*.31,270,365),Content=_panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(8)};
        Docked(sc,Dock.Right);
        var left=new DockPanel{Margin=new Thickness(4)};
        Body.Children.Add(left);
        void Left(UIElement element,Dock dock){DockPanel.SetDock(element,dock);left.Children.Add(element);}
        Left(Label("А Т Л А С     /     Режиссёр",24),Dock.Top);
        Left(Label("Выберите слой и ключ. Перетаскивайте указатель по кадру для точной установки центра объекта. Фоновая сцена показана снимком.",13),Dock.Top);
        var controls=new WrapPanel();
        Left(controls,Dock.Bottom);
        controls.Children.Add(ActionButton("В движении",()=>{_canvas.Seek=null;Draw();}));
        controls.Children.Add(ActionButton("Пауза на шкале",Scrub));
        controls.Children.Add(ActionButton("По расписанию",()=>{_canvas.Inspect=!_canvas.Inspect;Draw();}));
        controls.Children.Add(_snap);
        Left(_position,Dock.Bottom);
        Left(_timeline,Dock.Bottom);
        var grid=new Grid{Width=1280,Height=720,Background=Brushes.Black,ClipToBounds=true};
        grid.Children.Add(new Image{Source=ScenePrint.Render(source,vm.WeatherText,1280)});
        grid.Children.Add(_canvas);left.Children.Add(new Viewbox{Child=grid});
        grid.MouseLeftButtonDown+=(_,e)=>{grid.CaptureMouse();MoveTo(e.GetPosition(grid));};
        grid.MouseMove+=(_,e)=>{if(grid.IsMouseCaptured)MoveTo(e.GetPosition(grid));};
        grid.MouseLeftButtonUp+=(_,_)=>{grid.ReleaseMouseCapture();Record();};
        _timeline.ValueChanged+=(_,_)=>{if(!_mute)Scrub();};
        Heading("01    Каталог");
        var search=new TextBox{ToolTip="Название или категория"};
        Add("Поиск по инструментам",search);
        void Search()
        {
            _art.ItemsSource=Gallery.List.Where(x=>(x.Title+" "+x.Category).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
            _art.DisplayMemberPath=nameof(Motif.Title);_art.SelectedIndex=search.Text.Length==0?_art.Items.Count-1:0;
        }
        Search();search.TextChanged+=(_,_)=>Search();
        _panel.Children.Add(_art);
        Row(("Добавить объект",()=>{if(_art.SelectedItem is Motif m)Append([new Track{Art=m.Id,Name=m.Title}]);}));
        var recipe=new Slider{Minimum=1,Maximum=1000,TickFrequency=1,IsSnapToTickEnabled=true};
        Add("Композиции из трёх слоёв",recipe);recipe.Value=906;_panel.Children.Add(_scene);
        void Suggest(){_recipe=(int)recipe.Value-1;_scene.Text=$"{_recipe+1:0000}    {Arrangement.Build(_recipe).Name}";}
        recipe.ValueChanged+=(_,_)=>Suggest();Suggest();
        Row(("Случайная",()=>recipe.Value=Random.Shared.Next(1,1001)),("Добавить трио",()=>Append(Arrangement.Build(_recipe).Set)));
        Heading("02    Слои");
        _panel.Children.Add(_layers);
        _layers.SelectionChanged+=(_,_)=>{if(!_mute)Read(0);};
        Row(("Ниже",()=>Swap(-1)),("Выше",()=>Swap(1)),("Копия",()=>{if(Active is {} t)Append([t with{Locked=false,Name=t.Name+" +"}]);}));
        Row(("Показать / скрыть",()=>Edit(t=>t with{Active=!t.Active})),("Замок",()=>{if(Active is {} t){_items[Index]=t with{Locked=!t.Locked};Refresh(Index);Record();}}),
            ("Удалить",()=>{if(Editable()){var i=Index;_items.RemoveAt(i);Refresh(i);Record();}}));
        Heading("03    Ключевые кадры");
        _panel.Children.Add(_keys);
        _keys.SelectionChanged+=(_,_)=>{if(!_mute&&K>=0)Read(K);};
        Row(("+ Кадр",Insert),("Удалить кадр",RemoveKey),("Зациклить",Loop));
        _curve.ItemsSource=new[]{"Равномерно","Плавно","С замедлением","Синус","Ступени"};
        Add("Интерполяция",_curve);
        _curve.SelectionChanged+=(_,_)=>{if(!_mute&&_curve.SelectedIndex>=0)Edit(t=>t with{Ease=_curve.SelectedIndex});};
        Range("Масштаб",.1,6,.05,t=>Current(t).Scale,v=>PoseEdit(p=>p with {Scale=v}));
        Range("Поворот", -360,360,1,t=>Current(t).Angle,v=>PoseEdit(p=>p with {Angle=v}));
        Range("Непрозрачность",0,1,.01,t=>Current(t).Opacity,v=>PoseEdit(p=>p with {Opacity=v}));
        Range("Цикл, сек",2,180,1,t=>t.Speed,v=>Edit(t=>t with{Speed=(int)v},false));
        Range("Глубина",-90,90,1,t=>t.Depth,v=>Edit(t=>t with{Depth=(int)v},false));
        Range("Детали узора",2,28,1,t=>t.Amount,v=>Edit(t=>t with{Amount=(int)v},false));
        Row(("Сменить зерно",()=>Edit(t=>t with{Seed=Random.Shared.Next(10000)})));
        Heading("04    Цвет и время");
        Add("Надпись для текстовых объектов",_caption);
        Add("Основной цвет",_ink);Add("Второй цвет",_rim);
        Add("Начало  ЧЧ:ММ",_from);Add("Конец  ЧЧ:ММ",_until);
        _panel.Children.Add(Label("Одинаковые границы — весь день. Переход через полночь поддерживается. Для проверки нажмите «По расписанию».",12));
        Row(("Записать цвет, текст и время",()=>SaveFields()));
        Refresh(0);Record();_canvas.Seek=null;Draw();
    }

    void Heading(string text)=>_panel.Children.Add(Label(text,17));
    void Add(string name,Control c){_panel.Children.Add(Label(name,13));_panel.Children.Add(c);}
    void Row(params (string Name,Action Click)[] items)
    {
        var row=new WrapPanel();_panel.Children.Add(row);
        foreach(var item in items)row.Children.Add(ActionButton(item.Name,item.Click));
    }
    void Range(string title,double min,double max,double interval,Func<Track,double> read,Action<double> write)
    {
        var desc=Label(title,13);_panel.Children.Add(desc);
        var bar=new Slider{Minimum=min,Maximum=max,TickFrequency=interval,IsSnapToTickEnabled=true};
        _panel.Children.Add(bar);
        bar.ValueChanged+=(_,_)=>{desc.Text=$"{title}     {bar.Value:0.##}";if(!_mute&&Editable())write(bar.Value);};
        bar.PreviewMouseLeftButtonUp+=(_,_)=>Record();bar.KeyUp+=(_,_)=>Record();
        _reads.Add(t=>{bar.Value=read(t);bar.IsEnabled=!t.Locked;});
    }
    Pose Current(Track t)=>t.Keys[Math.Clamp(K,0,t.Keys.Length-1)].Value;
    void Record()
    {
        if(_cursor>=0 && _undo[_cursor].SequenceEqual(_items))return;
        _undo.RemoveRange(_cursor+1,_undo.Count-_cursor-1);
        _undo.Add(_items.ToArray());if(_undo.Count>61)_undo.RemoveAt(0);_cursor=_undo.Count-1;
    }
    void Restore(int delta)
    {
        if(_cursor+delta<0||_cursor+delta>=_undo.Count)return;
        var i=Index;_items.Clear();_items.AddRange(_undo[_cursor+=delta]);Refresh(i);
    }
    void Append(Track[] tracks)
    {
        if(_items.Count+tracks.Length>16){_note.Text="Сначала освободите место. Максимум 16 слоёв.";return;}
        _items.AddRange(tracks);Refresh(_items.Count-tracks.Length);Record();_canvas.Seek=null;Draw();
    }
    void Refresh(int i,int k=0)
    {
        _mute=true;
        _layers.ItemsSource=_items.Select((t,j)=>$"{j+1}   {t.Name}{(t.Locked?"  •  замок":"")}{(!t.Active?"  •  скрыт":"")}").ToArray();
        _layers.SelectedIndex=_items.Count==0?-1:Math.Clamp(i,0,_items.Count-1);
        _mute=false;Read(k);
    }
    static string Clock(int value)=>$"{value/60:00}:{value%60:00}";
    void Read(int k)
    {
        _mute=true;
        if(Active is {} t)
        {
            _keys.ItemsSource=t.Keys.Select((x,i)=>$"Ключ {i+1}    ·    {x.Time*t.Speed:0.###} с").ToArray();
            _keys.SelectedIndex=Math.Clamp(k,0,t.Keys.Length-1);
            _timeline.Value=t.Keys[K].Time*1000;
            _curve.SelectedIndex=t.Ease;
            _from.Text=Clock(t.From);_until.Text=Clock(t.Until);
            _ink.Text=t.Ink;_rim.Text=t.Rim;_caption.Text=t.Caption;
            foreach(var read in _reads)read(t);
        }
        else {_keys.ItemsSource=null;_ink.Text=_rim.Text=_caption.Text=_from.Text=_until.Text="";}
        _mute=false;Scrub();
    }
    bool Editable()
    {
        if(Active is {Locked:false})return true;
        _note.Text=Active==null?"Сначала добавьте объект.":"Слой заблокирован.";return false;
    }
    void Edit(Func<Track,Track> change,bool record=true)
    {
        if(!Editable())return;
        _items[Index]=change(Active!);
        if(record){Refresh(Index,K);Record();}else Scrub();
    }
    void PoseEdit(Func<Pose,Pose> change)
    {
        if(!Editable()||K<0)return;
        var t=Active!;var keys=t.Keys.ToArray();keys[K]=keys[K] with{Value=change(Current(t)).Clean()};
        _timeline.Value=keys[K].Time*1000;Edit(t=>t with{Keys=keys},false);
    }
    void MoveTo(Point p)
    {
        double Snap(double x)=>_snap.IsChecked==true?Math.Round(x/16)*16:x;
        PoseEdit(v=>v with{X=Snap(p.X),Y=Snap(p.Y)});
    }
    void Swap(int offset)
    {
        int i=Index,j=i+offset;
        if(!Editable()||j<0||j>=_items.Count||_items[j].Locked)return;
        (_items[i],_items[j])=(_items[j],_items[i]);Refresh(j);Record();
    }
    void Insert()
    {
        if(!Editable())return;
        var t=Active!;var u=Math.Round(_timeline.Value)/1000;
        if(t.Keys.Length>=24||t.Keys.Any(x=>Math.Abs(x.Time-u)<.00001)){_note.Text="Выберите свободный момент. До 24 ключей на слой.";return;}
        var frames=t.Keys.Append(new Mark(u,t.Sample(u))).OrderBy(x=>x.Time).ToArray();
        _items[Index]=t with{Keys=frames};Refresh(Index,Array.FindIndex(frames,x=>x.Time==u));Record();
    }
    void RemoveKey(){if(Editable()&&Active!.Keys.Length>1)Edit(t=>t with{Keys=t.Keys.Where((_,i)=>i!=K).ToArray()});}
    void Loop()
    {
        if(!Editable())return;
        var t=Active!;if(t.Keys.Length==24&&t.Keys[^1].Time!=1){_note.Text="Удалите один ключ.";return;}
        Edit(v=>v with{Keys=v.Keys.Where(k=>k.Time<1).Append(new Mark(1,v.Keys[0].Value)).ToArray()});
    }
    bool SaveFields()
    {
        if(Active is not {Locked:false} t)return true;
        if(!Track.ColorOk(_ink.Text)||!Track.ColorOk(_rim.Text)||
           !TimeOnly.TryParseExact(_from.Text,"HH:mm",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var a)||
           !TimeOnly.TryParseExact(_until.Text,"HH:mm",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var b))
        {_note.Text="Проверьте цвета #RRGGBB и время ЧЧ:ММ.";return false;}
        var next=t with{Ink=_ink.Text,Rim=_rim.Text,From=a.Hour*60+a.Minute,Until=b.Hour*60+b.Minute,Caption=_caption.Text};
        if(next!=t)Edit(_=>next);
        return true;
    }
    Film Film()=>new(){Tracks=_items.ToArray()};
    void Draw()
    {
        _canvas.Paused=_canvas.Seek.HasValue;_canvas.Movie=Film();_canvas.InvalidateVisual();
        _position.Text=$"{(_canvas.Seek.HasValue?$"{_canvas.Seek:0.00} с":"Воспроизведение")}     /     {(_canvas.Inspect?"Все часы показа":"Местное расписание")}";
        _note.Text=$"{_items.Count} / 16 слоёв    ·    Изменения хранятся в этом окне до нажатия «В редактор».";
    }
    void Scrub(){_canvas.Seek=Math.Min(.999999,_timeline.Value/1000)*(Active?.Speed??12);Draw();}
    void ExportFrame()
    {
        if(!SaveFields())return;
        if(_items.Count==0){_note.Text="Сначала добавьте объект.";return;}
        var pick=new Microsoft.Win32.SaveFileDialog{Filter="Векторный кадр слоёв|*.svg",FileName="Polaris.svg",OverwritePrompt=true};
        if(pick.ShowDialog(this)!=true)return;
        try
        {
            string svg=VectorFrame.Render(Film(),DateTime.Now,_canvas.FrameSeconds,_canvas.Inspect);
            var temp=pick.FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {System.IO.File.WriteAllText(temp,svg);System.IO.File.Move(temp,pick.FileName,true);}
            finally {if(System.IO.File.Exists(temp))System.IO.File.Delete(temp);}
            _note.Text="Сохранён кадр без фона и без смещения от мыши.";
        }
        catch(Exception ex){_note.Text=ex.Message;}
    }
    void Apply(){if(!SaveFields())return;_vm.SetMovie(_items.Count==0?null:Film().Clean());Close();}
}
