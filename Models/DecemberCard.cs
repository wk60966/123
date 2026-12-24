namespace NovogodniyRabochiyStol.Models;

public static class DecemberCard
{
    private static readonly string[] Wishes =
    [
        "Пусть первый снег принесёт добрые вести!", "Тёплых встреч и долгих разговоров!", "Пора зажигать огни!",
        "Счастья в каждом окне!", "Пусть дома пахнет мандаринами!", "Время звонить друзьям!",
        "Морозных узоров и тёплых объятий!", "Пусть найдётся время на мечту!", "Светлого декабря!",
        "Уюта в доме и снега за окном!", "Пусть зима удивит!", "Самое время загадать желание!",
        "Ярких вечеров и тихих рассветов!", "Новых идей и верных друзей!", "Полпути до праздника!",
        "Пусть всё важное получится!", "Больше поводов собраться вместе!", "Пусть в доме звучит музыка!",
        "Снежных прогулок и горячего чая!", "Пора наряжать ёлку!", "Пусть самая долгая ночь будет светлой!",
        "Праздничного настроения!", "Пусть сюрпризы будут приятными!", "Время дарить подарки!",
        "Пусть сбудется самое заветное!", "Больше чудес по дороге домой!", "До праздника рукой подать!",
        "Счастья тем, кто рядом!", "Пусть старый год запомнится добрым!", "Завтра пора встречать Новый год!",
        "С Новым годом!"
    ];

    public static string Wish(int day, string name)
    {
        if (day is < 1 or > 31) throw new ArgumentOutOfRangeException(nameof(day));
        var clean = new string(name.Trim().Where(c=>!char.IsControl(c)).Take(24).ToArray());
        var wish = Wishes[day-1];
        return clean.Length == 0 ? wish : $"{clean}, {char.ToLowerInvariant(wish[0])}{wish[1..]}";
    }

    public static UserSettings Scene(int day,string name)
    {
        var greeting = Wish(day,name);
        var scene = new UserSettings
        {
            Template = TemplateCatalog.All[(day-1)%TemplateCatalog.All.Count].Id,
            Greeting = greeting, Weather = false, Snow = true, SnowIntensity = 1+(day-1)%3, SnowFps = 60,
            DrawBackdrop = true, PauseOnFullscreen = false,
            Effects = new SceneEffects
            {
                ContrastGuard=true, SunDial=true, SunPosition=day*17%101, Garland=true, ReactiveLights=true,
                Adaptive=true, Tree=day%3==0, Lens=day%3==1, Rays=day%3==2,
                Trail=true, TrailStyle=(TrailMode)(day%3), Frost=true, FrostAmount=24+day*2, Thaw=true,
                Parallax=true, Gusts=true, Banks=true, Aurora=day%4==0, Depth=10
            }
        };
        var widgets = WidgetCatalog.Build(scene);
        foreach (var row in widgets)
        {
            if (row.Kind is WidgetKind.Clock or WidgetKind.Date or WidgetKind.Weather or WidgetKind.Countdown)
                row.Visible = false;
            if (row.Kind != WidgetKind.Greeting) continue;
            row.X = scene.Template == TemplateCatalog.ClassicId ? 690 : 55;
            row.Y = 135;
            row.Size = 34;
            row.AutoInk = true;
            row.Background = Backdrop.Glass;
            row.Opacity = 58;
            row.Stack = 100;
            row.Visible = true;
        }
        WidgetCatalog.Store(scene,widgets);
        return scene;
    }
}
