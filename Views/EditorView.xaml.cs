using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using NovogodniyRabochiyStol.Services;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Views;

public partial class EditorView : UserControl
{
    private void OpenDirector(object sender,RoutedEventArgs e)
    {
        if(DataContext is EditorViewModel vm && Window.GetWindow(this) is { } owner)
            try { new DirectorWindow(owner,vm).ShowDialog(); }
            catch(Exception ex) { MessageBox.Show(ex.Message,"Режиссёр"); }
    }
    private async void OpenPolaris(object sender,RoutedEventArgs e)
    {
        try { await Services.Polaris.LaunchAsync(); }
        catch(Exception error) { MessageBox.Show("Откройте Polaris-100.html из архива. "+error.Message,"Студия"); }
    }

    private void OrbitCards(object sender,RoutedEventArgs e)
    {
        if(DataContext is EditorViewModel vm && Window.GetWindow(this) is { } owner)
            new OrbitDesk(owner,vm).ShowDialog();
    }

    private void SessionTimeline(object sender,RoutedEventArgs e)
    {
        if(DataContext is EditorViewModel vm && Window.GetWindow(this) is { } owner)
            new TimelineWindow(owner,vm).ShowDialog();
    }
    private Point _origin;
    private WidgetViewModel? _drag, _moving;
    private const string LayerKey = "WinterStudio.Layer.Id";
    private WidgetViewModel? Row(DragEventArgs e) =>
        ItemsControl.ContainerFromElement(Layers,(DependencyObject)e.OriginalSource) is ListBoxItem { DataContext: WidgetViewModel w } ? w : null;
    private void ArmLayer(object sender, MouseButtonEventArgs e)
    {
        _origin = e.GetPosition(Layers);
        _drag = ItemsControl.ContainerFromElement(Layers,(DependencyObject)e.OriginalSource) is ListBoxItem { DataContext: WidgetViewModel { Locked: false } w } ? w : null;
    }
    private void DragLayer(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { _drag = null; return; }
        if (_drag == null || (e.GetPosition(Layers)-_origin).Length < 8) return;
        var item = _drag;
        _drag = null;
        _moving = item;
        try { DragDrop.DoDragDrop(Layers,new DataObject(LayerKey,item.Id),DragDropEffects.Move); }
        finally { _moving = null; }
    }
    private void DropLayer(object sender, DragEventArgs e)
    {
        if (DataContext is not EditorViewModel vm || _moving is not { } item || !e.Data.GetDataPresent(LayerKey) ||
            !vm.Preview.Widgets.Contains(item) || Row(e) is not { } target) return;
        vm.MoveLayer(item,target);
        e.Handled = true;
    }

