using System.IO;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Win32;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    private readonly List<UserSettings> _history = new();
    private int _cursor;
    private bool _restoring;
    private ICommand? _undo, _redo, _copy, _stack, _export, _import;
    public ICommand UndoCommand => _undo ??= new RelayCommand(() => Step(-1), () => !Preview.Gesturing && _cursor > 0);
    public ICommand RedoCommand => _redo ??= new RelayCommand(() => Step(1), () => !Preview.Gesturing && _cursor + 1 < _history.Count);
    public ICommand CopyLabelCommand => _copy ??= new RelayCommand(CopyLabel, () =>
        Preview.Selected?.CanEditText == true && Preview.Widgets.Count(w => w.IsLabel) < LabelItem.MaxCount);
    public ICommand StackCommand => _stack ??= new RelayCommand(p => Reorder(p as string == "up"),
        _ => Preview.Selected is { Locked: false });
    public ICommand ExportCommand => _export ??= new RelayCommand(Export);
    public ICommand ImportCommand => _import ??= new RelayCommand(Import, () => !InPreview);

    internal int HistoryPosition => _cursor;
    internal IEnumerable<UserSettings> Timeline => _history;
    internal void SeekHistory(int index)
    {
        if(index!=_cursor && index>=0 && index<_history.Count) Step(index-_cursor);
    }
    internal void SetMovie(global::Polaris.Atlas.Film? movie) => UpdateEffects(_draft.Effects with { Movie=movie }, nameof(Preview));
    internal void SetStarMap(OrbitScore? score)
    {
        UpdateEffects(_draft.Effects with { Orbit=score },nameof(Preview));
    }

    private void InitStudio()
    {
        Preview.GestureEnded += Track;
        ResetHistory();
    }

    private void ResetHistory()
    {
        _history.Clear();
        _cursor = 0;
        _history.Add(CreateSettingsSnapshot());
        CommandManager.InvalidateRequerySuggested();
    }

    private void Track()
    {
        if (_restoring || _loading || _disposed || Preview.Gesturing) return;
        var current = CreateSettingsSnapshot();
        var last = _history[_cursor].Copy();
        KeepLocalPreferences(last);
        if (JsonSerializer.Serialize(last) == JsonSerializer.Serialize(current)) return;
        _history.RemoveRange(_cursor + 1, _history.Count - _cursor - 1);
        _history.Add(current);
        if (_history.Count > 61) _history.RemoveAt(0);
        _cursor = _history.Count - 1;
        CommandManager.InvalidateRequerySuggested();
    }

    private void Step(int delta)
    {
        if (Preview.Gesturing || _cursor + delta < 0 || _cursor + delta >= _history.Count) return;
        _restoring = true;
        try
        {
            var next = _history[_cursor + delta].Copy();
            KeepLocalPreferences(next);
            var sameCity = next.City == City;
            if (sameCity && next.Weather) next.Sky = _draft.Sky;
            Load(next, sameCity ? WeatherText : "", sameCity ? WeatherStatus : "");
            _cursor += delta;
            Modified();
            if (_draft.Weather && (WeatherText.Length == 0 || !sameCity)) _ = RefreshWeatherIfEnabledAsync();
            SaveStatus = delta < 0 ? "Действие отменено" : "Действие повторено";
        }
        finally { _restoring = false; CommandManager.InvalidateRequerySuggested(); }
    }

    private void KeepLocalPreferences(UserSettings target)
    {
        var fps = target.SnowFps;
        var wind = target.SnowWind;
        var size = target.SnowSize;
        var fullscreen = target.PauseOnFullscreen;
        Advanced.WriteTo(target);
        target.SnowFps = fps;
        target.SnowWind = wind;
        target.SnowSize = size;
        target.PauseOnFullscreen = fullscreen;
        target.InterfaceMode = Layout;
        target.Effects = target.Effects with { Shortcuts = Shortcuts };
    }

    private void Reorder(bool raise)
    {
        if (Preview.Selected is not { Locked: false } selected) return;
        var items = Preview.Widgets.OrderBy(w => w.Stack).ToList();
        items.Remove(selected);
        items.Insert(raise ? items.Count : 0, selected);
        Preview.BeginGesture();
        try { for (var i = 0; i < items.Count; i++) items[i].Stack = i; }
        finally { Preview.EndGesture(); Preview.Layers.Refresh(); }
    }

    private void CopyLabel()
    {
        if (Preview.Selected is not { CanEditText: true } item || Preview.Widgets.Count(w => w.IsLabel) >= LabelItem.MaxCount) return;
        var clone = item.Snapshot() with
        {
            Kind = WidgetKind.Label, Id = "label:" + Guid.NewGuid().ToString("N"),
            Stack = Math.Min(128,Preview.Widgets.Max(w => w.Stack)+1), X = item.X + 24, Y = item.Y + 24, Visible = true, Removed = false, Locked = false
        };
        var layer = new WidgetViewModel(clone, Preview);
        Preview.Widgets.Add(layer);
        Preview.Selected = layer;
        Modified();
    }

    public void MapDisplays(List<ScreenScene> profiles)
    {
        _draft.Profiles = profiles.TakeLast(12).ToList();
        Modified();
        SaveStatus = "Карта обновлена · запустите «Сцена без смены обоев»";
    }

    private bool _metrics;
    private string _performance = "";
    public bool Metrics { get => _metrics; set => SetProperty(ref _metrics, value); }
    public string Performance { get => _performance; set => SetProperty(ref _performance, value); }

    private const string Filter = "Новогодняя сцена (*.nrst)|*.nrst|ZIP со сценой (*.zip)|*.zip|Проект 4.1 (*.winter)|*.winter";
    private const string OpenFilter = "Зимние сцены (*.nrst, *.zip, *.winter)|*.nrst;*.zip;*.winter";
    private void Export()
    {
        if ((Video || Playlist) && !_dialogs.Confirm(
            "Сохранить неподвижный фон и настройки сцены без внешнего видео и плейлиста?", "Перенос проекта")) return;
        var dialog = new SaveFileDialog { Filter = Filter, AddExtension = true, FileName = SelectedTemplate.Name };
        if (dialog.ShowDialog() != true) return;
        if (!WinterProject.Supports(dialog.FileName))
        {
            _dialogs.ShowWarning("Используйте расширение .nrst, .zip или .winter.");
            return;
        }
        try
        {
            WinterProject.Write(dialog.FileName, CreateSettingsSnapshot());
            SaveStatus = "Экспортирован проект " + Path.GetFileName(dialog.FileName);
        }
        catch (Exception ex) when (FileError(ex)) { _dialogs.ShowError("Экспорт не выполнен. " + ex.Message); }
    }

    private void Import()
    {
        if (InPreview) return;
        var dialog = new OpenFileDialog { Filter = OpenFilter, CheckFileExists = true };
        if (dialog.ShowDialog() != true) return;
        OpenFile(dialog.FileName);
    }

    public void OpenFile(string path)
    {
        if (InPreview || !WinterProject.Supports(path)) return;
        try
        {
            var next = WinterProject.Read(path, _wallpapers);
            KeepLocalPreferences(next);
            next.Profiles = _draft.Profiles.ToList();
            next.PauseOnFullscreen = Advanced.PauseOnFullscreen;
            BeginPreview();
            Load(next, "", next.Weather ? "Для запроса погоды нажмите «Обновить»." : "");
            Modified();
            SaveStatus = "Импорт · «В проект» для принятия или Esc для возврата";
        }
        catch (Exception ex) when (FileError(ex)) { _dialogs.ShowError("Импорт не выполнен. " + ex.Message); }
    }

    private static bool FileError(Exception ex) => ex is IOException or InvalidDataException or UnauthorizedAccessException
        or JsonException or FutureSettingsException or ArgumentException or NotSupportedException;
}
