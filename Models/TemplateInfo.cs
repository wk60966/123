namespace NovogodniyRabochiyStol.Models;

public sealed record TemplateInfo(
    string Id,
    string Name,
    string Description,
    string BackgroundColor,
    string AccentColor,
    string SaladImageUri,
    bool WidgetsOnRight,
    IReadOnlyList<DecorationItem> Decorations,
    string Wallpaper,
    IReadOnlyDictionary<string, SceneAnchor> Anchors);

public sealed record SceneAnchor(double X, double Y);
