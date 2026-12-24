namespace NovogodniyRabochiyStol.Models;

public sealed record DesktopBackgroundResult(bool Success, string Message)
{
    public static DesktopBackgroundResult Ok(string message) => new(true, message);

    public static DesktopBackgroundResult Fail(string message) => new(false, message);
}
