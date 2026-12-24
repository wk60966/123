using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class FutureSettingsException(int version) : Exception(
    $"Формат настроек {version} новее поддерживаемого. Откройте проект в более новой версии приложения.")
{
}

public static class SettingsMigration
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static UserSettings Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new JsonException("Ожидался объект настроек.");
        var keys = root.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var version = keys.Contains("Widgets") ? 2 : 1;
        foreach (var field in root.EnumerateObject())
        {
            if (!string.Equals(field.Name, "SchemaVersion", StringComparison.OrdinalIgnoreCase)) continue;
            if (field.Value.ValueKind != JsonValueKind.Number || !field.Value.TryGetInt32(out version) || version < 1)
                throw new JsonException("Некорректная версия настроек.");
            if (version > UserSettings.CurrentSchema) throw new FutureSettingsException(version);
        }

        var settings = JsonSerializer.Deserialize<UserSettings>(json, Options) ?? throw new JsonException();
        settings.Normalize();
        if (version < 4)
        {
            settings.Effects = new();
            settings.Widgets.RemoveAll(w => w.Id == "countdown");
        }
        if (version < 3)
        {
            if (!keys.Contains(nameof(settings.MinimizeToTray))) settings.MinimizeToTray = false;
            if (!keys.Contains(nameof(settings.SoundEnabled))) settings.SoundEnabled = false;
            if (!keys.Contains(nameof(settings.AutoStart))) settings.AutoStart = false;
            var rows = WidgetCatalog.Build(settings);
            if (version == 2) UpgradeOrnaments(rows, settings.Template);
            WidgetCatalog.Store(settings, rows);
        }
        settings.SchemaVersion = UserSettings.CurrentSchema;
        settings.Normalize();
        return settings;
    }

    private static void UpgradeOrnaments(IReadOnlyList<WidgetSpec> rows, string template)
    {
        (int X, int Y, int Size)[] legacy = template == TemplateCatalog.ClassicId
            ? [(110,30,80), (400,50,64), (600,140,52), (260,170,44), (80,360,220),
               (330,560,84), (60,590,70), (500,440,120), (620,580,80)]
            : [(640,40,96), (1120,90,70), (900,190,52), (600,470,150), (780,400,150),
               (1130,440,130), (940,420,230), (700,600,80), (1180,300,48)];
        var catalog = TemplateCatalog.GetById(template);
        foreach (var row in rows.Where(r => r.Kind == WidgetKind.Decoration))
        {
            if (!int.TryParse(row.Id.AsSpan(6), out var index) || index < 0 || index >= legacy.Length) continue;
            var old = legacy[index];
            var previous = new WidgetSpec { Kind = WidgetKind.Decoration, X = old.X, Y = old.Y, Size = old.Size };
            previous.Clamp();
            var seed = catalog.Decorations[index];
            if (row.X == previous.X && row.Y == previous.Y)
            {
                row.X = seed.X;
                row.Y = seed.Y;
            }
            if (row.Size == previous.Size) row.Size = (int)seed.Size;
        }
    }
}
