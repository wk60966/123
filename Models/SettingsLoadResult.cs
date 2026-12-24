namespace NovogodniyRabochiyStol.Models;

public sealed record SettingsLoadResult(
    UserSettings Settings,
    bool HasError,
    string? ErrorMessage,
    UserSettings? BackupSettings = null);
