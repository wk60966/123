using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public interface IWeatherService
{
    Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default);
}
