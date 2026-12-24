namespace NovogodniyRabochiyStol.Models;

public enum WallpaperPosition { Center, Tile, Stretch, Fit, Fill, Span }

public sealed record WallpaperState(string Path, WallpaperPosition Position, uint? SolidColor = null);

public sealed record WallpaperBackup(WallpaperState State, string CopyPath, string Sha256);

public sealed record LayerSnapshot(UserSettings Settings, string WeatherText);
