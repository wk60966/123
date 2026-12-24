using System.Globalization;
using System.Windows.Data;

namespace NovogodniyRabochiyStol.Helpers;

public sealed class HexColorToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return MediaLoader.BrushFromHex(value as string);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
