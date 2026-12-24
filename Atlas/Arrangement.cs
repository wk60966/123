namespace Polaris.Atlas;

public static class Arrangement
{
    static readonly (string Name,int A,int B,int C)[] Stories=[
        ("Наступает полночь",16,54,24), ("Снежное утро",7,23,39), ("Письмо из Арктики",21,61,72),
        ("Лесной дом",13,90,44), ("Космодром",17,56,60), ("Праздничная витрина",8,49,47),
        ("Пульс города",10,95,87), ("Ледяное кружево",15,73,28), ("Тихая работа",19,34,81),
        ("Зимняя сказка",9,100,98)];
    static readonly (string Name,string Main,string Extra)[] Colors=[
        ("Шампань","#FFE9B3","#E8A860"),("Арктика","#D3F9FF","#60C8FA"),("Мята","#CCFFE8","#27C799"),
        ("Сирень","#F6D6FF","#A995FB"),("Жемчуг","#FFF8EF","#C6DFEB"),("Клюква","#FFAEBB","#F24A76"),
        ("Север","#55FFF0","#C0A2FF"),("Камин","#FFF0C5","#FF8E53"),("Иней","#F0F6FF","#AFC3FF"),("Слива","#FFBDD9","#BCA1FA")];
    static readonly (string Name,int X,int Y,int U,int V,int H,int J)[] Layouts=[
        ("Треугольник",640,150,300,460,980,460),("Справа",1010,145,1060,380,970,565),
        ("Слева",225,145,250,375,225,566),("Диагональ",200,530,640,355,1050,162),
        ("Верхняя лента",640,135,230,160,1030,160),("Витрина",640,360,260,350,1010,350),
        ("Асимметрия",287,269,960,192,857,493),("Нижняя лента",640,565,270,542,1020,542),
        ("По углам",240,151,1080,180,1020,555),("Обратный склон",250,132,610,337,975,541)];
    public static (string Name,Track[] Set) Build(int index)
    {
        index=Math.Clamp(index,0,999);
        var story=Stories[index/100];var layout=Layouts[index/10%10];var color=Colors[index%10];
        Track Make(int id,int x,int y,int i)
        {
            var art=Gallery.Lookup.GetValueOrDefault(id)??Gallery.List[(i+index)%Gallery.List.Length];
            double k=i==0?1:.85;
            var at=new Pose(x,y,k,0,1);
            return new Track{Art=art.Id,Name=art.Title,Ink=color.Main,Rim=color.Extra,Speed=12+4*i,Seed=index+i,
                Depth=i*8,Keys=i==0?[new(0,at)]:[new(0,at),new(.5,at with{Y=y-10*i,Angle=i%2==0?3:-3}),new(1,at)]};
        }
        return ($"{story.Name} · {layout.Name} · {color.Name}",
            [Make(story.A,layout.X,layout.Y,0), Make(story.B,layout.U,layout.V,1),Make(story.C,layout.H,layout.J,2)]);
    }
}
