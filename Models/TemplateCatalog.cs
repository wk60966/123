using System.IO;
using System.Text.Json;

namespace NovogodniyRabochiyStol.Models;

public static class TemplateCatalog
{
    public const string ClassicId = "classic";
    public const string WinterId = "winter";
    public static IReadOnlyList<TemplateInfo> All { get; } = new[] { Load(ClassicId), Load(WinterId), Load("royal"), Load("alpine"), Load("polar"), Load("moscow"), Load("pearl"), Load("retro") };
    public static TemplateInfo Default => All[0];
    public static bool Exists(string? id) => All.Any(t => t.Id == id);
    public static TemplateInfo GetById(string? id) => All.FirstOrDefault(t => t.Id == id) ?? Default;

    private static TemplateInfo Load(string id)
    {
        var assembly = typeof(TemplateCatalog).Assembly;
        var name = $"NovogodniyRabochiyStol.Assets.Scenes.{id}.scene.json";
        using var stream = assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
        var info = JsonSerializer.Deserialize<TemplateInfo>(stream);
        if (info == null || info.Id != id || info.Decorations.Count == 0 ||
            !WidgetLayout.All.All(k => info.Anchors.ContainsKey(k)) ||
            (info.Wallpaper != $"Assets/Scenes/{id}/background.jpg" && info.Wallpaper != $"Assets/Scenes/{id}/background.png") ||
            info.SaladImageUri is not ("Assets/Scenes/classic/dish.png" or "Assets/Scenes/winter/dish.png"))
            throw new InvalidDataException("Некорректный манифест " + name);
        return info;
    }
}
