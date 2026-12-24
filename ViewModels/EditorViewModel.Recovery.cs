using System.IO;
using NovogodniyRabochiyStol.Helpers;
using NovogodniyRabochiyStol.Models;
using NovogodniyRabochiyStol.Services;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    internal Task<UserSettings> ReadPointAsync(SceneRecovery files) =>
        Task.Run(() => WinterProject.Read(files.Point, _wallpapers));

    internal void PreviewRecovery(UserSettings source)
    {
        if (_disposed || InPreview || Preview.Gesturing)
            throw new InvalidOperationException("Сначала завершите текущее редактирование.");
        var next = WinterProject.Portable(source);
        next.CustomWallpaper = source.CustomWallpaper;
        if (next.CustomWallpaper.Length > 0 && MediaLoader.TryLoadImageFromFile(next.CustomWallpaper, 64) == null)
            throw new InvalidDataException("Снимок не открыт. Фотография отсутствует или повреждена.");

        KeepLocalPreferences(next);
        next.Profiles = _draft.Profiles.ToList();
        next.PauseOnFullscreen = Advanced.PauseOnFullscreen;
        var reuseForecast = next.Weather && _draft.Weather && next.City.Equals(City, StringComparison.OrdinalIgnoreCase);
        var text = reuseForecast ? WeatherText : "";
        var status = !next.Weather ? "" : text.Length > 0 ? WeatherStatus : "Для запроса погоды нажмите «Обновить».";
        if (reuseForecast) next.Sky = _draft.Sky;
        BeginPreview();
        try
        {
            Load(next, text, status);
            if (LoadNotice.Length != 0) throw new InvalidDataException(LoadNotice);
            Modified();
            SaveStatus = "Восстановление · «В проект» для принятия, Esc для возврата";
        }
        catch
        {
            Revert();
            throw;
        }
    }
}
