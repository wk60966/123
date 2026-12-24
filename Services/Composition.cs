using System.IO;
using Microsoft.Extensions.DependencyInjection;
using NovogodniyRabochiyStol.ViewModels;

namespace NovogodniyRabochiyStol.Services;

public static class Composition
{
    public static ServiceProvider Create(string? verificationFolder = null)
    {
        var services = new ServiceCollection();
        if (verificationFolder == null)
        {
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IWallpaperService, WallpaperService>();
            services.AddSingleton<DesktopBackgroundService>();
        }
        else
        {
            services.AddSingleton<ISettingsService>(new SettingsService(verificationFolder));
            services.AddSingleton<IWallpaperService>(new WallpaperService(Path.Combine(verificationFolder, "Wallpapers")));
            services.AddSingleton(new DesktopBackgroundService(verificationFolder));
        }
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IWeatherService>(p => new CachedWeatherService(new WeatherService(),
            Path.GetDirectoryName(p.GetRequiredService<ISettingsService>().SettingsPath)!));
        services.AddSingleton<ISoundService, SoundService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IAutoStartService, AutoStartService>();
        services.AddSingleton<ITrayService, TrayService>();
        services.AddSingleton<DesktopRuntime>();
        services.AddSingleton<EditorViewModel>();
        services.AddSingleton<IProjectSession>(p => p.GetRequiredService<EditorViewModel>());
        services.AddSingleton<TemplatesViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<DesktopViewModel>();
        services.AddSingleton<MainViewModel>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
