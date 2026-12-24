using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

internal sealed class TimelineWindow : StudioDialog
{
    internal TimelineWindow(Window owner,EditorViewModel vm) : base(owner,"Полярис · История и звёзды",850,700)
    {
        var entries=vm.Timeline.ToList();
        var current=vm.HistoryPosition;
        Docked(Label("История сцены",23),Dock.Top);
        Docked(Label("Выберите состояние для просмотра. Возврат меняет проект в редакторе. Для выхода без изменений нажмите Esc."),Dock.Top);
        var actions=new WrapPanel();
        Docked(actions,Dock.Bottom);
        var map=vm.CreateSettingsSnapshot().Effects.Orbit;
        var list=new ComboBox { Margin=new Thickness(3), MinHeight=34 };
        Docked(list,Dock.Top);
        var image=new Image {Stretch=Stretch.Uniform,Margin=new Thickness(4)};
        Body.Children.Add(image);
        for(int i=0;i<entries.Count;i++)
        {
            var s=entries[i];
            var prior=i>0?entries[i-1]:null;
            var changed=prior==null?"Начало":prior.Template!=s.Template?"Шаблон":
                prior.CustomWallpaper!=s.CustomWallpaper?"Фон":
                prior.Snow!=s.Snow||prior.SnowIntensity!=s.SnowIntensity?"Снег":
                prior.Greeting!=s.Greeting?"Поздравление":
                prior.Widgets.Count!=s.Widgets.Count?"Слои":
                prior.Widgets.Zip(s.Widgets).Any(pair=>pair.First!=pair.Second)?"Оформление слоя":"Настройки сцены";
            list.Items.Add($"{i+1:00}   /   {changed}   ·   {TemplateCatalog.GetById(s.Template).Name}   ·   {s.Widgets.Count(w=>w.Visible)} видимых слоёв"+(i==current?"   •   Сейчас":""));
        }
        list.SelectionChanged+=(_,_)=>{
            if(list.SelectedIndex<0)return;
            try { image.Source=ScenePrint.Render(entries[list.SelectedIndex],"",1152); }
            catch(Exception err) { image.Source=null; Title="Предпросмотр недоступен · "+err.Message; }
        };
        list.SelectedIndex=current;
        actions.Children.Add(ActionButton("Перейти к выбранному",()=>{vm.SeekHistory(list.SelectedIndex);Close();},true));
        actions.Children.Add(ActionButton(map?.Enabled==true?"Скрыть Полярис":map==null?"Добавить Большую Медведицу":"Показать Полярис",()=>{
            vm.SetStarMap(map==null?new OrbitScore { Enabled=true,Paths=[[435,165,490,138,534,152,573,205,633,199,666,128,561,139,573,205]] }:
                map with {Enabled=!map.Enabled});
            Close();
        }));
        if(map!=null)actions.Children.Add(ActionButton("Убрать Полярис",()=>{vm.SetStarMap(null);Close();}));
        actions.Children.Add(ActionButton("Закрыть",Close));
    }
}
