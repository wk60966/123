using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class WeatherService : IWeatherService
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 512 * 1024
    };

    public async Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            return WeatherResult.Fail(WeatherStatus.NotFound, "Укажите населённый пункт для погоды.");
        }

        try
        {
            var geocodingUrl = "https://geocoding-api.open-meteo.com/v1/search?name="
                               + Uri.EscapeDataString(city.Trim())
                               + "&count=1&language=ru&format=json";

            using var geocodingResponse = await Http.GetAsync(geocodingUrl, cancellationToken).ConfigureAwait(false);
            geocodingResponse.EnsureSuccessStatusCode();
            var geocodingJson = await geocodingResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            using var geocoding = JsonDocument.Parse(geocodingJson);
            if (!geocoding.RootElement.TryGetProperty("results", out var results)
                || results.ValueKind != JsonValueKind.Array
                || results.GetArrayLength() == 0)
            {
                return WeatherResult.Fail(WeatherStatus.NotFound, "Населённый пункт «" + city.Trim() + "» не найден.");
            }

            var place = results[0];
            var latitude = place.GetProperty("latitude").GetDouble();
            var longitude = place.GetProperty("longitude").GetDouble();
            if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180)
                throw new JsonException("Некорректные координаты города.");
            var placeName = place.TryGetProperty("name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String
                ? nameElement.GetString() ?? city.Trim()
                : city.Trim();

            var forecastUrl = FormattableString.Invariant(
                $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,weather_code,wind_speed_10m,wind_direction_10m&wind_speed_unit=kmh&timezone=auto");

            using var forecastResponse = await Http.GetAsync(forecastUrl, cancellationToken).ConfigureAwait(false);
            forecastResponse.EnsureSuccessStatusCode();
            var forecastJson = await forecastResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            using var forecast = JsonDocument.Parse(forecastJson);
            var current = forecast.RootElement.GetProperty("current");
            var measured = current.GetProperty("temperature_2m").GetDouble();
            var temperature = Math.Round(measured);
            if (!double.IsFinite(temperature)) throw new JsonException("Некорректная температура.");
            if (temperature == 0)
            {
                temperature = 0;  
            }

            var text = $"{placeName}: {temperature:0} °C";
            if (current.TryGetProperty("weather_code", out var codeElement)
                && codeElement.ValueKind == JsonValueKind.Number
                && codeElement.TryGetInt32(out var code))
            {
                var (icon, description) = WeatherCodes.Describe(code);
                text = $"{icon} {text}, {description}";
                if (current.TryGetProperty("wind_speed_10m", out var speed) && speed.ValueKind == JsonValueKind.Number &&
                    current.TryGetProperty("wind_direction_10m", out var angle) && angle.ValueKind == JsonValueKind.Number &&
                    speed.TryGetDouble(out var kmh) && kmh is >= 0 and <= 500 &&
                    angle.TryGetDouble(out var degrees) && degrees is >= 0 and <= 360)
                    return WeatherResult.Success(text) with { Sky = new Conditions(code, kmh, degrees, measured) };
            }

            return WeatherResult.Success(text);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return WeatherResult.Fail(WeatherStatus.Timeout, "Погодный сервис не ответил вовремя. Остальные функции работают.");
        }
        catch (HttpRequestException ex) when (ex.StatusCode is null)
        {
            Trace.TraceWarning("Нет соединения с погодным сервисом: " + ex.Message);
            return WeatherResult.Fail(WeatherStatus.NoNetwork, "Нет подключения к интернету. Погода недоступна, остальные функции работают.");
        }
        catch (HttpRequestException ex)
        {
            Trace.TraceWarning("Погодный сервис вернул ошибку: " + ex.Message);
            var code = (int)(ex.StatusCode ?? default);
            return WeatherResult.Fail(WeatherStatus.ServiceError, "Погодный сервис вернул ошибку (код " + code + "). Повторите попытку позже.");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            Trace.TraceWarning("Некорректный ответ погодного сервиса: " + ex.Message);
            return WeatherResult.Fail(WeatherStatus.InvalidResponse, "Погодный сервис вернул неожиданные данные.");
        }
    }
}
