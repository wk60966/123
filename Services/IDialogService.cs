namespace NovogodniyRabochiyStol.Services;

public interface IDialogService
{
    void ShowInfo(string message);

    void ShowWarning(string message);

    void ShowError(string message);

    bool Confirm(string message, string title);

    string? PickImageFile();
    string? PickVideoFile();
}