    private void ArrangeLayers(object sender, RoutedEventArgs e)
    {
        if (DataContext is EditorViewModel editor && sender is Button { Tag: string value } &&
            Enum.TryParse<Models.LayoutTool>(value, out var tool))
            editor.ArrangeSelection(tool, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
    }

    private void CopyStyle(object sender, RoutedEventArgs e) => (DataContext as EditorViewModel)?.RememberStyle();
    private void PasteStyle(object sender, RoutedEventArgs e) => (DataContext as EditorViewModel)?.ApplyStyle();
    private void ChooseGroup(object sender, RoutedEventArgs e) => (DataContext as EditorViewModel)?.SelectGroup(false);
    private void ChooseTree(object sender, RoutedEventArgs e) => (DataContext as EditorViewModel)?.SelectGroup(true);
    private void PickSwatch(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: string color } && DataContext is EditorViewModel { Preview.Selected: { } w } vm)
        {
            vm.Preview.BeginGesture();
            try { w.AutoInk = false; w.ColorEntry = color; }
            finally { vm.Preview.EndGesture(); }
        }
    }

    private void StudioTool(Action<Window,EditorViewModel> open)
    {
        if (Window.GetWindow(this) is not { } owner || DataContext is not EditorViewModel editor) return;
        try { open(owner,editor); }
        catch (Exception ex) { MessageBox.Show(owner,ex.Message,"Студия"); }
    }
    private void Library(object sender, RoutedEventArgs e) => StudioTool((owner,vm) => new ShelfWindow(owner,vm).ShowDialog());
    private void Compare(object sender, RoutedEventArgs e) => StudioTool((owner,vm) => new ComparisonWindow(owner,vm).ShowDialog());
    private void LaunchShowcase(object sender, RoutedEventArgs e) => StudioTool((owner,vm) =>
    {
        if (owner.DataContext is not MainViewModel main) return;
        var dialog = new ShowOptionsWindow(owner,vm);
        if (dialog.ShowDialog() != true) return;
        main.Demo.Stop();
        main.UpdatePreviewActivity(false);
        try { new PresentationWindow(vm.Advanced.ReduceMotion, (int)vm.Advanced.SoundVolume,
            program: dialog.Program, weather: vm.WeatherText) { Owner = owner }.ShowDialog(); }
        finally { main.UpdatePreviewActivity(owner.IsVisible); }
    });

    private async void ExportPoster(object sender,RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm || sender is not Button button) return;
        var snapshot = vm.CreateSettingsSnapshot();
        var weather = vm.WeatherText;
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = "PNG 3840 × 2160|*.png", DefaultExt = ".png",
            FileName = vm.SelectedTemplate.Name + " — 4K", AddExtension = true };
        if (Window.GetWindow(this) is not { } owner || dialog.ShowDialog(owner) != true) return;
        button.IsEnabled = false;
        try
        {
            var target = dialog.FileName;
            if (!target.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Выберите расширение .png");
            if (string.Equals(target,snapshot.CustomWallpaper,StringComparison.OrdinalIgnoreCase) ||
                string.Equals(target,snapshot.Effects.VideoPath,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Выберите отдельный файл для экспорта.");
            var bitmap = ScenePrint.Render(snapshot,weather,3840);
            await Task.Run(() => ScenePrint.Write(bitmap,target));
            MessageBox.Show("Композиция сохранена в " + target, "PNG 4K");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message,"Не удалось создать PNG"); }
        finally { button.IsEnabled = true; }
    }

    private bool _picking;
    public EditorView()
    {
        InitializeComponent();
        Studio.PreviewMouseLeftButtonDown += Sample;
        Studio.MouseLeave += (_, _) => EndPicker();
        _sampleTimer.Tick += Measure;
        Loaded += (_, _) => SyncMonitor();
        DataContextChanged += (_, _) => SyncMonitor();
        IsVisibleChanged += (_, _) => SyncMonitor();
        Unloaded += (_, _) => { EndPicker(); Disconnect(); };
        AddHandler(System.Windows.Controls.Primitives.Thumb.DragStartedEvent,
            new System.Windows.Controls.Primitives.DragStartedEventHandler((_, e) =>
            {
                if (e.OriginalSource is System.Windows.Controls.Primitives.Thumb { TemplatedParent: Slider }
                    && DataContext is EditorViewModel vm) vm.Preview.BeginGesture();
            }), true);
        AddHandler(System.Windows.Controls.Primitives.Thumb.DragCompletedEvent,
            new System.Windows.Controls.Primitives.DragCompletedEventHandler((_, _) =>
            {
                if (DataContext is EditorViewModel vm) vm.Preview.EndGesture();
            }), true);
    }

    private readonly System.Windows.Threading.DispatcherTimer _sampleTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private EditorViewModel? _observed;
    private TimeSpan _cpu;
    private long _time, _frames;

    private void Disconnect()
    {
        if (_observed != null) _observed.PropertyChanged -= MetricsChanged;
        _observed = null;
        _sampleTimer.Stop();
    }

    private void MetricsChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorViewModel.Metrics)) SyncMonitor();
    }

    private void SyncMonitor()
    {
        Disconnect();
        if (!IsLoaded || !IsVisible || DataContext is not EditorViewModel vm) return;
        _observed = vm;
        vm.PropertyChanged += MetricsChanged;
        if (!vm.Metrics) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        _cpu = process.TotalProcessorTime;
        _frames = Studio.Particles.Frames;
        _time = System.Diagnostics.Stopwatch.GetTimestamp();
        _sampleTimer.Start();
    }

    private void Measure(object? sender, EventArgs e)
    {
        if (_observed == null) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        var elapsed = Math.Max(.001, System.Diagnostics.Stopwatch.GetElapsedTime(_time, now).TotalSeconds);
        var cpu = process.TotalProcessorTime;
        var load = Math.Clamp((cpu - _cpu).TotalSeconds / elapsed / Environment.ProcessorCount, 0, 1);
        var frames = Studio.Particles.Frames;
        var rate = (frames - _frames) / elapsed;
        var timing = rate > 0 ? $"{rate:F1} FPS · {1000 / rate:F1} мс" : "пауза";
        _observed.Performance = $"Снег · {timing} · до {Studio.Particles.Limit} FPS · {Studio.Particles.Count} частиц\nCPU {load:P1} · {process.WorkingSet64 / 1048576} МиБ";
        _time = now;
        _cpu = cpu;
        _frames = frames;
    }

    private void OpenPerformance(object sender, RoutedEventArgs e) => PerformanceWindow.Open(this);

    private void Optimize(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        var tier = System.Windows.Media.RenderCapability.Tier >> 16;
        vm.Preview.BeginGesture();
        try
        {
            vm.Advanced.SnowFps = tier >= 2 ? 60 : tier == 1 ? 30 : 15;
            vm.SelectedIntensityIndex = tier >= 2 ? 1 : 0;
            vm.Advanced.PauseOnFullscreen = true;
            if (tier < 2) { vm.LiveGlass = false; vm.Blur = 0; vm.Parallax = false; }
        }
        finally { vm.Preview.EndGesture(); }
    }

    private void MapDisplays(object sender, RoutedEventArgs e)
    {
        if (DataContext is not EditorViewModel vm) return;
        try
        {
            var map = new ScreenMapWindow(vm.CreateSettingsSnapshot()) { Owner = Window.GetWindow(this) };
            if (map.ShowDialog() == true) vm.MapDisplays(map.Profiles);
        }
        catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, "Карта мониторов"); }
    }

    private string? Package(DragEventArgs e)
    {
        if (DataContext is not EditorViewModel { InPreview: false } || !IsEnabled ||
            e.Data.GetData(DataFormats.FileDrop) is not string[] { Length: 1 } files ||
            !Services.WinterProject.Supports(files[0])) return null;
        return files[0];
    }
    private void HoverPackage(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Effects = Package(e) != null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
    private void DropPackage(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Handled = true;
        if (Package(e) is { } path && DataContext is EditorViewModel vm) vm.OpenFile(path);
    }

    private void PresentShow(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not { DataContext: MainViewModel main } owner) return;
        OpenStage(owner, main, false);
    }

    private void Rehearse(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { DataContext: MainViewModel main } owner)
            OpenStage(owner, main, true);
    }

    internal static void OpenStage(Window owner, MainViewModel main, bool current)
    {
        main.Demo.Stop();
        main.UpdatePreviewActivity(false);
        try
        {
            var editor = main.Editor;
            var stage = new PresentationWindow(editor.Advanced.ReduceMotion, (int)editor.Advanced.SoundVolume,
                current ? editor.CreateSettingsSnapshot() : null, current ? editor.WeatherText : "") { Owner = owner };
            stage.ShowDialog();
        }
        finally { main.UpdatePreviewActivity(owner.IsVisible); }
    }

    private void StartPicker(object sender, RoutedEventArgs e)
    {
        _picking = !_picking;
        Studio.Cursor = _picking ? System.Windows.Input.Cursors.Cross : null;
    }

    private void EndPicker()
    {
        _picking = false;
        Studio.Cursor = null;
    }

    private void Sample(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!_picking || DataContext is not EditorViewModel { Preview.Selected: { } widget }) return;
        EndPicker();
        e.Handled = true;
        var point = e.GetPosition(Studio);
        var target = new System.Windows.Media.Imaging.RenderTargetBitmap(1280, 720, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        target.Render(Studio);
        var pixel = new byte[4];
        target.CopyPixels(new Int32Rect(Math.Clamp((int)point.X, 0, 1279), Math.Clamp((int)point.Y, 0, 719), 1, 1), pixel, 4, 0);
        if (pixel[3] == 255) { widget.AutoInk = false; widget.ColorEntry = $"#{pixel[2]:X2}{pixel[1]:X2}{pixel[0]:X2}"; }
    }

    private void WorkspaceLoaded(object sender, RoutedEventArgs e) => SetWidth();
    private void MeasureWorkspace(object sender, SizeChangedEventArgs e) => SetWidth();
    private void SetWidth()
    {
        if (DataContext is EditorViewModel vm) vm.Wide = ActualWidth >= 970;
    }

    private void SelectLayer(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { DataContext: WidgetViewModel widget }) widget.Select();
    }

    private void RevealSelection(object sender, DataTransferEventArgs e)
    {
        if (sender is ListBox { SelectedItem: WidgetViewModel item } list &&
            e.Property == ListBox.SelectedItemProperty)
            list.ScrollIntoView(item);
    }
}
