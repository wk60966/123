using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed partial class EditorViewModel
{
    public bool OfflineWeather
    {
        get => _weather is Services.CachedWeatherService { Offline: true };
        set
        {
            if (_weather is not Services.CachedWeatherService cache || cache.Offline == value) return;
            CancelWeather();
            cache.Offline = value;
            OnPropertyChanged(nameof(OfflineWeather));
            WeatherStatus = value ? "Сетевые запросы погоды отключены до выхода." : "Сетевые запросы погоды разрешены.";
            if (_draft.Weather) _ = RefreshWeatherAsync();
        }
    }

    private CancellationTokenSource? _request;
    private readonly System.Windows.Threading.DispatcherTimer _typing = new(
        System.Windows.Threading.DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(850) };

    private async void CitySettled(object? sender, EventArgs e)
    {
        _typing.Stop();
        if (!_disposed && _draft.Weather && City.Trim().Length > 0) await RefreshWeatherAsync();
    }
    private void CancelWeather()
    {
        _typing.Stop();
        _request?.Cancel();
        _request = null;
    }

    private async void Poll(object? sender, EventArgs e) => await RefreshWeatherIfEnabledAsync();
    public Task RefreshWeatherIfEnabledAsync() => _draft.Weather ? RefreshWeatherAsync() : Task.CompletedTask;
    private async Task RefreshWeatherAsync()
    {
        if (_disposed) return;
        CancelWeather();
        var city = City.Trim();
        if (city.Length == 0) { WeatherStatus = "Укажите населённый пункт."; return; }
        using var request = new CancellationTokenSource();
        _request = request;
        WeatherStatus = "Загрузка…";
        try
        {
            var result = await _weather.GetAsync(city, request.Token);
            if (_request != request || request.IsCancellationRequested) return;
            Preview.SetConditions(result.Sky);
            WeatherText = result.Text;
            WeatherStatus = result.Message;
            Preview.SetWeatherText(WeatherText);
            OnPropertyChanged(nameof(FrostStatus));
            SceneChanged?.Invoke();
            if (!InPreview) ForecastChanged?.Invoke(city, WeatherText);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (_request != request) return;
            WeatherStatus = "Погода недоступна. " + ex.Message;
            Preview.SetConditions(null);
            WeatherText = "";
            Preview.SetWeatherText("");
            OnPropertyChanged(nameof(FrostStatus));
            SceneChanged?.Invoke();
        }
        finally { if (_request == request) _request = null; }
    }
}
