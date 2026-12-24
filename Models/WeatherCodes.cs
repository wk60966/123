namespace NovogodniyRabochiyStol.Models;

public static class WeatherCodes
{
    public static (string Icon, string Description) Describe(int code)
    {
        return code switch
        {
            0 => ("☀️", "ясно"),
            1 => ("🌤️", "преимущественно ясно"),
            2 => ("⛅", "переменная облачность"),
            3 => ("☁️", "пасмурно"),
            45 or 48 => ("🌫️", "туман"),
            51 or 53 or 55 or 56 or 57 => ("🌦️", "морось"),
            61 or 63 or 65 or 66 or 67 => ("🌧️", "дождь"),
            71 or 73 or 75 or 77 => ("❄️", "снег"),
            80 or 81 or 82 => ("🌧️", "ливень"),
            85 or 86 => ("🌨️", "снегопад"),
            95 or 96 or 99 => ("⛈️", "гроза"),
            _ => ("🌡️", "без описания")
        };
    }
}
