namespace AirToolkit.Services;

public enum AppPage { Dashboard, Merge, Split, Images, Settings, Inspector, Batch, SmartPack, Compression, Numbering }

/// <summary>Single navigation state/event source shared by the shell and view models.</summary>
public sealed class NavigationService
{
    public AppPage CurrentPage { get; private set; } = AppPage.Dashboard;
    public event EventHandler<AppPage>? Navigated;
    public void Navigate(AppPage page)
    {
        if (CurrentPage == page) { Navigated?.Invoke(this, page); return; }
        CurrentPage = page;
        Navigated?.Invoke(this, page);
    }
}
