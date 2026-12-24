using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public interface ISettingsService
{
    string SettingsPath { get; }

    SettingsLoadResult Load();

    void Save(UserSettings settings);

    string? BackupBrokenFile();
}
