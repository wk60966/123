namespace NovogodniyRabochiyStol.Services;

public interface IAutoStartService
{
    bool IsEnabled();

    bool SetEnabled(bool enabled, out string error);
}
