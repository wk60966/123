namespace NovogodniyRabochiyStol.Models;

public sealed record AppThemePalette(
    string Id,
    string Name,
    string Accent,
    string AccentDark,
    string Gold,
    string WindowBackground,
    string Card,
    string Text,
    string MutedText);

public static class AppThemes
{
    public const string CranberryId = "cranberry";
    public const string PineId = "pine";
    public const string IceId = "ice";
    public const string CyberId = "cyber";
    public const string NightId = "night";

    public static IReadOnlyList<AppThemePalette> All { get; } = new List<AppThemePalette>
    {
        new(IceId, "Apple Pure Light", "#155BBA", "#103E83", "#90630D", "#F2F5FA", "#FFFFFF", "#182130", "#526077"),
        new(PineId, "Wallpaper Engine Graphite Dark", "#77EBD7", "#206D71", "#F2CF9A", "#111317", "#1C2027", "#F1F4F7", "#ACBBC9"),
        new(CranberryId, "New Year Imperial Gold", "#FFD890", "#6F243F", "#FFDF9E", "#071F1B", "#11322D", "#FFF6E7", "#C0D4C7"),
        new(NightId, "Midnight Frosted Glass", "#A9DAFF", "#315478", "#FFD7A1", "#0B1323", "#18283F", "#F2F6FF", "#B6C7DE"),
        new("arctic","Arctic White","#145578","#113759","#715335","#F5FAFC","#FFFFFF","#122333","#4A6073"),
        new("champagne","Champagne","#884718","#6E3912","#865924","#FBF2E4","#FFFDF6","#312620","#65534A"),
        new("obsidian","Obsidian","#C3CCE1","#3D4B63","#D1B68D","#080A0F","#17191E","#F7F9FF","#ACB4C3"),
        new("aurora","Aurora","#6AF6D2","#126556","#D8BEFD","#130F28","#231E3C","#FDF4FF","#C4B7E7"),
        new("ruby","Ruby Christmas","#FFCB87","#8D3A41","#E8C06F","#240B16","#431626","#FFFAF1","#DEB1BD"),
        new("crystal","Crystal Ice","#9CE8FF","#225876","#E3FAFF","#071F30","#133349","#F5FDFF","#A6C6DA"),
        new(CyberId, "Cyber Frost", "#51F5FF", "#3B397C", "#D1ABFF", "#070F1D", "#102235", "#E6FAFF", "#A9CDE2")
    };

    public static IReadOnlyList<ChoiceOption> Options { get; } = All.Select(p => new ChoiceOption(p.Id, p.Name)).ToList();

    public static bool Exists(string? id) => All.Any(p => p.Id == id);

    public static AppThemePalette GetById(string? id) => All.FirstOrDefault(p => p.Id == id) ?? All.Single(t => t.Id == CranberryId);
}
