using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.ViewModels;
using NovogodniyRabochiyStol.Views;

namespace NovogodniyRabochiyStol.Services;

internal static class ViewVerification
{
    private static TemplatesView? Catalog(DependencyObject parent)
    {
        if (parent is TemplatesView view) return view;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            if (Catalog(VisualTreeHelper.GetChild(parent, i)) is { } result) return result;
        }
        return null;
    }

    private static async Task VerifyCatalogAsync(MainWindow window, MainViewModel main)
    {
        main.SelectedNavigationItem = main.NavigationItems.Single(p => p.Page == main.Templates);
        window.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var catalog = Catalog(window);
        if (catalog is not { ClockRunning: true })
            throw new InvalidOperationException("Не запущены часы открытого каталога.");
        foreach (var card in main.Templates.Templates) card.Sample.RefreshClock(DateTimeOffset.UnixEpoch);
        await Task.Delay(1450);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        foreach (var card in main.Templates.Templates)
        {
            var reading = card.Sample.ReadClock();
            if (!reading.Enabled || !reading.Matches || reading.Sample == DateTimeOffset.UnixEpoch)
                throw new InvalidOperationException("Застыли часы карточки " + card.Name);
        }
        main.SelectedNavigationItem = main.NavigationItems.Single(p => p.Page == main.Editor);
        window.UpdateLayout();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (catalog.ClockRunning) throw new InvalidOperationException("Таймер покинутого каталога продолжил работу.");
    }

    public static async Task<int> RunAsync()
    {
        var temp = Directory.CreateTempSubdirectory("nrs-wpf-");
        using var buffer = new StringWriter();
        using var listener = new TextWriterTraceListener(buffer);
        var binding = PresentationTraceSources.DataBindingSource;
        var level = binding.Switch.Level;
        binding.Switch.Level = SourceLevels.Error;
        binding.Listeners.Add(listener);
        var status = 0;
        try
        {
            await Task.Run(ResourceCheck.Verify);
            await ClockVerification.VerifyAsync();
            foreach (var file in new[] { "apply.wav", "click.wav", "restore.wav", "bells.wav", "newyear.wav", "ambient.wav" })
            {
                using var sound = SoundAssets.Open(file);
                if (sound.Length < 44 || sound.ReadByte() != 'R') throw new InvalidDataException(file);
            }
            using var provider = Composition.Create(temp.FullName);
            var main = provider.GetRequiredService<MainViewModel>();
            var theme = provider.GetRequiredService<IThemeService>();
            if (!ReferenceEquals(main.Editor, provider.GetRequiredService<IProjectSession>()))
                throw new InvalidOperationException("Сессии двух оболочек различаются.");

            var normal = new MainWindow();
            var compact = new CompactWindow();
            try
            {
                main.Initialize();
                foreach (var window in new Window[] { normal, compact })
                {
                    window.WindowStartupLocation = WindowStartupLocation.Manual;
                    window.Left = -30000;
                    window.Top = -30000;
                    window.Opacity = 0;
                    window.ShowInTaskbar = false;
                    window.ShowActivated = false;
                    window.DataContext = main;
                    theme.AttachWindow(window);
                    window.Show();
                    window.UpdateLayout();
                }

                await VerifyCatalogAsync(normal, main);
                await PerformanceVerification.RunAsync(main.Performance, temp.FullName);
                foreach (var palette in AppThemes.All)
                {
                    main.Editor.Advanced.Theme = palette.Id;
                    main.Editor.Advanced.Accent = "#25DDFF";
                    normal.UpdateLayout();
                    compact.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    if (main.Editor.Advanced.Theme != palette.Id)
                        throw new InvalidOperationException("Ошибка выбора темы " + palette.Name);
                }
                main.Editor.Advanced.Accent = "";
                foreach (var page in main.NavigationItems)
                {
                    main.SelectedNavigationItem = page;
                    normal.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                }

                main.ModeCommand.Execute("Expanded");
                normal.Width = 1280;
                normal.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                if (!main.Editor.ProSide) throw new InvalidOperationException("Не открылась боковая панель.");
                normal.Width = 960;
                normal.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                if (!main.Editor.ProInline) throw new InvalidOperationException("Не включилась узкая компоновка.");

                foreach (var dpi in new[] { 1.0, 1.25, 1.5 })
                foreach (var (w, h) in new[] { (1920, 1080), (2560, 1440), (3840, 2160) })
                {
                    normal.Width = Math.Floor(w / dpi);
                    normal.Height = Math.Floor(h / dpi) - 56;
                    normal.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    if (normal.ActualWidth <= 0 || normal.ActualHeight <= 0 ||
                        main.Editor.ProSide == main.Editor.ProInline)
                        throw new InvalidOperationException($"Не удалось разложить окно {w} × {h}, {dpi:P0}.");
                }
                normal.Width = 1120;
                normal.Height = 650;
                main.Demo.Start();
                normal.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                main.Demo.Stop();
                var catalogCard = main.Templates.Templates.Single(c => c.Info.Id == "winter");
                main.Templates.TrySceneCommand.Execute(catalogCard);
                if (!main.Editor.InPreview || !main.Editor.Aurora || !main.Editor.Garland || main.Desktop.CanNavigate)
                    throw new InvalidOperationException("Ошибка примерки шаблона.");
                main.Editor.Revert();
                main.Editor.BeginPreview();
                main.Editor.Fade = true;
                main.Editor.Frost = true;
                main.Editor.FrostAmount = 65;
                main.Editor.Trail = true;
                main.Editor.SunDial = true;
                main.Editor.SunCommand.Execute("100");
                if (main.Editor.Preview.Plan is not { PointerTrail: true, FrostLevel: > .64, Options.SunPosition: 100 } ||
                    main.Editor.Listening || main.Desktop.Defense)
                    throw new InvalidOperationException("Проверка эффектов и изоляции сеанса не пройдена.");
                main.Editor.Cinema = true;
                main.Editor.LiveGlass = true;
                var clock = main.Editor.Preview.Widgets.Single(w => w.IsClock);
                main.Editor.Tree = main.Editor.Rays = main.Editor.Lens = main.Editor.Toys = main.Editor.Mist = true;
                main.Editor.Reflections = main.Editor.Garland = main.Editor.ContrastGuard = true;
                main.Editor.Preview.GridSnap = main.Editor.Preview.Warnings = main.Editor.Preview.Meter = true;
                foreach (var mode in Enum.GetValues<TrailMode>())
                {
                    main.Editor.TrailIndex = (int)mode;
                    normal.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                }
                main.Editor.Preview.GridSnap = main.Editor.Preview.Warnings = main.Editor.Preview.Meter = false;
                clock.StyleIndex = (int)Backdrop.Light;
                clock.StyleIndex = 1;
                clock.GlassRadius = 19;
                foreach (var face in Enum.GetValues<ClockFace>())
                {
                    clock.FaceIndex = (int)face;
                    normal.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                }
                main.Editor.UndoCommand.Execute(null);
                if (main.Editor.Preview.Widgets.Single(w => w.IsClock).FaceIndex != (int)ClockFace.Flip)
                    throw new InvalidOperationException("Ошибка истории часов.");
                main.Editor.RedoCommand.Execute(null);
                main.Editor.EveningCommand.Execute(null);
                main.Editor.Advanced.SnowFps = 144;
                var counter = main.Editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown);
                counter.Visible = true;
                normal.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                if (!counter.Rendered || main.Editor.Preview.Plan is not { Fps: 144, AnimatesLights: true })
                    throw new InvalidOperationException("Проверка эффектов и отсчёта не пройдена.");
                main.Editor.SelectedTemplate = TemplateCatalog.GetById("winter");
                main.Editor.AddLabelCommand.Execute(null);
                main.ModeCommand.Execute("Compact");
                compact.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                if (!main.IsCompact || !main.Editor.InPreview || main.Editor.Preview.Selected?.IsLabel != true)
                    throw new InvalidOperationException("Потерян выбранный слой.");
                main.Editor.Revert();
                main.ModeCommand.Execute("Standard");
                if (!main.IsStandard || main.Editor.SelectedTemplate.Id != "classic" ||
                    main.Editor.Preview.Widgets.Any(w => w.IsLabel || (w.Kind == WidgetKind.Countdown && w.Visible)) ||
                    main.Editor.Preview.SnowFps != 30 || main.Editor.Garland)
                    throw new InvalidOperationException("Ошибка отмены.");

                main.Editor.BeginPreview();
                main.Editor.ShowSnow = true;
                main.Editor.Banks = main.Editor.Gusts = main.Editor.Adaptive = true;
                main.Editor.Thaw = main.Editor.Frost = main.Editor.ReactiveLights = main.Editor.Garland = true;
                main.Editor.Preview.Selected!.AutoInk = true;
                normal.UpdateLayout();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                if (main.Editor.Preview.Swatches.Count == 0 || !main.Editor.Preview.Plan!.Options.Banks)
                    throw new InvalidOperationException("Палитра или эффект сцены недоступны.");
                main.Editor.Revert();
                main.Editor.BeginPreview();
                var layerClock = main.Editor.Preview.Widgets.Single(w => w.IsClock);
                main.Editor.Preview.Mark(layerClock,false);
                var initialX = layerClock.X;
                main.Editor.ArrangeSelection(LayoutTool.Left);
                if (layerClock.X != 0) throw new InvalidOperationException("Выравнивание часов.");
                main.Editor.UndoCommand.Execute(null);
                if (main.Editor.Preview.Widgets.Single(w => w.IsClock).X != initialX)
                    throw new InvalidOperationException("Не восстановлено положение часов.");
                main.Editor.Revert();
                using (var html=typeof(Polaris).Assembly.GetManifestResourceStream("Winter.Polaris"))
                    if(html==null || html.Length<50000)throw new InvalidDataException("Нет автономной студии.");
                var sky=main.Editor.CreateSettingsSnapshot();
                sky.Effects=sky.Effects with {Orbit=new OrbitScore{Enabled=true,Paths=[[30,20,160,40,180,73]],Panels=[new OrbitPanel("world","UTC","0",208,588,26,"#FFFEDD")]}};
                var orbitBitmap=ScenePrint.Render(sky,"",1152);
                if(orbitBitmap.PixelHeight!=648)throw new InvalidDataException("Полярис • неверная геометрия кадра.");
                var poster = ScenePrint.Render(main.Editor.CreateSettingsSnapshot(),"",3840);
                if (poster.PixelWidth != 3840 || poster.PixelHeight != 2160 || !poster.IsFrozen)
                    throw new InvalidDataException("Проверка экспорта 4K.");
                ScenePrint.Write(poster,Path.Combine(temp.FullName,"poster.png"));
                foreach (var tool in new Window[] { new DirectorWindow(normal,main.Editor), new OrbitDesk(normal,main.Editor), new TimelineWindow(normal,main.Editor), new DiamondWindow(normal,main.Editor),new ReadinessWindow(normal,main),new RecoveryWindow(normal,main),new PerformanceWindow(normal,main.Performance),new ReportWindow(normal,null),new ShelfWindow(normal,main.Editor),new ComparisonWindow(normal,main.Editor),new ShowOptionsWindow(normal,main.Editor) })
                {
                    tool.WindowStartupLocation = WindowStartupLocation.Manual;
                    tool.Left = tool.Top = -30000;
                    tool.Opacity = 0;
                    tool.ShowInTaskbar = false;
                    tool.ShowActivated = false;
                    try
                    {
                        tool.Show();
                        if (tool is ReadinessWindow checks) checks.ShowChecklist();
                        if (tool is RecoveryWindow copies)
                        {
                            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                            await copies.InitialScan;
                            if (copies.Cards != SceneRecovery.Sources.Count)
                                throw new InvalidOperationException("Не отобразились резервные копии проекта.");
                            await copies.CheckNewPointAsync();
                        }
                        tool.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    }
                    finally { tool.Close(); }
                }
                foreach (var item in TemplateCatalog.All)
                {
                    var path = Path.Combine(temp.FullName, item.Id + ".png");
                    var project = new UserSettings
                    {
                        Template = item.Id, StaticComposition = true,
                        Effects = new SceneEffects { ColorEnabled = true, Contrast = 112, Blur = 2, Garland = true }
                    };
                    using (var probe = new SceneViewModel())
                    {
                        probe.Apply(project, "");
                        if (probe.Widgets.Any(w => w.Marked || w.Resizable))
                            throw new InvalidOperationException("Рамки редактора попали в статичную сцену.");
                    }
                    new WindowsWallpaperPlatform().Render(project, path);
                    if (new FileInfo(path).Length < 1000)
                        throw new InvalidDataException("Пустой резервный фон.");
                }
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                listener.Flush();
                if (buffer.GetStringBuilder().Length != 0) status = 1;
            }
            finally
            {
                normal.Close();
                compact.Close();
                await main.Desktop.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            buffer.WriteLine(ex);
            status = 2;
        }
        finally
        {
            binding.Listeners.Remove(listener);
            binding.Switch.Level = level;
            if (status == 0) buffer.WriteLine("OK. WPF 100.0, DI, clock ticks and five rendered faces, themes, effects, history, project checkpoint, eight scenes, alignment, recovery, render pause, profiling, readiness and report windows.");
            File.WriteAllText("Views-check.log", buffer.ToString());
            temp.Delete(true);
        }
        return status;
    }
}
