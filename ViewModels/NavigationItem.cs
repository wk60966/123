using NovogodniyRabochiyStol.Helpers;

namespace NovogodniyRabochiyStol.ViewModels;

public sealed class NavigationItem
{
    public NavigationItem(string icon, string title, ObservableObject page)
    {
        Icon = icon;
        Title = title;
        Page = page;
    }

    public string Icon { get; }

    public string Title { get; }

    public ObservableObject Page { get; }
}
