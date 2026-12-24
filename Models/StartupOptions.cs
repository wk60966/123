namespace NovogodniyRabochiyStol.Models;

public sealed record StartupOptions(bool StartHidden)
{
    public const string TrayArgument = "--tray";

    public static StartupOptions Parse(IEnumerable<string>? args)
    {
        var hidden = args != null && args.Any(a => string.Equals(a?.Trim(), TrayArgument, StringComparison.OrdinalIgnoreCase));
        return new StartupOptions(hidden);
    }
}
