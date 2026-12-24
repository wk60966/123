using System.Diagnostics;
using System.IO;
using System.Text.Json;
using NovogodniyRabochiyStol.Models;

namespace NovogodniyRabochiyStol.Services;

public sealed class CachedWeatherService(IWeatherService source, string directory) : IWeatherService
{
    private sealed record Entry(string City, string Text, DateTimeOffset Saved, Conditions? Sky = null);
    private readonly string _file = Path.Combine(directory, "weather-cache.json");
    private readonly SemaphoreSlim _gate = new(1, 1);

    private readonly object _networkLock = new();
    private readonly HashSet<CancellationTokenSource> _active = new();
    private bool _offline;

    public bool Offline
    {
        get { lock (_networkLock) return _offline; }
        set
        {
            CancellationTokenSource[] running;
            lock (_networkLock)
            {
                if (_offline == value) return;
                _offline = value;
                if (!value) return;
                running = _active.ToArray();
            }
            foreach (var request in running)
            {
                try { request.Cancel(); }
                catch (ObjectDisposedException) {   }
            }
        }
    }

    private static WeatherResult LocalOnly() => WeatherResult.Fail(WeatherStatus.NoNetwork,
        "Автономный режим. Запросы погоды отключены.");

    private async Task<WeatherResult> Request(string city,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        using var request = CancellationTokenSource.CreateLinkedTokenSource(token);
        lock (_networkLock)
        {
            if (_offline) return LocalOnly();
            _active.Add(request);
        }
        try
        {
            var result = await source.GetAsync(city,request.Token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            return request.IsCancellationRequested || Offline ? LocalOnly() : result;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested && request.IsCancellationRequested)
        {
            return LocalOnly();
        }
        finally { lock (_networkLock) _active.Remove(request); }
    }

    public async Task<WeatherResult> GetAsync(string city, CancellationToken cancellationToken = default)
    {
        city = city.Trim();
        cancellationToken.ThrowIfCancellationRequested();
        if (city.Length == 0) return WeatherResult.Fail(WeatherStatus.NotFound,"Укажите населённый пункт.");
        var result = await Request(city,cancellationToken).ConfigureAwait(false);
        if (result.Status == WeatherStatus.NotFound) return result;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var now = DateTimeOffset.UtcNow;
            var rows = new List<Entry>();
            if (File.Exists(_file) && new FileInfo(_file).Length <= 65536)
            {
                try
                {
                    var json = await File.ReadAllTextAsync(_file, cancellationToken).ConfigureAwait(false);
                    rows = (JsonSerializer.Deserialize<List<Entry>>(json) ?? new()).OfType<Entry>()
                        .Where(e => e.Saved <= now && now - e.Saved <= TimeSpan.FromHours(6)
                            && e.Text is { Length: > 0 and <= 240 }).Take(8).ToList();
                }
                catch (JsonException ex) { Trace.TraceWarning(ex.Message); }
            }

            bool Same(Entry entry) => string.Equals(entry.City, city, StringComparison.OrdinalIgnoreCase);
            if (result.IsSuccess)
            {
                Directory.CreateDirectory(directory);
                rows.RemoveAll(Same);
                rows.Insert(0, new(city, result.Text, now, result.Sky));
                var temporary = _file + ".tmp";
                await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(rows.Take(8)), cancellationToken)
                    .ConfigureAwait(false);
                File.Move(temporary, _file, true);
            }
            else if (rows.FirstOrDefault(Same) is { } cached)
            {
                var text = $"{cached.Text} · кэш {cached.Saved.ToLocalTime():dd.MM HH:mm}";
                return result with { Text = text, Sky = cached.Sky, Message = result.Message + " " + text };
            }
            return result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Кэш погоды: " + ex.Message);
            return result;
        }
        finally { _gate.Release(); }
    }
}
