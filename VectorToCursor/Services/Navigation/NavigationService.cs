namespace VectorToCursor.Services.Navigation;

internal sealed class NavigationService : INavigationService
{
    public AppPage CurrentPage { get; private set; } = AppPage.Convert;

    public event EventHandler<AppPage>? Navigated;

    public void Navigate(AppPage page)
    {
        if (page == CurrentPage)
            return;

        CurrentPage = page;
        Navigated?.Invoke(this, page);
    }
}
