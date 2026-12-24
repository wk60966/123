using System.Windows.Input;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class TemplateCard
{
    public TemplateCard(TemplateInfo info)
    {
        Info = info;
        Sample = new SceneViewModel(thumbnail: true);
        Sample.Apply(new UserSettings { Template = info.Id, DrawBackdrop = true, PauseOnFullscreen = false }, "");
    }

    public TemplateInfo Info { get; }
    public SceneViewModel Sample { get; }
    public string Resolution => Info.Wallpaper.EndsWith(".png", StringComparison.Ordinal) ? "1672 × 941" : "3840 × 2160";
    public string Number => (TemplateCatalog.All.ToList().IndexOf(Info) + 1).ToString("00");
    public string Edition => Number + (Info.Id is "classic" or "winter" ? "    /    ИСТОКИ" : "    /    SIGNATURE");
    public string Shade => Info.BackgroundColor;
    public string Accent => Info.AccentColor;
    public string Highlight => Info.WidgetsOnRight ? "#BC3950" : "#5084AB";
    public string Name => Info.Name;
    public string Description => Info.Description;
}

public sealed class TemplatesViewModel : ObservableObject, IDisposable
{
    public TemplatesViewModel(EditorViewModel editor)
    {
        Editor = editor;
        Templates = TemplateCatalog.All.Select(t => new TemplateCard(t)).ToArray();
        SelectTemplateCommand = new RelayCommand(parameter =>
        {
            if (parameter is not TemplateCard card) return;
            Editor.OpenTemplate(card.Info);
            OpenEditor?.Invoke();
        });
        TrySceneCommand = new RelayCommand(parameter =>
        {
            if (parameter is not TemplateCard card || Editor.InPreview) return;
            Editor.BeginPreview();
            Editor.OpenTemplate(card.Info);
            Editor.Video = false;
            Editor.Playlist = false;
            Editor.ShowSnow = true;
            Editor.EveningCommand.Execute(null);
            Editor.Cinema = true;
            Editor.Aurora = !card.Info.WidgetsOnRight;
            var counter = Editor.Preview.Widgets.Single(w => w.Kind == WidgetKind.Countdown);
            counter.Visible = true;
            Editor.Preview.Selected = counter;
            OpenEditor?.Invoke();
        });
        ContinueCommand = new RelayCommand(() => OpenEditor?.Invoke());
        ImportCommand = new RelayCommand(() =>
        {
            if (Editor.ImportWallpaper()) OpenEditor?.Invoke();
        });
    }

    public EditorViewModel Editor { get; }
    public event Action? OpenEditor;
    public IReadOnlyList<TemplateCard> Templates { get; }
    public ICommand TrySceneCommand { get; }
    public ICommand SelectTemplateCommand { get; }
    public ICommand ContinueCommand { get; }
    public ICommand ImportCommand { get; }
    public void Dispose()
    {
        foreach (var item in Templates) item.Sample.Dispose();
        OpenEditor = null;
    }
}
