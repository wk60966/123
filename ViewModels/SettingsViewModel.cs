using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Input;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly IProjectSession _editor;
    private readonly ISoundService _sound;
    private readonly IDialogService _dialogs;
    private readonly ISettingsService _settingsService;

    public SettingsViewModel(
        IProjectSession editor,
        ISoundService sound,
        IDialogService dialogs,
        ISettingsService settingsService)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _sound = sound ?? throw new ArgumentNullException(nameof(sound));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));

        TestSoundCommand = new RelayCommand(() => _sound.Play(SoundEffect.Bells));
        OpenDataFolderCommand = new RelayCommand(() => OpenDataFolder());
        ResetAllCommand = new RelayCommand(() => ResetAll());
    }

    public AdvancedPreferences Prefs => _editor.Advanced;

    public IReadOnlyList<ChoiceOption> Themes => AppThemes.Options;
    public IReadOnlyList<ChoiceOption> ShellThemes { get; } =
    [
        new(AppThemes.IceId,"Pure Light"), new(AppThemes.PineId,"Graphite Dark"),
        new(AppThemes.CranberryId,"Imperial Gold"), new(AppThemes.NightId,"Midnight Glass"),
        new(AppThemes.CyberId,"Cyber Frost"),
        new("arctic","Arctic White"), new("champagne","Champagne"),new("obsidian","Obsidian"),
        new("aurora","Aurora"),new("ruby","Ruby Christmas"),new("crystal","Crystal Ice")
    ];

    public IReadOnlyList<IntChoice> FpsOptions { get; } = new[]
    {
        new IntChoice(15, "Экономный (15 кадров/с)"),
        new IntChoice(30, "Обычный (30 кадров/с)"),
        new IntChoice(60, "Плавный (60 кадров/с)"),
        new IntChoice(144, "До 144 кадров/с")
    };

    public ICommand TestSoundCommand { get; }

    public ICommand OpenDataFolderCommand { get; }

    public ICommand ResetAllCommand { get; }

    public string SettingsPath => _settingsService.SettingsPath;

    public string VersionText
    {
        get
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return "Версия " + (version == null ? "1.0" : version.ToString(3));
        }
    }

    public string LibrariesText =>
        "Платформа: .NET 10 и WPF. Microsoft.Extensions.DependencyInjection и CommunityToolkit.Mvvm. " +
        "Для реакции на системный звук используется NAudio.Wasapi. Для автотестов используются xUnit и Microsoft.NET.Test.Sdk. " +
        "Погода: открытый сервис Open-Meteo (HTTPS, ключ не нужен).";

    public string GraphicsText =>
        "Локальные фоны, отдельные прозрачные PNG и векторные украшения WPF. " +
        "Звуки (Assets/Sounds) сгенерированы программно специально для проекта. Изображения блюда и звуки встроены в сборку.";

    private void OpenDataFolder()
    {
        try
        {
            var folder = Path.GetDirectoryName(_settingsService.SettingsPath);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _dialogs.ShowError("Не удалось открыть папку с настройками: " + ex.Message);
        }
    }

    private void ResetAll()
    {
        var confirmed = _dialogs.Confirm(
            "Сбросить все настройки (шаблон, виджеты, надписи, звук и внешний вид) к значениям по умолчанию?\n\n" +
            "Применённые обои Windows не изменятся. Вернуть исходный фон можно на странице «Рабочий стол».",
            "Сброс настроек");
        if (!confirmed)
        {
            return;
        }

        _editor.LoadFrom(new UserSettings());
        _editor.FlushPendingSave();
    }
}
