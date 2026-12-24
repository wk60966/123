namespace NovogodniyRabochiyStol.Services;

public interface IWallpaperService
{
    string WallpapersDirectory { get; }

    string? Import(string sourcePath, out string error);

    void CleanupUnused(string? keepPath);
}
