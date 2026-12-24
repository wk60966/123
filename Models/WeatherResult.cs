namespace NovogodniyRabochiyStol.Models;

public enum WeatherStatus
{
    Ok,
    NoNetwork,
    Timeout,
    NotFound,
    ServiceError,
    InvalidResponse
}

public sealed record WeatherResult(WeatherStatus Status, string Text, string Message)
{
    public Conditions? Sky { get; init; }
    public bool IsSuccess => Status == WeatherStatus.Ok;

    public static WeatherResult Success(string text) => new(WeatherStatus.Ok, text, text);

    public static WeatherResult Fail(WeatherStatus status, string message) => new(status, string.Empty, message);
}

public sealed record Conditions(int Code, double WindKmh, double FromDegrees, double? Temperature = null)
{
    public int Density(int manual) => Code switch
    {
        71 or 77 => 1, 73 or 85 => 2, 75 or 86 => 3, _ => manual
    };
    public bool Clear => Code is 0 or 1;
    public double Drift => Math.Clamp(-Math.Sin(FromDegrees * Math.PI / 180) * WindKmh / 45, -1, 1);
}
