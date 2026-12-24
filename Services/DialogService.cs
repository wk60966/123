using System.Windows;

namespace NovogodniyRabochiyStol.Services;

public sealed class DialogService : IDialogService
{
    private const string AppTitle = "Новогодний рабочий стол";

    public void ShowInfo(string message) =>
        Show(message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Information);

    public void ShowWarning(string message) =>
        Show(message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string message) =>
        Show(message, AppTitle, MessageBoxButton.OK, MessageBoxImage.Error);

    public bool Confirm(string message, string title) =>
        Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    public string? PickVideoFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Видео для рабочего стола",
            Filter = "Локальное видео (*.mp4;*.wmv)|*.mp4;*.wmv",
            CheckFileExists = true, Multiselect = false
        };
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible);
        var accepted = owner == null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return accepted == true ? dialog.FileName : null;
    }

    public string? PickImageFile()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Выберите изображение для обоев",
            Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
            CheckFileExists = true,
            Multiselect = false
        };

        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible) ?? Application.Current?.MainWindow;
        var accepted = owner != null && owner.IsLoaded ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        return accepted == true ? dialog.FileName : null;
    }

    private static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, MessageBoxImage image)
    {
        var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w.IsVisible) ?? Application.Current?.MainWindow;
        if (owner != null && owner.IsLoaded)
        {
            return MessageBox.Show(owner, message, title, buttons, image);
        }

        return MessageBox.Show(message, title, buttons, image);
    }
}
